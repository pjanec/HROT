using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Combat
{
    /// <summary>
    /// ⭐⭐ M8 (D-I, W-6; <c>docs/designs/vehicle-tactics/DESIGN_Missiles_And_Ammo.md</c> §2) — the weapon brain's ROUND choice, and the
    /// one expected-damage rule both the choice and the AI's effectiveness input read (R-212 A1 — no second formula): ONE round of
    /// <c>ammo</c> from this mount, on the face the shot would meet (eye → the target's middle, <see cref="ArmorModel.FacingOfArrival"/>),
    /// against the armour column its penetrator reads; a warhead with an area effect adds its fragments (kinetic, vs that face) and —
    /// on an unarmoured target (no hull) — its blast, both at distance 0. Divided by the target's maximum health, capped at 1.
    /// </summary>
    public static class AmmoChoice
    {
        /// <summary>Values closer than this are a tie — and a tie keeps the loaded round (no needless switch).</summary>
        public const float Tie = 1e-4f;

        /// <summary>The armour (mm) the shot of <paramref name="ammo"/> from <paramref name="shooter"/> would meet on <paramref name="target"/>:
        /// the face from the shooter's EYE to the target's middle (the line <c>FireProcessingSystem</c> flies), the column its penetrator
        /// reads. 0 when either has no position or the target declares no armour.</summary>
        public static float ArmourFacing(EntityRepository world, Entity shooter, Entity target, long ammo)
            => ArmourFacing(world, shooter, target, CombatTkb.PenetratorOf(world, ammo));

        private static float ArmourFacing(EntityRepository world, Entity shooter, Entity target, Penetrator penetrator)
        {
            if (!world.HasComponent<SimTransform>(target) || !world.HasComponent<SimTransform>(shooter)) return 0f;
            var eye = Fdp.Toolkit.Perception.LineOfSight.TerrainWorldLosStrategy.EyeOf(world, shooter, HitModel.LogicalStance(world, shooter));   // ⭐ CE-3257
            var middle = AimPoint.Middle(world, target, out _, out _);
            var facing = ArmorModel.FacingOfArrival(world.GetComponent<SimTransform>(target), middle - eye);
            return ArmorModel.ArmourFor(CombatTkb.PlatformOf(world, target), facing, penetrator) * LethalityScales.Armour(world);   // ⭐ CE-6016 (LS-4) — the same scale the hit applies
        }

        /// <summary>The damage ONE round of <paramref name="ammo"/> from <paramref name="mount"/> is expected to do to
        /// <paramref name="target"/> (direct hit + the warhead's area at distance 0). <paramref name="shooter"/> is the unit (the owner of
        /// a mount child).</summary>
        public static float ExpectedDamage(EntityRepository world, Entity shooter, Entity target, WeaponMountDto? mount, long ammo)
        {
            var (direct, area) = Split(world, shooter, target, mount, ammo);
            return direct + area;
        }

        /// <summary>⭐ <c>CE-2187</c> (§3c) — may <paramref name="ammo"/> be fired at <paramref name="target"/>: its missile's
        /// <c>TargetDomain</c> (Either for every other round) against what the target is — Air for an aircraft (<c>Locomotions.InAir</c>,
        /// by its locomotion class: a helicopter on its pad too), Ground otherwise.</summary>
        public static bool InDomain(EntityRepository world, Entity target, long ammo)
        {
            var missile = CombatTkb.MissileOf(world, ammo);
            // ⭐ CE-4617 (B-3, RS-8) — a seeker that cannot lock a target this small (an FPV for the radar SAM): never this round
            if (missile is { MinTargetRcsM2: > 0f } && !target.IsNull && world.IsAlive(target)
                && Fdp.Toolkit.Perception.Radar.RadarEmissions.CrossSectionOf(world, target) < missile.MinTargetRcsM2) return false;
            var domain = missile?.TargetDomain ?? Fdp.Toolkit.Tkb.Domain.TargetDomain.Either;
            if (domain == Fdp.Toolkit.Tkb.Domain.TargetDomain.Either || target.IsNull || !world.IsAlive(target)) return true;
            // ⭐ airborne insertion B-6 (D-4) — a man coming down a rope or under a canopy is neither an aircraft nor a ground target for a
            //   GUIDED round: a Stinger never locks him, a Javelin never picks him; a gun (Either) still shoots him
            if (Fdp.Toolkit.Motion.Locomotions.Of(world, target) is Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rope or Fdp.Toolkit.Tkb.Domain.LocomotionClass.Parachute)
                return false;
            bool air = Fdp.Toolkit.Motion.Locomotions.InAir(world, target);
            return domain == (air ? Fdp.Toolkit.Tkb.Domain.TargetDomain.Air : Fdp.Toolkit.Tkb.Domain.TargetDomain.Ground);
        }

        /// <summary>The direct-hit and the area part of <see cref="ExpectedDamage"/>.</summary>
        private static (float Direct, float Area) Split(EntityRepository world, Entity shooter, Entity target, WeaponMountDto? mount, long ammo)
        {
            // ⭐ CE-2187 (DESIGN_Missiles_And_Ammo §3c, AD1) — a guided round of the WRONG domain is worth nothing: a MANPADS against a truck,
            //   an ATGM against a flying helicopter. The one gate for the round choice, the mount ranking and Sufficient.
            if (!InDomain(world, target, ammo)) return (0f, 0f);
            // ⛔ CE-2188 (BS-1-DESIGN §5.4c) — a flare / chaff DISPENSER (its expendables) hurts nothing: worth 0, so it is never chosen
            if ((mount != null && Fdp.Toolkit.Tkb.Domain.WeaponCategories.IsSelfProtection(mount.Category)) || Munitions.IsExpendable(world, ammo)) return (0f, 0f);   // ⭐ CE-4670 — + smoke dischargers
            var (pen, dmg) = CombatTkb.RoundOf(world, mount, ammo);
            var penetrator = CombatTkb.PenetratorOf(world, ammo);
            float armour = pen > 0f ? ArmourFacing(world, shooter, target, penetrator) : 0f;
            float direct = ArmorModel.HitDamage(pen, dmg, armour);
            float area = 0f;
            if (CombatTkb.WarheadOf(world, ammo) is { HasAreaEffect: true } w)
            {
                float kinetic = penetrator == Penetrator.Kinetic && pen > 0f ? armour : ArmourFacing(world, shooter, target, Penetrator.Kinetic);
                // ⭐ CE-3203 (Building Interiors §3k.1) — the burst's own law, a metre from a man / a weapon, at a hull's skin
                var platformOf = CombatTkb.PlatformOf(world, target);
                var (kind, size, at) = Systems.AreaEffectSystem.FragmentTargetOf(world, target, platformOf,
                    Fdp.Toolkit.Physics.Components.PhysicsColliderReaders.HullHeight(world, target), Fdp.Toolkit.Tkb.Domain.StanceId.Standing, 1f);
                area += AreaEffect.Fragments(w, kind, size, at, kinetic, 1f)?.Damage
                        ?? w.FragmentDamage * ArmorModel.PenetrationChance(w.FragmentPenetrationMm, kinetic);
                // ⭐ R-2019 D-M2 — the burst's own rule (R-212 A1): blast × the target's susceptibility (a person 1, a pickup 1, an MBT 0)
                area += w.BlastLethalDamage * ArmorModel.BlastSusceptibility(CombatTkb.PlatformOf(world, target),
                    Fdp.Toolkit.Physics.Components.PhysicsColliderReaders.HullHeight(world, target));
            }
            return (direct, area);
        }

        /// <summary>⭐ D-I — the value of one round: <see cref="ExpectedDamage"/> ÷ the target's maximum health (its own
        /// <see cref="Health.Max"/>, else its TKB <c>MaxHealth</c>), capped at 1. A target with no maximum scores the raw damage / 100.</summary>
        public static float ValueOf(EntityRepository world, long ammo, WeaponMountDto? mount, Entity shooter, Entity target)
            => Score(world, ammo, mount, shooter, target).Value;

        /// <summary>The value and, as the tie-break, the AREA damage: when every round kills (a man — the value caps at 1), the one
        /// that also sprays the room around him wins (HE against men and technicals, D-I).</summary>
        private static (float Value, float Area) Score(EntityRepository world, long ammo, WeaponMountDto? mount, Entity shooter, Entity target)
        {
            float maxHealth = world.HasComponent<Health>(target) ? world.GetComponentRO<Health>(target).Max : 0f;
            if (maxHealth <= 0f) maxHealth = CombatTkb.PlatformOf(world, target)?.MaxHealth ?? 0f;
            if (maxHealth <= 0f) maxHealth = 100f;
            var (direct, area) = Split(world, shooter, target, mount, ammo);
            return (MathF.Min(1f, (direct + area) / maxHealth), area);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2186</c> (W2, R-2020; DESIGN_Missiles_And_Ammo §2b) — is <paramref name="ammo"/> ENOUGH against <paramref name="target"/>:
        /// the burst of <paramref name="rounds"/> (≥ 1) is expected to kill it — <see cref="ValueOf"/> × rounds ≥ 1. The ONE sufficiency rule:
        /// the round choice (<see cref="Best"/>) and the air attack's mount pick (behaviors, B12) both call it.
        /// </summary>
        public static bool Sufficient(EntityRepository world, WeaponMountDto? mount, long ammo, Entity shooter, Entity target, int rounds)
            => ValueOf(world, ammo, mount, shooter, target) * Math.Max(1, rounds) >= 1f - Tie;

        /// <summary>
        /// The index of the best round in <paramref name="load"/> against <paramref name="target"/> — only types with rounds left.
        /// ⭐ <c>CE-2186</c> — when EVERY such type has a cost (<see cref="CombatTkb.CostOf"/>): the CHEAPEST that is
        /// <see cref="Sufficient"/> for the action's <paramref name="rounds"/> (a cost tie: the higher value, then the loaded one); none
        /// sufficient, or any type without a cost ⇒ the rule before: the higher value wins, then (all equal) the larger area effect; a tie on
        /// both keeps the loaded one. −1 when nothing is left.
        /// </summary>
        public static int Best(EntityRepository world, in AmmoLoadout load, WeaponMountDto? mount, Entity shooter, Entity target, int rounds = 1)
        {
            int cheapest = CheapestSufficient(world, in load, mount, shooter, target, rounds);
            if (cheapest >= 0) return cheapest;
            int best = -1; (float Value, float Area) bestScore = (float.NegativeInfinity, float.NegativeInfinity);
            if (load.Loaded < load.Count && load.RoundsAt(load.Loaded) > 0)
            {
                best = load.Loaded;
                bestScore = Score(world, load.AmmoAt(load.Loaded), mount, shooter, target);
            }
            for (int i = 0; i < load.Count; i++)
            {
                if (i == load.Loaded || load.RoundsAt(i) <= 0) continue;
                var v = Score(world, load.AmmoAt(i), mount, shooter, target);
                bool better = v.Value > bestScore.Value + Tie
                              || (MathF.Abs(v.Value - bestScore.Value) <= Tie && v.Area > bestScore.Area + Tie);
                if (better) { best = i; bestScore = v; }
            }
            return best;
        }

        /// <summary>⭐ <c>CE-2186</c> — the cheapest sufficient type in <paramref name="load"/>, or −1 when any type with rounds left has no
        /// cost (the old rule applies) or none is sufficient.</summary>
        private static int CheapestSufficient(EntityRepository world, in AmmoLoadout load, WeaponMountDto? mount, Entity shooter, Entity target, int rounds)
        {
            int pick = -1; float pickCost = float.PositiveInfinity, pickValue = float.NegativeInfinity;
            for (int i = 0; i < load.Count; i++)
            {
                if (load.RoundsAt(i) <= 0) continue;
                long ammo = load.AmmoAt(i);
                float cost = CombatTkb.CostOf(world, ammo);
                if (cost <= 0f) return -1;                            // a type without a cost: no cost rule for this loadout
                if (!Sufficient(world, mount, ammo, shooter, target, rounds)) continue;
                float value = ValueOf(world, ammo, mount, shooter, target);
                bool better = cost < pickCost - Tie
                              || (MathF.Abs(cost - pickCost) <= Tie && (value > pickValue + Tie
                                  || (MathF.Abs(value - pickValue) <= Tie && i == load.Loaded)));
                if (better) { pick = i; pickCost = cost; pickValue = value; }
            }
            return pick;
        }

        /// <summary>
        /// ⭐ D-I — the round for this engagement, chosen ONCE per target (or again when the loaded type runs out): a different round
        /// starts a switch of one reload (<paramref name="reloadSeconds"/>). True while the switch runs (the weapon holds). A mount with
        /// no <see cref="AmmoLoadout"/> never switches.
        /// </summary>
        public static bool Choose(EntityRepository world, Entity mountEntity, WeaponMountDto? mount, Entity shooter, Entity target, float reloadSeconds,
                                  int rounds = 1)
        {
            if (!world.IsComponentTypeRegistered<AmmoLoadout>() || !world.HasComponent<AmmoLoadout>(mountEntity)) return false;
            ref var load = ref world.GetComponentRW<AmmoLoadout>(mountEntity);
            if (load.ChosenFor != target || load.RoundsAt(load.Loaded) <= 0)
            {
                int best = Best(world, load, mount, shooter, target, rounds);   // ⭐ CE-2186 — enough for the action's burst
                load.ChosenFor = target;
                if (best >= 0 && best != load.Loaded)
                {
                    load.Loaded = (byte)best;
                    load.SwitchRemaining = MathF.Max(Fdp.Toolkit.Tkb.Parameters.EngineFallbacks.ReloadSecondsOrFallback(reloadSeconds), float.Epsilon);
                }
            }
            return load.SwitchRemaining > 0f;
        }

        /// <summary>⭐ <c>CE-7025</c> (IF-5) — the first loadout entry of <paramref name="mountEntity"/> whose round's warhead is
        /// <paramref name="kind"/> and has rounds left; −1 when none.</summary>
        public static int IndexOfKind(EntityRepository world, Entity mountEntity, Fdp.Toolkit.Tkb.Domain.WarheadKind kind)
        {
            if (!world.IsComponentTypeRegistered<AmmoLoadout>() || !world.HasComponent<AmmoLoadout>(mountEntity)) return -1;
            ref readonly var load = ref world.GetComponentRO<AmmoLoadout>(mountEntity);
            for (int i = 0; i < load.Count; i++)
                if (load.RoundsAt(i) > 0 && CombatTkb.WarheadOf(world, load.AmmoAt(i)) is { } w && w.Kind == kind) return i;
            return -1;
        }

        /// <summary>⭐ <c>CE-2278</c> (DA-12) — whether <paramref name="unit"/>'s TYPE carries a round of <paramref name="kind"/> in any mount's loadout
        /// (a TKB fact: what a squad leader knows of his men's kit without reading their mounts — no cross-entity component read). No allocation.</summary>
        public static bool TypeCarries(EntityRepository world, Entity unit, Fdp.Toolkit.Tkb.Domain.WarheadKind kind)
        {
            if (!CombatTkb.TryGetTemplate(world, unit, out var t) || t.GetDescriptor<WeaponSuiteDto>() is not { } suite) return false;
            for (int m = 0; m < suite.Mounts.Count; m++)
            {
                var load = suite.Mounts[m].Loadout;
                for (int i = 0; i < load.Count; i++)
                    if (CombatTkb.WarheadOf(world, unchecked((long)load[i].AmmoGuid)) is { } w && w.Kind == kind) return true;
            }
            return false;
        }

        /// <summary>⭐ <c>CE-2278</c> (DA-12) — the index of <paramref name="unit"/>'s OWN mount that carries a round of <paramref name="kind"/> in its
        /// loadout (the smoke grenade beside his M67s); −1 when none. Mount 0 (his own WeaponState) is checked first. No allocation.</summary>
        public static int MountIndexWithKind(EntityRepository world, Entity unit, Fdp.Toolkit.Tkb.Domain.WarheadKind kind)
        {
            if (IndexOfKind(world, unit, kind) >= 0) return 0;
            if (!world.IsComponentTypeRegistered<WeaponMountInfo>()) return -1;
            Span<Entity> mounts = stackalloc Entity[8];
            int n = WeaponMountQuery.EnumerateMounts(world, unit, mounts);
            for (int i = 0; i < n; i++)
                if (world.HasComponent<WeaponMountInfo>(mounts[i]) && IndexOfKind(world, mounts[i], kind) >= 0)
                    return world.GetComponentRO<WeaponMountInfo>(mounts[i]).MountIndex;
            return -1;
        }

        /// <summary>⭐ <c>CE-7025</c> (IF-5) — load loadout entry <paramref name="index"/> in <paramref name="mountEntity"/>: a different round
        /// starts a switch of one reload (as <see cref="Choose"/>'s). True while the switch runs (the weapon holds). No loadout ⇒ false.</summary>
        public static bool LoadIndex(EntityRepository world, Entity mountEntity, int index, float reloadSeconds)
        {
            if (!world.IsComponentTypeRegistered<AmmoLoadout>() || !world.HasComponent<AmmoLoadout>(mountEntity)) return false;
            ref var load = ref world.GetComponentRW<AmmoLoadout>(mountEntity);
            if (index < 0 || index >= load.Count) return false;
            if (load.Loaded != index)
            {
                load.Loaded = (byte)index;
                load.ChosenFor = Entity.Null;
                load.SwitchRemaining = MathF.Max(Fdp.Toolkit.Tkb.Parameters.EngineFallbacks.ReloadSecondsOrFallback(reloadSeconds), float.Epsilon);
            }
            return load.SwitchRemaining > 0f;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-11097</c> (DESIGN_Entity_Control §8e D-8; user: "Load the general-purpose round when a person takes over a tank") — a person has taken over the weapon: load its GENERAL-PURPOSE round, the
        /// loadout's high-explosive blast round (<see cref="Fdp.Toolkit.Tkb.Domain.WarheadKind.HighExplosive"/>: HE, HE-FRAG, HEI — ⛔ not a shaped charge, not a kinetic dart, not a grenade's
        /// <c>Fragmentation</c>) when it carries one with rounds left; otherwise the loaded round stays. ⭐ NO reload delay (a takeover is not a combat switch) and <c>ChosenFor</c> is cleared, so an AI that
        /// takes the weapon back chooses afresh. True when the loaded round changed. Called by the weapon task only (the weapon is its own entity's to write).
        /// </summary>
        public static bool LoadGeneralPurpose(EntityRepository world, Entity mountEntity)
        {
            int index = IndexOfKind(world, mountEntity, Fdp.Toolkit.Tkb.Domain.WarheadKind.HighExplosive);
            if (index < 0) return false;
            ref var load = ref world.GetComponentRW<AmmoLoadout>(mountEntity);
            if (load.Loaded == index) return false;
            load.Loaded = (byte)index;
            load.ChosenFor = Entity.Null;
            load.SwitchRemaining = 0f;
            return true;
        }

        /// <summary>
        /// ⭐ <c>CE-11100</c> (DD-040 D-4) — the operator's round PICK by index: load loadout entry <paramref name="index"/> of <paramref name="mountEntity"/> at the cost of ONE reload (as <see cref="Cycle"/> / <see cref="LoadIndex"/>).
        /// Ignored (false, nothing changes) when the index is out of range, the round is spent, it is already loaded, or the mount has no loadout. True while the switch it started runs.
        /// </summary>
        public static bool Pick(EntityRepository world, Entity mountEntity, int index, float reloadSeconds)
        {
            if (!world.IsComponentTypeRegistered<AmmoLoadout>() || !world.HasComponent<AmmoLoadout>(mountEntity)) return false;
            ref readonly var load = ref world.GetComponentRO<AmmoLoadout>(mountEntity);
            if (index < 0 || index >= load.Count || load.RoundsAt(index) <= 0 || load.Loaded == index) return false;
            return LoadIndex(world, mountEntity, index, reloadSeconds);
        }

        /// <summary>The munition type loaded in <paramref name="mountEntity"/> (0 = none: the mount's own <c>AmmoGuid</c> applies).</summary>
        public static long LoadedAmmo(EntityRepository world, Entity mountEntity)
            => world.IsComponentTypeRegistered<AmmoLoadout>() && world.HasComponent<AmmoLoadout>(mountEntity)
                ? world.GetComponentRO<AmmoLoadout>(mountEntity).LoadedAmmo : 0L;

        /// <summary>
        /// ⭐ CE-1079 (DESIGN_Entity_Control §8e D-2/D-3) — the OPERATOR's round choice: move the breech <paramref name="steps"/> types
        /// on (skipping types with no rounds left, wrapping). A different round costs one reload, as the AI's switch does (D-I);
        /// <c>ChosenFor</c> is cleared so an AI that takes the unit back chooses afresh. False when the mount has no loadout, or no
        /// other type has rounds.
        /// </summary>
        public static bool Cycle(EntityRepository world, Entity mountEntity, int steps, float reloadSeconds)
        {
            if (steps <= 0 || !world.IsComponentTypeRegistered<AmmoLoadout>() || !world.HasComponent<AmmoLoadout>(mountEntity)) return false;
            ref var load = ref world.GetComponentRW<AmmoLoadout>(mountEntity);
            if (load.Count < 2) return false;
            int at = load.Loaded;
            for (int step = 0; step < steps; step++)
            {
                int next = at;
                for (int k = 1; k <= load.Count; k++)
                {
                    int i = (at + k) % load.Count;
                    if (load.RoundsAt(i) > 0) { next = i; break; }
                }
                at = next;
            }
            if (at == load.Loaded) return false;
            load.Loaded = (byte)at;
            load.ChosenFor = Entity.Null;
            load.SwitchRemaining = MathF.Max(Fdp.Toolkit.Tkb.Parameters.EngineFallbacks.ReloadSecondsOrFallback(reloadSeconds), float.Epsilon);
            return true;
        }

        /// <summary>⭐ CE-1079 — a round switch is running on <paramref name="mountEntity"/> (the weapon holds, like a reload).</summary>
        public static bool Switching(EntityRepository world, Entity mountEntity)
            => world.IsComponentTypeRegistered<AmmoLoadout>() && world.HasComponent<AmmoLoadout>(mountEntity)
               && world.GetComponentRO<AmmoLoadout>(mountEntity).SwitchRemaining > 0f;

        /// <summary>One round of the loaded type leaves (call beside <see cref="Magazine.Spend"/>).</summary>
        public static void SpendLoaded(EntityRepository world, Entity mountEntity)
        {
            if (!world.IsComponentTypeRegistered<AmmoLoadout>() || !world.HasComponent<AmmoLoadout>(mountEntity)) return;
            ref var load = ref world.GetComponentRW<AmmoLoadout>(mountEntity);
            load.SetRounds(load.Loaded, Math.Max(0, load.RoundsAt(load.Loaded) - 1));
        }
    }
}
