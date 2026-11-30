using System;
using System.Collections.Generic;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Behavior.Possession;
using Fdp.Toolkit.Tkb.Domain;

namespace Hrot.Editor.Director
{
    /// <summary>
    /// ⭐ FS-G6 (DESIGN_Scenario_Regression §14 FR-1 / FR-2) — a scenario's FAKE REPLICA: the <c>replica</c> do-row feeds the device a replica serves
    /// (<c>ReplicaOf.ReplicaId == id</c>) through the SAME <see cref="DeviceInputEncoder"/> a real replica adapter fills, with source
    /// <see cref="DeviceInputSource.Replica"/> — so the device's <see cref="DeviceInputBinding"/> and its source priority are what is tested. ONE encoder per
    /// replica id, flushed every run frame like the scripted station's; <c>drop: true</c> stops flushing (the feed goes silent — no zero frame), so the binding
    /// falls to NoSignal after <see cref="DeviceInputMerge.SignalSeconds"/>.
    /// <para>⭐ R-3120 DCP-7 — the feed's encoder and the device's merge run on ONE clock, the world's <see cref="DeviceClock"/> (sim time running; a verify
    /// run's fixed step per paused frame), so <i>no signal</i> shows at a reproducible time, paused or not. Main thread.</para>
    /// </summary>
    public sealed class ReplicaFeeds
    {
        private sealed class Feed
        {
            public readonly DeviceInputEncoder Encoder = new(DeviceInputSource.Replica, 1);
            public Entity Device;
            public readonly Entity[] One = new Entity[1];
            public bool Dropped;
            public readonly float[] Axes = new float[DeviceAxes.Count];
            public int AxesSet;
            public double AxesUntil = double.PositiveInfinity;
        }

        private readonly Func<EntityRepository?> _world;
        private readonly Func<EntityRepository, Entity, DeviceDefDto?> _typeOf;
        private readonly Dictionary<string, Feed> _feeds = new(StringComparer.Ordinal);

        public ReplicaFeeds(Func<EntityRepository?> world, Func<EntityRepository, Entity, DeviceDefDto?>? typeOf = null)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            _typeOf = typeOf ?? DeviceTypes.Of;
        }

        /// <summary>How many replica feeds exist (rails).</summary>
        public int Count => _feeds.Count;

        /// <summary>The Replica-source encoder of replica <paramref name="id"/> (rails), or null.</summary>
        public DeviceInputEncoder? EncoderOf(string id) => _feeds.TryGetValue(id, out var f) ? f.Encoder : null;

        /// <summary>Applies one <c>replica</c> row; null when taken, else why not.</summary>
        public string? Apply(ReplicaAction a, double rel)
        {
            if (_world() is not { } w) return "no world";
            if (!_feeds.TryGetValue(a.Id, out var feed))
            {
                var device = DeviceOf(w, a.Id);
                if (device.IsNull) return $"no device serves replica '{a.Id}' (a check-in with that replica makes one)";
                _feeds[a.Id] = feed = new Feed { Device = device };
                feed.Encoder.Clock = () => _world() is { } cw ? DeviceClock.Of(cw).Now : 0d;   // ⭐ R-3120 DCP-7 — the device clock, as the merge's
            }
            else if (!w.IsAlive(feed.Device)) { var again = DeviceOf(w, a.Id); if (again.IsNull) return $"the device of replica '{a.Id}' is gone"; feed.Device = again; }

            if (a.Drop is { } drop) feed.Dropped = drop;
            if (a.Press.Count == 0 && a.Axes.Count == 0) return null;
            var type = _typeOf(w, feed.Device);
            foreach (var name in a.Press)
            {
                if (!DeviceInputEncoder.Encode(type, name, out var kind, out int index))
                    return type is null ? "the device has no TKB type (Gen.Device) naming its elements" : $"the device has no element '{name}' (its elements: {type.Names()})";
                if (kind == DeviceElementKind.Axis) return $"'{name}' is an axis - it takes a value, not a press";
                DevicePanelClick.Press(w, feed.Encoder, feed.Device, type, kind, index);
            }
            foreach (var (name, value) in a.Axes)
            {
                if (!DeviceInputEncoder.Encode(type, name, out var kind, out int index) || kind != DeviceElementKind.Axis) return $"'{name}' is not an axis of the device";
                feed.Axes[index] = value; feed.AxesSet |= 1 << index;
            }
            if (a.Axes.Count > 0) feed.AxesUntil = a.For > 0d ? rel + a.For : double.PositiveInfinity;
            return null;
        }

        /// <summary>One input frame of every replica feed (every run frame): what its row staged is sent from the station that operates the device; a dropped feed sends nothing.</summary>
        public void Frame(double rel)
        {
            if (_feeds.Count == 0 || _world() is not { } w) return;
            foreach (var feed in _feeds.Values)
            {
                if (feed.Dropped || !w.IsAlive(feed.Device)) continue;
                if (PossessionSystem.HolderOf(w, feed.Device) is not { } holder) continue;
                if (feed.AxesSet != 0)
                {
                    bool over = rel + 1e-9 >= feed.AxesUntil;
                    for (int k = 0; k < DeviceAxes.Count; k++)
                        if ((feed.AxesSet & (1 << k)) != 0) feed.Encoder.SetAxis(feed.Device, k, over ? 0f : feed.Axes[k]);
                    if (over) { Array.Clear(feed.Axes); feed.AxesSet = 0; feed.AxesUntil = double.PositiveInfinity; }
                }
                feed.One[0] = feed.Device;
                feed.Encoder.Flush(w, (StationId)holder, feed.One);
            }
        }

        private static Entity DeviceOf(EntityRepository w, string id)
        {
            if (!w.IsComponentTypeRegistered<ReplicaOf>()) return default;
            foreach (var e in w.Query().With<ReplicaOf>().Build())
                if (w.GetComponentRO<ReplicaOf>(e).ReplicaId.ToString() == id) return e;
            return default;
        }
    }
}
