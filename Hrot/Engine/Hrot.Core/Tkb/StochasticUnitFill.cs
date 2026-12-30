using System;
using System.Collections.Generic;
using Fdp.Core;
using Fdp.Core.CommandHierarchy;
using Fdp.Interfaces;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Aggregate;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.Map.Definitions.Tkb;

namespace Hrot.Core.Tkb
{
    /// <summary>
    /// ⭐⭐ <c>CE-8016</c> (agg-behaviors' F-9; closes CE-8013 ① and CE-8008's personal weapons; SV-3, X-3) — a stochastic unit's STATE FROM ITS TKB
    /// COMPOSITE: the composite (<see cref="TkbCompositionDef"/>, nested platoon → squads → men) flattened to its LEAF slots — each person a
    /// <see cref="UnitSlot"/> (the role from its designation, else its first mount's category; health full; ammunition its basic load,
    /// <see cref="UnitAmmunition.BasicLoad"/>), each vehicle / weapon system a <see cref="UnitHolding"/> (count, its basic load × count, its
    /// mobility from <see cref="LocomotionDto"/>). ⭐ The leaf index IS <see cref="UnitSlot.CompositeSlot"/> + 1 and the key the split derives the
    /// child's identity from (SV-4) — <see cref="ChildType"/> inverts it for <see cref="BusResolutionSwitch"/>. ⭐ The SAME composite the
    /// physical units are built from (SV-3: the composite lists the PHYSICAL slots).
    /// </summary>
    public static class StochasticUnitFill
    {
        private const int MaxDepth = 6;

        /// <summary>One leaf of a composite: its type and the designation of the slot that holds it.</summary>
        public readonly record struct Leaf(TkbTypeId Type, TacticalDesignation Designation);

        /// <summary>The composite of <paramref name="unitType"/> flattened, in declaration order (empty when it has none).</summary>
        public static List<Leaf> Leaves(ITkbDatabase db, TkbTypeId unitType)
        {
            var list = new List<Leaf>();
            Expand(db, unitType, TacticalDesignation.Undefined, list, 0);
            return list;
        }

        private static void Expand(ITkbDatabase db, TkbTypeId type, TacticalDesignation des, List<Leaf> into, int depth)
        {
            if (!db.TryGetByType(type, out var t) || t == null) return;
            var comp = t.GetDescriptor<TkbCompositionDef>();
            if (comp == null || comp.Subordinates.Count == 0 || depth >= MaxDepth)
            {
                if (depth > 0) into.Add(new Leaf(type, des));   // the unit itself is never its own leaf
                return;
            }
            foreach (var slot in comp.Subordinates)
                for (int i = 0; i < slot.Count; i++)
                    Expand(db, slot.TkbType, slot.Designation, into, depth + 1);
        }

        /// <summary>Is <paramref name="type"/> a person (walks: <see cref="LocomotionClass.Pedestrian"/>, else a life form by its DIS kind)?</summary>
        public static bool IsPerson(ITkbDatabase db, TkbTypeId type)
        {
            if (!db.TryGetByType(type, out var t) || t == null) return false;
            var loco = t.GetDescriptor<LocomotionDto>();
            if (loco != null && loco.Class != LocomotionClass.Unknown) return loco.Class == LocomotionClass.Pedestrian;
            return t.DisType.Kind == DisCodes.Kind.LifeForm;
        }

        /// <summary>The slot role of a person: from the slot's designation, else from his first mount's category.</summary>
        public static SlotRole RoleOf(ITkbDatabase db, in Leaf leaf)
        {
            switch (leaf.Designation)
            {
                case TacticalDesignation.Commander:
                case TacticalDesignation.SquadLeader:
                case TacticalDesignation.TeamLeader: return SlotRole.Leader;
                case TacticalDesignation.MachineGunner:
                case TacticalDesignation.AutomaticRifleman: return SlotRole.MachineGunner;
                case TacticalDesignation.Grenadier: return SlotRole.Grenadier;
                case TacticalDesignation.Marksman: return SlotRole.Marksman;
                case TacticalDesignation.AntiTank: return SlotRole.AntiTank;
                case TacticalDesignation.Medic: return SlotRole.Medic;
            }
            if (db.TryGetByType(leaf.Type, out var t) && t?.GetDescriptor<WeaponSuiteDto>() is { Mounts.Count: > 0 } suite)
                switch (suite.Mounts[0].Category)
                {
                    case WeaponCategory.MachineGun: return SlotRole.MachineGunner;
                    case WeaponCategory.Atgm: return SlotRole.AntiTank;
                    case WeaponCategory.Grenade: return SlotRole.Grenadier;
                }
            return SlotRole.Rifleman;
        }

        /// <summary>The echelon byte of a composite's <c>Echelon</c> name (<c>Fdp.Toolkit.Squad.Echelon</c>: 0 squad, 1 platoon, 2 company).</summary>
        public static byte EchelonOf(string? name) => name?.Trim().ToLowerInvariant() switch
        {
            "squad" or "team" or "section" => 0, "platoon" => 1, _ => 2,
        };

        /// <summary>
        /// ⭐ The unit's slot table and holdings from its composite. <paramref name="roles"/> (optional) collects role → soldier type, first seen
        /// wins — the personal weapon each role fires (<see cref="KillerVictimTkb.PersonalSoldiers"/>). Returns the persons the table could
        /// not hold (over <see cref="UnitSlotTable.Capacity"/>) — 0 normally.
        /// </summary>
        public static int Build(ITkbDatabase db, TkbTypeId unitType, out UnitSlotTable slots, out UnitHoldings holdings, Dictionary<SlotRole, TkbTypeId>? roles = null)
        {
            slots = new UnitSlotTable();
            holdings = new UnitHoldings();
            var leaves = Leaves(db, unitType);
            int dropped = 0;
            for (int k = 0; k < leaves.Count; k++)
            {
                var leaf = leaves[k];
                if (IsPerson(db, leaf.Type))
                {
                    if (slots.Count >= UnitSlotTable.Capacity || k >= 255) { dropped++; continue; }
                    var role = RoleOf(db, in leaf);
                    roles?.TryAdd(role, leaf.Type);
                    slots.Slots[slots.Count] = new UnitSlot
                    {
                        Role = role, Health = (Half)UnitSplits.SlotFullHealth, Stress = (Half)0f,
                        Ammo = (ushort)Math.Clamp(UnitAmmunition.BasicLoad(db, leaf.Type), 0, ushort.MaxValue),
                        CompositeSlot = (byte)(k + 1),
                    };
                    slots.Count++;
                    continue;
                }
                AddHolding(db, ref holdings, leaf.Type);
            }
            return dropped;
        }

        // ── ⭐ CE-18087 (tutorial T73) — the ammunition an authored unit STARTS with ─────────────────────────────────────────────────

        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ITkbDatabase, System.Collections.Concurrent.ConcurrentDictionary<long, long>> FullLoads = new();

        /// <summary>The rounds a unit of <paramref name="type"/> is filled with (men and holdings; 0 = no composite). Built once per TKB and type.</summary>
        private static long FullLoad(ITkbDatabase db, TkbTypeId type)
        {
            var table = FullLoads.GetValue(db, static _ => new());
            if (table.TryGetValue(type.Value, out long n)) return n;
            Build(db, type, out var slots, out var holdings);
            table[type.Value] = n = Rounds(in slots, in holdings);
            return n;
        }

        private static long Rounds(in UnitSlotTable slots, in UnitHoldings holdings)
        {
            long n = 0;
            for (int i = 0; i < slots.Count; i++) n += slots.Slots[i].Ammo;
            for (int i = 0; i < holdings.Count; i++) if (holdings.Items[i].Kind != HoldingKind.Sensor) n += holdings.Items[i].Ammo;
            return n;
        }

        private static bool Authorable(EntityRepository repo, Entity unit, out ITkbDatabase db, out TkbTypeId type)
        {
            db = null!; type = default;
            if (!repo.IsComponentTypeRegistered<UnitSlotTable>() || !repo.IsComponentTypeRegistered<UnitHoldings>() || !repo.HasSingletonManaged<ITkbDatabase>()
                || !repo.HasComponent<AggregateUnit>(unit) || !repo.HasComponent<TkbIdentity>(unit)
                || repo.GetComponentRO<AggregateUnit>(unit).Effective != AggregateResolution.Stochastic) return false;
            db = repo.GetSingletonManaged<ITkbDatabase>()!; type = repo.GetComponentRO<TkbIdentity>(unit).TkbType;
            return db != null && FullLoad(db, type) > 0;
        }

        /// <summary>The part (0 … 1) of its full load a stochastic unit has: a unit not filled yet starts full. False for anything else, and for a unit whose load is unknown.</summary>
        public static bool TryAmmunition(EntityRepository repo, Entity unit, out float share)
        {
            share = 0f;
            if (!Authorable(repo, unit, out var db, out var type)) return false;
            if (!repo.HasComponent<UnitSlotTable>(unit) || repo.GetComponentRO<UnitSlotTable>(unit).Count == 0) { share = 1f; return true; }
            if (UnitAmmunition.TryShare(repo, unit, out share)) return true;   // the men in the fight only: the SITREP's number
            share = Math.Clamp((float)Rounds(in repo.GetComponentRO<UnitSlotTable>(unit), repo.HasComponent<UnitHoldings>(unit) ? repo.GetComponentRO<UnitHoldings>(unit) : default) / FullLoad(db, type), 0f, 1f);
            return true;
        }

        /// <summary>Gives every man and every holding <paramref name="share"/> of his full load. A unit not filled yet is filled here (the fill system leaves an authored table alone).</summary>
        public static bool SetAmmunition(EntityRepository repo, Entity unit, float share)
        {
            if (!Authorable(repo, unit, out var db, out var type)) return false;
            share = Math.Clamp(share, 0f, 1f);
            Build(db, type, out var fullSlots, out var fullHoldings);
            if (!repo.HasComponent<UnitSlotTable>(unit)) repo.AddComponent(unit, fullSlots);
            else if (repo.GetComponentRO<UnitSlotTable>(unit).Count == 0) repo.GetComponentRW<UnitSlotTable>(unit) = fullSlots;
            if (!repo.HasComponent<UnitHoldings>(unit)) repo.AddComponent(unit, fullHoldings);
            else if (repo.GetComponentRO<UnitHoldings>(unit).Count == 0) repo.GetComponentRW<UnitHoldings>(unit) = fullHoldings;

            if (repo.GetComponentRO<AggregateUnit>(unit).Echelon == 0 && db.TryGetByType(type, out var t) && t?.GetDescriptor<TkbCompositionDef>() is { } comp && EchelonOf(comp.Echelon) != 0)
                repo.GetComponentRW<AggregateUnit>(unit).Echelon = EchelonOf(comp.Echelon);   // the fill system sets it only on a unit it fills itself

            ref var slots = ref repo.GetComponentRW<UnitSlotTable>(unit);
            for (int i = 0; i < slots.Count; i++)
                for (int k = 0; k < fullSlots.Count; k++)
                    if (fullSlots.Slots[k].CompositeSlot == slots.Slots[i].CompositeSlot) { slots.Slots[i].Ammo = (ushort)MathF.Round(fullSlots.Slots[k].Ammo * share); break; }
            ref var holdings = ref repo.GetComponentRW<UnitHoldings>(unit);
            for (int i = 0; i < holdings.Count; i++)
                for (int k = 0; k < fullHoldings.Count; k++)
                    if (fullHoldings.Items[k].Type == holdings.Items[i].Type) { holdings.Items[i].Ammo = (uint)Math.Round(fullHoldings.Items[k].Ammo * (double)share); break; }
            return true;
        }

        private static void AddHolding(ITkbDatabase db, ref UnitHoldings h, TkbTypeId type)
        {
            int basic = UnitAmmunition.BasicLoad(db, type);
            for (int i = 0; i < h.Count; i++)
                if (h.Items[i].Type == type)
                {
                    h.Items[i].Count++; h.Items[i].Operational++; h.Items[i].Ammo += (uint)Math.Max(0, basic);
                    return;
                }
            if (h.Count >= UnitHoldings.Capacity) return;
            db.TryGetByType(type, out var t);
            var locoDto = t?.GetDescriptor<LocomotionDto>();
            var loco = locoDto?.Class ?? LocomotionClass.Unknown;
            bool vehicle = loco is LocomotionClass.Wheeled or LocomotionClass.Tracked or LocomotionClass.Amphibious or LocomotionClass.Rotorcraft or LocomotionClass.FixedWing;
            h.Items[h.Count++] = new UnitHolding
            {
                Type = type, Count = 1, Operational = 1, Ammo = (uint)Math.Max(0, basic),
                Kind = vehicle ? HoldingKind.Vehicle : HoldingKind.Weapon,
                Mobility = loco == LocomotionClass.Tracked || locoDto?.Tracks > 0 ? HoldingMobility.Tracked : vehicle ? HoldingMobility.Wheeled : HoldingMobility.NoMobility,   // ⭐ CE-3856 (VW-11a) — the running gear
            };
        }

        /// <summary>⭐ CE-8013 ① — the TKB type of the unit's composite slot <paramref name="compositeSlot"/> (1-based, as filled), for
        /// <see cref="BusResolutionSwitch.ChildType"/>.</summary>
        public static TkbTypeId ChildType(ITkbDatabase db, TkbTypeId unitType, int compositeSlot)
        {
            var leaves = Leaves(db, unitType);
            int k = compositeSlot - 1;
            return k >= 0 && k < leaves.Count ? leaves[k].Type : default;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-8307</c> (R-8382 / R-8385; DESIGN_Split_One_Level.md) — the unit's DIRECT subordinates, what its split creates (X-5 / D-P7: one
        /// level at a time), for <see cref="BusResolutionSwitch.Composition"/>: one <see cref="SplitChild"/> per composite slot INSTANCE in
        /// declaration order — its key (1-based), type, designation, the leaves under it (the SAME flattening <see cref="Leaves"/> numbers, so the
        /// ranges tile 1 … Leaves.Count) and whether it is itself a composite (⇒ a stochastic unit of its echelon). Empty when the type has no
        /// composite. A platoon (305) gives 3 squads over leaves 1–10 / 11–20 / 21–30; a squad (302) gives its 10 men with key == leaf.
        /// </summary>
        public static List<SplitChild> Composition(ITkbDatabase db, TkbTypeId unitType)
        {
            var list = new List<SplitChild>();
            if (!db.TryGetByType(unitType, out var t) || t?.GetDescriptor<TkbCompositionDef>() is not { } comp || comp.Subordinates.Count == 0) return list;
            int leaf = 1, key = 0;
            foreach (var slot in comp.Subordinates)
                for (int i = 0; i < slot.Count; i++)
                {
                    key++;
                    bool unit = db.TryGetByType(slot.TkbType, out var ct) && ct?.GetDescriptor<TkbCompositionDef>() is { Subordinates.Count: > 0 };
                    int leaves = unit ? Math.Max(1, CountLeaves(db, slot.TkbType, 1)) : 1;
                    byte echelon = unit ? EchelonOf(ct!.GetDescriptor<TkbCompositionDef>()!.Echelon) : (byte)0;
                    list.Add(new SplitChild(key, slot.TkbType, slot.Designation, leaf, leaves, unit, echelon));
                    leaf += leaves;
                }
            return list;
        }

        /// <summary>The leaves under <paramref name="type"/> as <see cref="Expand"/> counts them from depth <paramref name="depth"/> (no allocation).</summary>
        private static int CountLeaves(ITkbDatabase db, TkbTypeId type, int depth)
        {
            if (!db.TryGetByType(type, out var t) || t == null) return 0;
            var comp = t.GetDescriptor<TkbCompositionDef>();
            if (comp == null || comp.Subordinates.Count == 0 || depth >= MaxDepth) return depth > 0 ? 1 : 0;
            int n = 0;
            foreach (var slot in comp.Subordinates)
                for (int i = 0; i < slot.Count; i++) n += CountLeaves(db, slot.TkbType, depth + 1);
            return n;
        }

        /// <summary>⭐ CE-8307 — how many DIRECT subordinates the split of <paramref name="unitType"/> creates (persons and composites; −1 when it has no composite). No allocation.</summary>
        public static int DirectChildren(ITkbDatabase db, TkbTypeId unitType)
        {
            if (!db.TryGetByType(unitType, out var t) || t?.GetDescriptor<TkbCompositionDef>() is not { } comp || comp.Subordinates.Count == 0) return -1;
            int n = 0;
            for (int i = 0; i < comp.Subordinates.Count; i++)
            {
                var sub = comp.Subordinates[i];
                // ⭐ CE-8307 (R-8398, review F12) — only what a split CREATES: a person or a composite; a vehicle / system leaf never is (F-SOL-1)
                bool created = IsPerson(db, sub.TkbType)
                               || db.TryGetByType(sub.TkbType, out var st) && st?.GetDescriptor<TkbCompositionDef>() is { Subordinates.Count: > 0 };
                if (created) n += sub.Count;
            }
            return n;
        }

        /// <summary>⭐ CE-8307 (R-8388) — does the split of <paramref name="unitType"/> create UNITS (a direct subordinate is itself a composite: a
        /// platoon's squads) rather than men? No allocation.</summary>
        public static bool SplitsIntoUnits(ITkbDatabase db, TkbTypeId unitType)
        {
            if (!db.TryGetByType(unitType, out var t) || t?.GetDescriptor<TkbCompositionDef>() is not { } comp) return false;
            for (int i = 0; i < comp.Subordinates.Count; i++)
                if (db.TryGetByType(comp.Subordinates[i].TkbType, out var ct) && ct?.GetDescriptor<TkbCompositionDef>() is { Subordinates.Count: > 0 }) return true;
            return false;
        }

        /// <summary>⭐⭐ CE-8307 (R-8389) — <see cref="UnitSplits.RostersItsChildren"/> for <paramref name="unit"/>: its composite's DIRECT count (the
        /// children its split creates), else — no TKB, no composite — its slot table's count (each slot a man). The behaviours side of the ONE rule.</summary>
        public static bool RostersItsChildren(EntityRepository repo, Entity unit)
        {
            int n = -1;
            if (repo.HasSingletonManaged<ITkbDatabase>() && repo.IsComponentTypeRegistered<TkbIdentity>() && repo.HasComponent<TkbIdentity>(unit)
                && repo.GetSingletonManaged<ITkbDatabase>() is { } db)
                n = DirectChildren(db, repo.GetComponentRO<TkbIdentity>(unit).TkbType);
            if (n < 0)
                n = repo.IsComponentTypeRegistered<UnitSlotTable>() && repo.HasComponent<UnitSlotTable>(unit) ? repo.GetComponentRO<UnitSlotTable>(unit).Count : 0;
            return UnitSplits.RostersItsChildren(n);
        }

        /// <summary>⭐ <c>X-2</c> X2-B (R-8354) — the designation of the unit's composite slot <paramref name="compositeSlot"/> (1-based, as filled; the
        /// SAME leaf as <see cref="ChildType"/>), for <see cref="BusResolutionSwitch.ChildDesignation"/>: what the released man is in the roster.</summary>
        public static TacticalDesignation ChildDesignation(ITkbDatabase db, TkbTypeId unitType, int compositeSlot)
        {
            var leaves = Leaves(db, unitType);
            int k = compositeSlot - 1;
            return k >= 0 && k < leaves.Count ? leaves[k].Designation : TacticalDesignation.Undefined;
        }
    }

    /// <summary>
    /// ⭐⭐ <c>CE-8016</c> — fills an AUTHORED stochastic unit at spawn: a unit with <see cref="AggregateUnit"/> (stochastic), a TKB type, and no
    /// (or an empty) <see cref="UnitSlotTable"/> gets its slots and holdings from its composite, and its echelon if unset; the role → soldier
    /// map feeds <see cref="KillerVictimTkb.PersonalSoldiers"/> (first seen wins). Serial, the unit's owner only; a unit is filled once (it then
    /// has slots). 0 B once nothing is left to fill.
    /// </summary>
    [UpdateInPhase(SystemPhase.Simulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public sealed class StochasticUnitFillSystem : IEcsModuleSystem
    {
        private readonly bool _gateOnAuthority;
        private EntityQuery? _units;
        private EntityRepository? _queriesFor;
        [Fdp.Core.WorldDerived("role to TKB type memo built from the TKB (Build) on demand")]
        private readonly Dictionary<SlotRole, TkbTypeId> _roles = new();

        public StochasticUnitFillSystem(bool gateOnAuthority = false) => _gateOnAuthority = gateOnAuthority;

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<AggregateUnit>() || !repo.IsComponentTypeRegistered<UnitSlotTable>()
                || !repo.IsComponentTypeRegistered<UnitHoldings>() || !repo.IsComponentTypeRegistered<TkbIdentity>() || !repo.HasSingletonManaged<ITkbDatabase>()) return;
            if (!ReferenceEquals(_queriesFor, repo))
            {
                _units = repo.Query().With<AggregateUnit>().With<TkbIdentity>().WithOwnedWhen<AggregateUnit>(_gateOnAuthority).Build();
                _queriesFor = repo;
            }
            ITkbDatabase? db = null;
            bool squadState = repo.IsComponentTypeRegistered<Fdp.Toolkit.Squad.SquadCognitiveState>();
            foreach (var e in _units!)
            {
                if (repo.GetComponentRO<AggregateUnit>(e).Effective != AggregateResolution.Stochastic) continue;
                // ⭐ CE-8021 (agg-behaviors' F-11) — the unit's own contact pool (N-2): a memberless unit gets none from
                // SquadStateProvisioning (it provisions commanders WITH subordinates), so its sensing reported into nothing
                if (squadState && !repo.HasComponent<Fdp.Toolkit.Squad.SquadCognitiveState>(e)) repo.AddComponent(e, new Fdp.Toolkit.Squad.SquadCognitiveState());
                bool authored = repo.HasComponent<UnitSlotTable>(e) && repo.GetComponentRO<UnitSlotTable>(e).Count > 0;
                if (authored && KillerVictimTkb.PersonalSoldiers != null) continue;   // the steady state: one read, nothing built
                db ??= repo.GetSingletonManaged<ITkbDatabase>();
                if (db == null) return;
                var type = repo.GetComponentRO<TkbIdentity>(e).TkbType;
                if (authored)   // ⭐ CE-18087 — a unit saved with its own slots still feeds the role → soldier map (⛔ a scenario with only such units had none: their ammunition was "unknown")
                {
                    StochasticUnitFill.Build(db, type, out _, out _, _roles);
                    if (_roles.Count > 0) KillerVictimTkb.PersonalSoldiers = new Dictionary<SlotRole, TkbTypeId>(_roles);
                    continue;
                }
                StochasticUnitFill.Build(db, type, out var slots, out var holdings, _roles);
                if (slots.Count == 0 && holdings.Count == 0) continue;   // no composite: nothing to fill (said by the empty table)
                if (repo.HasComponent<UnitSlotTable>(e)) repo.GetComponentRW<UnitSlotTable>(e) = slots; else repo.AddComponent(e, slots);
                if (!repo.HasComponent<UnitHoldings>(e) || repo.GetComponentRO<UnitHoldings>(e).Count == 0)
                {
                    if (repo.HasComponent<UnitHoldings>(e)) repo.GetComponentRW<UnitHoldings>(e) = holdings; else repo.AddComponent(e, holdings);
                }
                if (db.TryGetByType(type, out var t) && t?.GetDescriptor<TkbCompositionDef>() is { } comp)
                {
                    ref var u = ref repo.GetComponentRW<AggregateUnit>(e);
                    if (u.Echelon == 0) u.Echelon = StochasticUnitFill.EchelonOf(comp.Echelon);
                }
                if (KillerVictimTkb.PersonalSoldiers == null && _roles.Count > 0)
                    KillerVictimTkb.PersonalSoldiers = new Dictionary<SlotRole, TkbTypeId>(_roles);
            }
        }
    }
}
