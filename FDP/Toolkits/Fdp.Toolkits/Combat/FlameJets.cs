using System;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Combat
{
    /// <summary>
    /// ⭐ <c>CE-4635</c> (R-3111; docs/designs/weapons/DESIGN_Flame_Weapons.md F-1, §6) — what a unit's FLAME JET is right now, read from state that is
    /// already on every node: no component of its own. The jet is lit while the unit's ACTIVE mount (<see cref="WeaponPosture.ActiveMount"/>) is a
    /// <see cref="WeaponCategory.Flamethrower"/> whose last fuel shot (<see cref="WeaponAmmo.LastShotAtOf"/>) is younger than <see cref="LitSeconds"/>;
    /// it points at the posture's target (else its <see cref="WeaponPosture.Point"/>); its reach and cone come from the loaded munition's
    /// <see cref="WarheadDto"/>. ⭐ ONE rule — the flame system (who it reaches) and every renderer (what to draw) read this, so they cannot differ.
    /// <para>0 B per call (a struct out; the TKB lookups are cached by <see cref="CombatTkb"/>).</para>
    /// </summary>
    public static class FlameJets
    {
        /// <summary>A jet stays lit this long after its last fuel shot (s) — a flamethrower spends fuel every few frames while it fires.</summary>
        public const double LitSeconds = 0.25;
        /// <summary>A jet at a unit is aimed at its middle, this far above its position (m) — a man's chest; not its feet.</summary>
        public const float TargetMiddleM = 1f;

        /// <summary>A unit's flame jet as every node sees it.</summary>
        public readonly struct Jet
        {
            /// <summary>The unit's mount index (0 = its primary) — where the renderer anchors the jet (its muzzle).</summary>
            public readonly int Mount;
            /// <summary>What the jet is aimed at; <see cref="Entity.Null"/> ⇒ <see cref="AimPoint"/>.</summary>
            public readonly Entity Target;
            /// <summary>The aimed world point (the target's middle — its position + <see cref="TargetMiddleM"/> — when there is one, as of this read).</summary>
            public readonly WorldPoint AimPoint;
            /// <summary>The jet's reach (m) — it stops short where a wall stops it (the flame system's cone law).</summary>
            public readonly float RangeM;
            /// <summary>The cone's half-angle (radians).</summary>
            public readonly float HalfAngleRad;
            /// <summary>0..1 — how hard it burns (a renderer's brightness).</summary>
            public readonly float Intensity;
            /// <summary>When this burst began (sim s) — a renderer's ramp-up.</summary>
            public readonly double BurstStartedAt;
            /// <summary>How long what it lights burns (s; the munition's <see cref="WarheadDto.BurnSeconds"/>, 0 = not stated) — the simulation's.</summary>
            public readonly float BurnSeconds;

            /// <summary>⭐ <c>CE-3901</c> (§9 W-2) — what it throws: a flame or water.</summary>
            public readonly StreamKind Kind;
            /// <summary>⭐ <c>CE-3901</c> (W-3 / W-4) — the stream's speed at the nozzle (m/s): it falls on <see cref="StreamArc"/>; 0 = a flame's straight cone.</summary>
            public readonly float StreamSpeedMps;
            /// <summary>⭐ <c>CE-3901</c> (W-5) — water: litres per second, and the radius it wets where it lands (m).</summary>
            public readonly float FlowLps, SplashRadiusM;

            public Jet(int mount, Entity target, WorldPoint aim, float range, float halfAngleRad, float intensity, double burstStartedAt, float burnSeconds = 0f,
                       StreamKind kind = StreamKind.Flame, float streamSpeedMps = 0f, float flowLps = 0f, float splashRadiusM = 0f)
            {
                Mount = mount; Target = target; AimPoint = aim; RangeM = range; HalfAngleRad = halfAngleRad; Intensity = intensity; BurstStartedAt = burstStartedAt;
                BurnSeconds = burnSeconds; Kind = kind; StreamSpeedMps = streamSpeedMps; FlowLps = flowLps; SplashRadiusM = splashRadiusM;
            }

            /// <summary>Does the jet fall on an arc (a stream speed), rather than reach straight (the v1 cone)?</summary>
            public bool Arcs => StreamSpeedMps > 0f;
        }

        /// <summary>⭐ <c>CE-3901</c> (§9 W-2) — what a stream throws.</summary>
        public enum StreamKind : byte { Flame = 0, Water = 1 }

        /// <summary>Is <paramref name="unit"/>'s FLAME jet lit at <paramref name="now"/>? (<see cref="TryGetStream"/> narrowed to a flame — every flame reader asks this.)</summary>
        public static bool TryGet(EntityRepository world, Entity unit, double now, out Jet jet)
            => TryGetStream(world, unit, now, out jet) && jet.Kind == StreamKind.Flame;

        /// <summary>
        /// ⭐⭐ <c>CE-3901</c> (§9 W-2) — THE jet reader, flame OR water: the active mount is a stream mount (<see cref="WeaponCategories.IsStream"/>) whose last shot is
        /// younger than <see cref="LitSeconds"/>, its munition an incendiary with a reach (a flame) or water with a stream speed. ⛔ No second reader (ruling 9).
        /// </summary>
        public static bool TryGetStream(EntityRepository world, Entity unit, double now, out Jet jet)
        {
            jet = default;
            if (!world.IsComponentTypeRegistered<WeaponPosture>() || !world.IsComponentTypeRegistered<WeaponAmmo>()
                || !world.HasComponent<WeaponPosture>(unit) || !world.HasComponent<WeaponAmmo>(unit)) return false;
            ref readonly var posture = ref world.GetComponentRO<WeaponPosture>(unit);
            int mount = posture.ActiveMount;
            if (mount >= WeaponAmmo.MaxMounts) return false;   // 32 + k: a weapon system it controls — not a v1 jet
            ref readonly var ammo = ref world.GetComponentRO<WeaponAmmo>(unit);
            double last = ammo.LastShotAtOf(mount);
            if (!(now - last >= 0.0 && now - last < LitSeconds)) return false;   // never fired (−∞), or out
            if (CombatTkb.MountOf(world, unit, mount) is not { } dto || !dto.Category.IsStream()) return false;
            // the LOADED munition; 0 = the mount's own round (a mount with no loadout — 📌 measured: the flamethrower soldier's Load0 stays 0)
            long loaded = ammo.LoadedOf(mount);
            var warhead = loaded != 0 ? CombatTkb.WarheadOf(world, loaded) : CombatTkb.WarheadOf(world, dto);
            StreamKind kind;
            if (dto.Category == WeaponCategory.Flamethrower && warhead is { Kind: WarheadKind.Incendiary, FlameRangeM: > 0f }) kind = StreamKind.Flame;
            else if (dto.Category == WeaponCategory.WaterCannon && warhead is { Kind: WarheadKind.Water, StreamSpeedMps: > 0f }) kind = StreamKind.Water;
            else return false;
            var w = warhead!;
            var aim = posture.Point;
            if (!posture.Target.IsNull && world.IsAlive(posture.Target) && world.HasComponent<SimTransform>(posture.Target))
                aim = (WorldPoint)(world.GetComponentRO<SimTransform>(posture.Target).Position + new System.Numerics.Vector3(0f, 0f, TargetMiddleM));
            float range = kind == StreamKind.Flame ? w.FlameRangeM : StreamArc.Reach(w.StreamSpeedMps);
            jet = new Jet(mount, posture.Target, aim, range, w.FlameHalfAngleDeg * (MathF.PI / 180f),
                w.FlameIntensity > 0f ? MathF.Min(w.FlameIntensity, 1f) : 1f, ammo.BurstStartedAtOf(mount), w.BurnSeconds,
                kind, w.StreamSpeedMps, w.StreamFlowLps, w.SplashRadiusM);
            return true;
        }

        /// <summary>
        /// ⭐ <c>CE-4634</c> D-1 (DESIGN_Dragon DR-5) — where the jet LEAVES: the mount's MUZZLE when the type places one (a dragon's mouth at the end of its
        /// neck turret, a flame tank's nozzle) — <see cref="ShotOrigin.From"/>, the one rule a round starts by — else the shooter's eye (a man's flamethrower).
        /// Read by every flame reader (<c>FlameSystem</c>, <c>StructureFlameSystem</c>) so the jet the sim burns with is the jet the look draws.
        /// </summary>
        public static System.Numerics.Vector3 Origin(EntityRepository world, Entity unit, in Jet jet)
        {
            var eye = ShotOrigin.Eye(world, unit, out _);
            return ShotOrigin.From(world, unit, jet.Mount, eye, (System.Numerics.Vector3)jet.AimPoint, out _);
        }

        /// <summary>⭐ <c>CE-4634</c> D-1 (DR-6) — is <paramref name="man"/> aboard <paramref name="carrier"/> (its rider, its pillion)? A carrier's own riders are
        /// never in its own jet.</summary>
        public static bool RidesOn(EntityRepository world, Entity man, Entity carrier)
            => Fdp.Toolkit.Behavior.Riding.CarriedBy(world, man, carrier);   // ⭐ CE-3748 (C-1) — the one rule: seated or standing, at any depth

    }
}
