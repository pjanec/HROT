using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.Toolkit.Replication;

namespace Fdp.Toolkit.Behavior.Devices
{
    /// <summary>
    /// ⭐⭐ Simulated devices SD-S2c (docs/designs/devices/DESIGN_Simulated_Devices.md §3.13f D-147, refining §3.13c D-105) — THE PAIRING of every
    /// "a device commands another entity": what this device commands — a drone (the ground station, slot 0), up to four weapons (the control unit of
    /// SD-S4c). AUTHORED on the device (a scenario, or the type's preset) and never written by a behaviour; the commanded entity finds its device
    /// through <see cref="ControlledBy"/>, an index rebuilt in the brains' serial pre-pass — ⛔ never a write across entities (R-4212).
    /// <para>⚠ AS BUILT (deviation from D-147's <c>Entity[4]</c>, argued): each slot is an <see cref="EntityLink"/> — the AUTHORED reference type
    /// (DESIGN_Entity_Reference: a local <see cref="Entity"/> is runtime state only; a scenario's Entity field reaches the created world as a STAGING handle —
    /// measured, the first <c>dv-drone-fly</c> run paired the station with the wrong entity). The file holds the entity's GUID, the scenario loader fills
    /// <c>.Ref</c> with its network id (<c>RefResolve</c>, as <c>ResolutionPolicy</c>'s areas — explicit fields, not an InlineArray, so the walker sees them),
    /// and the network id is what SD-C replicates anyway.</para>
    /// Unmanaged, recorded, saved.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.ControlledEntities)]
    [DataPolicy(DataPolicy.Default)]   // ⭐ CE-4772 — declared: authored world state, recorded and saved (what it got by default; the doc above says so)
    public struct ControlledEntities
    {
        public const int Count = 4;
        // explicit fields, not an InlineArray: the scenario loader's link resolution (and the EntityRef remap) walks fields
        public EntityLink Entity0, Entity1, Entity2, Entity3;

        /// <summary>Slot <paramref name="i"/> as authored (none when out of range).</summary>
        public readonly EntityLink At(int i) => i switch { 0 => Entity0, 1 => Entity1, 2 => Entity2, 3 => Entity3, _ => EntityLink.None };

        /// <summary>The entity in slot <paramref name="i"/> on this node, or <see cref="Entity.Null"/>.</summary>
        public readonly Entity Resolve(EntityRepository repo, int i) => At(i).Ref.Resolve(repo);

        /// <summary>A pairing naming <paramref name="first"/> (its network id) in slot 0 — code and rails.</summary>
        public static ControlledEntities Of(int firstNetworkId) => new() { Entity0 = new EntityLink(new EntityRef(firstNetworkId)) };
    }

    /// <summary>
    /// ⭐⭐ SD-S2c (D-147) — the ONE answer to "which device commands this entity?": built every frame in the brains' SERIAL pre-pass
    /// (<c>BrainPhase.PrepareToolkitFrame</c>, beside <c>DroneJamming</c>) from every live device's <see cref="ControlledEntities"/>, then only READ by brain
    /// code in the parallel phase. An entity two devices name answers the FIRST in query order (one controller per entity — a scenario error, not a rule).
    /// ⛔⛔ Hot path (R-2084): two flat arrays indexed by the entity index, grown and never shrunk; a steady frame allocates nothing.
    /// </summary>
    public sealed class ControlledBy
    {
        private static readonly ConditionalWeakTable<EntityRepository, ControlledBy> s_of = new();

        private EntityQuery? _devices;
        private EntityRepository? _queryFor;
        private Entity[] _controlled = new Entity[64];   // by the controlled entity's index: the entity itself (its generation)
        private Entity[] _device = new Entity[64];       // … and the device commanding it
        private int[] _set = new int[16];                // the indexes set this frame (cleared next frame)
        private int _setCount;
        // SD-S4c - the slots as the pre-pass resolved them, by the DEVICE's entity index (4 per device): a device ticking in the parallel phase reads its commanded weapon from here - resolving a slot there
        //   would read the weapon's NetworkIdentity across entities, which an entity created this very frame does not have in the tick-start view
        private Entity[] _slotEntity = new Entity[64 * ControlledEntities.Count];
        private Entity[] _slotDevice = new Entity[64];
        private int[] _slotSet = new int[16];
        private int _slotSetCount;
        // ⭐ CE-2518 (D-147a, drone training §9.2c DC-9) — the entity each device slot named LAST frame (by the device's index; never reset), so a slot whose entity was
        //   DESTROYED since (a kit removed at StopEpisode) is told from one whose entity has not arrived yet (a scenario load): only the first is cleared
        private Entity[] _lastDevice = new Entity[64];
        private Entity[] _lastSlot = new Entity[64 * ControlledEntities.Count];
        private Entity[] _clearDevice = new Entity[4];
        private int[] _clearSlot = new int[4];
        private int _clearCount;

        /// <summary>Pairings live this frame.</summary>
        public int Count => _setCount;

        public static ControlledBy Of(EntityRepository repo) => s_of.GetValue(repo, static _ => new ControlledBy());

        /// <summary>The serial pre-pass: every live device's slots, this frame.</summary>
        public static void PrepareFrame(EntityRepository repo) => Of(repo).Rebuild(repo);

        /// <summary>The device commanding <paramref name="entity"/> this frame, or <see cref="Entity.Null"/>.</summary>
        public static Entity Of(EntityRepository repo, Entity entity)
        {
            if (entity.IsNull) return Entity.Null;
            var c = Of(repo);
            int i = entity.Index;
            return i >= 0 && i < c._controlled.Length && c._controlled[i] == entity ? c._device[i] : Entity.Null;
        }

        /// <summary>SD-S4c - the entity in slot <paramref name="slot"/> of <paramref name="device"/> as this frame's pre-pass resolved it, or <see cref="Entity.Null"/> - 0 B, no component read.</summary>
        public static Entity SlotOf(EntityRepository repo, Entity device, int slot)
        {
            if (device.IsNull || (uint)slot >= ControlledEntities.Count) return Entity.Null;
            var c = Of(repo);
            int i = device.Index;
            return i >= 0 && i < c._slotDevice.Length && c._slotDevice[i] == device ? c._slotEntity[i * ControlledEntities.Count + slot] : Entity.Null;
        }

        private void Rebuild(EntityRepository repo)
        {
            for (int k = 0; k < _setCount; k++) { int i = _set[k]; _controlled[i] = Entity.Null; _device[i] = Entity.Null; }
            _setCount = 0;
            for (int k = 0; k < _slotSetCount; k++) { int i = _slotSet[k]; _slotDevice[i] = Entity.Null; for (int s = 0; s < ControlledEntities.Count; s++) _slotEntity[i * ControlledEntities.Count + s] = Entity.Null; }
            _slotSetCount = 0;
            if (!repo.IsComponentTypeRegistered<ControlledEntities>()) return;
            if (_devices == null || !ReferenceEquals(repo, _queryFor)) { _devices = repo.Query().With<ControlledEntities>().Build(); _queryFor = repo; }
            _clearCount = 0;
            foreach (var d in _devices)
            {
                var slots = repo.GetComponentRO<ControlledEntities>(d);
                int di = d.Index;
                if (di >= _slotDevice.Length)
                {
                    int n = Math.Max(_slotDevice.Length * 2, di + 1);
                    Array.Resize(ref _slotDevice, n); Array.Resize(ref _slotEntity, n * ControlledEntities.Count);
                }
                if (di >= _lastDevice.Length)
                {
                    int n = Math.Max(_lastDevice.Length * 2, di + 1);
                    Array.Resize(ref _lastDevice, n); Array.Resize(ref _lastSlot, n * ControlledEntities.Count);
                }
                bool known = _lastDevice[di] == d;
                _lastDevice[di] = d;
                _slotDevice[di] = d;
                if (_slotSetCount == _slotSet.Length) Array.Resize(ref _slotSet, _slotSet.Length * 2);
                _slotSet[_slotSetCount++] = di;
                for (int s = 0; s < ControlledEntities.Count; s++)
                {
                    var e = slots.Resolve(repo, s);
                    _slotEntity[di * ControlledEntities.Count + s] = e;
                    int li = di * ControlledEntities.Count + s;
                    var prev = known ? _lastSlot[li] : Entity.Null;
                    bool alive = !e.IsNull && repo.IsAlive(e);
                    _lastSlot[li] = alive ? e : Entity.Null;
                    if (!alive && !prev.IsNull && !repo.IsAlive(prev) && !slots.At(s).IsNone) ScheduleClear(d, s);   // its entity was destroyed since last frame
                    if (!alive) continue;
                    int i = e.Index;
                    if (i >= _controlled.Length)
                    {
                        int n = Math.Max(_controlled.Length * 2, i + 1);
                        Array.Resize(ref _controlled, n); Array.Resize(ref _device, n);
                    }
                    if (!_controlled[i].IsNull) continue;   // already named by an earlier device
                    _controlled[i] = e; _device[i] = d;
                    if (_setCount == _set.Length) Array.Resize(ref _set, _set.Length * 2);
                    _set[_setCount++] = i;
                }
            }
            ClearDestroyed(repo);
        }

        private void ScheduleClear(Entity device, int slot)
        {
            if (_clearCount == _clearDevice.Length) { Array.Resize(ref _clearDevice, _clearCount * 2); Array.Resize(ref _clearSlot, _clearCount * 2); }
            _clearDevice[_clearCount] = device; _clearSlot[_clearCount++] = slot;
        }

        /// <summary>
        /// ⭐ CE-2518 (D-147a) — a slot naming an entity DESTROYED since last frame is cleared by the device's OWNER, here in the serial pre-pass (after the walk, never
        /// inside it): no pairing outlives its entity, so a save never writes a GUID that names nothing. ⛔ Never in a replaying world (read-only), never on a node that
        /// does not own the device. Rare (a removal), so the write is a plain set of the device's own component.
        /// </summary>
        private void ClearDestroyed(EntityRepository repo)
        {
            if (_clearCount == 0 || Fdp.Toolkit.Replay.ReplayState.IsActive(repo)) return;
            for (int k = 0; k < _clearCount; k++)
            {
                var d = _clearDevice[k];
                if (!repo.IsAlive(d) || !repo.HasComponent<ControlledEntities>(d) || !Fdp.Toolkit.Replication.Extensions.AuthorityExtensions.HasAuthority(repo, d)) continue;
                var c = repo.GetComponentRO<ControlledEntities>(d);
                switch (_clearSlot[k]) { case 0: c.Entity0 = EntityLink.None; break; case 1: c.Entity1 = EntityLink.None; break; case 2: c.Entity2 = EntityLink.None; break; default: c.Entity3 = EntityLink.None; break; }
                repo.SetComponent(d, c);
            }
            _clearCount = 0;
        }
    }
}
