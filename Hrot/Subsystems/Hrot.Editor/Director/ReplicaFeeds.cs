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
            public Entity Device;   // ⭐ CE-4730 — null until a device serves the replica (a heartbeat feeds before any device exists)
            public readonly Entity[] One = new Entity[1];
            public bool Dropped;
            public readonly float[] Axes = new float[DeviceAxes.Count];
            public int AxesSet;
            public double AxesUntil = double.PositiveInfinity;
        }

        private readonly Func<EntityRepository?> _world;
        private readonly Func<EntityRepository, Entity, DeviceDefDto?> _typeOf;
        private readonly Dictionary<string, Feed> _feeds = new(StringComparer.Ordinal);
        private readonly Func<Hrot.Training.ReplicaSightings?>? _sightings;

        /// <param name="sightings">⭐ CE-4730 (stations §23 RS-2) — the station side's record of what it has HEARD (the run's training host's): every frame a feed flushes marks its replica heard,
        /// on the same <see cref="DeviceClock"/> the feed's encoder runs on. Null = nothing records it (a rail without a training host).</param>
        public ReplicaFeeds(Func<EntityRepository?> world, Func<EntityRepository, Entity, DeviceDefDto?>? typeOf = null, Func<Hrot.Training.ReplicaSightings?>? sightings = null)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            _typeOf = typeOf ?? DeviceTypes.Of;
            _sightings = sightings;
        }

        private Feed NewFeed()
        {
            var feed = new Feed();
            feed.Encoder.Clock = () => _world() is { } cw ? DeviceClock.Of(cw).Now : 0d;   // ⭐ R-3120 DCP-7 — the device clock, as the merge's
            return feed;
        }

        /// <summary>How many replica feeds exist (rails).</summary>
        public int Count => _feeds.Count;

        /// <summary>The Replica-source encoder of replica <paramref name="id"/> (rails), or null.</summary>
        public DeviceInputEncoder? EncoderOf(string id) => _feeds.TryGetValue(id, out var f) ? f.Encoder : null;

        /// <summary>Applies one <c>replica</c> row; null when taken, else why not.</summary>
        public string? Apply(ReplicaAction a, double rel)
        {
            if (_world() is not { } w) return "no world";
            bool input = a.Press.Count > 0 || a.Axes.Count > 0;
            Feed? feed;
            if (!input)
            {
                // ⭐ CE-4730 (stations §23 RS-2) — a HEARTBEAT (or a drop / resume): feeds before any device exists, so the station hears the replica at check-in
                if (!_feeds.TryGetValue(a.Id, out feed)) _feeds[a.Id] = feed = NewFeed();
                if (feed.Device.IsNull) feed.Device = DeviceOf(w, a.Id);
            }
            else if (!_feeds.TryGetValue(a.Id, out feed) || feed.Device.IsNull)
            {
                var device = DeviceOf(w, a.Id);
                if (device.IsNull) return $"no device serves replica '{a.Id}' (a check-in with that replica makes one)";
                if (feed is null) _feeds[a.Id] = feed = NewFeed();
                feed.Device = device;
            }
            else if (!w.IsAlive(feed.Device)) { var again = DeviceOf(w, a.Id); if (again.IsNull) return $"the device of replica '{a.Id}' is gone"; feed.Device = again; }

            if (a.Drop is { } drop) feed!.Dropped = drop;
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

        private double _lastRel = double.NaN;
        private float _liveDt;

        /// <summary>One input frame of every replica feed (every run frame): what its row staged is sent from the station that operates the device; a dropped feed sends nothing.</summary>
        public void Frame(double rel)
        {
            if (!double.IsNaN(_lastRel) && rel > _lastRel) _liveDt = (float)(rel - _lastRel);   // ⭐ CE-3539 — the last live frame's dt (HoldScale's estimate)
            _lastRel = rel;
            if (_feeds.Count == 0 || _world() is not { } w) return;
            var sightings = _sightings?.Invoke();
            foreach (var (id, feed) in _feeds)
            {
                if (feed.Dropped) continue;   // a dropped feed is silent: not heard, so after the window not seen
                sightings?.Heard(id, feed.Encoder.Clock());   // ⭐ CE-4730 RS-2 — every flush marks the replica heard (a device need not exist), on the feed's own clock = the device clock
                if (feed.Device.IsNull) feed.Device = DeviceOf(w, id);   // a heartbeat feed picks its device up once a check-in makes one
                if (!w.IsAlive(feed.Device)) continue;
                if (PossessionSystem.HolderOf(w, feed.Device) is not { } holder) continue;
                if (feed.AxesSet != 0)
                {
                    bool over = rel + 1e-9 >= feed.AxesUntil;
                    float scale = over ? 0f : ScriptedStation.HoldScale(rel, feed.AxesUntil, _liveDt);   // ⭐ CE-3539 — the hold's last frame sends only what is left of its `for`
                    for (int k = 0; k < DeviceAxes.Count; k++)
                        if ((feed.AxesSet & (1 << k)) != 0) feed.Encoder.SetAxis(feed.Device, k, feed.Axes[k] * scale);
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
