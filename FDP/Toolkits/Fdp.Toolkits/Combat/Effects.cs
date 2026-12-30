using System;
using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;

namespace Fdp.Toolkit.Combat
{
    /// <summary>
    /// ⭐ <c>CE-3219</c> (civilians B-1, CV-6 ⓐ, R-3013; docs/DESIGN_Civilians_And_Crowd_Control.md §7.3) — what a hit DOES besides its
    /// damage. Rides the one damage pipeline (<c>DamageAssessedEvent</c> → <c>EntityHitDamage</c> → the Health owner).
    /// </summary>
    public enum HitEffect : byte
    {
        /// <summary>Damage only (a bullet, a fragment, a blast) — every hit before CE-3219.</summary>
        Kinetic = 0,
        /// <summary>A baton round, a baton, a stone: knocks the man down.</summary>
        Blunt = 1,
        /// <summary>Tear gas: irritated (eyes, breath) for a while.</summary>
        Irritant = 2,
        /// <summary>A stun grenade: stunned for a while.</summary>
        Stun = 3,
        /// <summary>A shove (a shield line, later a water cannon): knocked down, briefly.</summary>
        Push = 4,
        /// <summary>
        /// ⭐⭐ <c>CE-1967</c> (R-2139) — a LETHAL blow that also knocks the man down: a vehicle striking or running over a person. ⛔ Unlike <see cref="Blunt"/>
        /// (a baton, a stone — non-lethal force, floored at the incapacitated line) its damage is NOT floored: it can kill. Appended: the value rides
        /// the wire as a byte (<c>EntityHitDamage.EffectKind</c>).
        /// </summary>
        Impact = 5,

        /// <summary>
        /// ⭐ <c>CE-4635</c> / <c>CE-4637</c> (R-3111; docs/designs/weapons/DESIGN_Flame_Weapons.md F-4) — set alight by a flame or napalm: burning for a
        /// while (<see cref="EffectState.BurningUntil"/>); the Health owner's <c>BurnSystem</c> burns him each second meanwhile. Appended (a wire byte).
        /// </summary>
        Burning = 6,

        /// <summary>
        /// ⭐ <c>CE-5079</c> (VC-2; docs/designs/vehicle-tactics/DESIGN_Vehicle_Collisions.md §1, R-5072) — a heavy hull drove OVER a light vehicle: a lethal blow
        /// (never floored); the Health owner marks the vehicle it kills <see cref="DestructionKind.Crushed"/>. Appended: rides the wire as a byte.
        /// </summary>
        Crush = 7,

        /// <summary>
        /// ⭐ <c>CE-13364</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §7) — two hulls ran into each other (<c>FrameContacts</c>): damage only, as
        /// <see cref="Kinetic"/>, but EVERYONE aboard is hurt with the hull (<c>EmbarkedStateSystem</c>), where a bullet meets one man at most. Appended (a wire byte).
        /// </summary>
        Collision = 8,
    }

    /// <summary>
    /// ⭐⭐ <c>CE-3219</c> (CV-6 ⓑ) — a person's STORED non-lethal effects: until when he is stunned, irritated, knocked down (sim seconds).
    /// ⛔ Never derived from Health — a stunned man is at full health; that is the case Injury_States' rule I1 names. Written only by
    /// <c>HealthApplicationSystem</c> on the Health owner, Brain group beside Health, replicated as <c>dtEffectState</c> (142).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.EffectState)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct EffectState
    {
        public SimInstant StunnedUntil;
        public SimInstant IrritatedUntil;
        public SimInstant KnockedDownUntil;
        /// <summary>⭐ ui finding F-3 (design §7.6) — 1 while the person cowers: a MODE its behaviour sets and clears (the CivilianHsm's
        /// Cower state), not a timed effect of a hit. Written through <see cref="Effects.SetCowering"/> on the brain owner.</summary>
        public byte Cowering;
        /// <summary>⭐ <c>CE-4635</c> (R-3111, flame weapons F-4) — until when the person is ON FIRE (a flame or napalm set him alight); the renderer
        /// draws flames on the body while <see cref="Effects.IsBurning(ISimulationView, Entity, double)"/>. Appended (the layout and the wire grow at the end).</summary>
        public SimInstant BurningUntil;
        /// <summary>⭐⭐ <c>CE-13328</c> (MD-1; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §20.1a) — 1 once a medic has
        /// STABILISED him: he is still Incapacitated and still needs a stretcher, but he no longer bleeds toward death
        /// (<c>BleedOutSystem</c> honours it). ⛔ NOT a heal — <see cref="CombatLife.Revive"/> is the heal, and it clears this with the rest of
        /// the state. Written only by the node that applies his Health (the <c>$stabilise</c> patch, the <c>$revive</c> path). Appended (the
        /// layout and the wire grow at the end, the <see cref="BurningUntil"/> precedent).</summary>
        public byte Stabilised;
    }

    /// <summary>⭐ <c>CE-3219</c> — the one reader and the one writer rule of <see cref="EffectState"/>.</summary>
    public static class Effects
    {
        /// <summary>Extends the effect <paramref name="kind"/> names to at least <paramref name="now"/> + <paramref name="seconds"/>
        /// (a second hit never shortens a running effect). Returns false when the kind has no stored effect (Kinetic) or no time.</summary>
        public static bool Apply(ref EffectState state, HitEffect kind, float seconds, double now)
        {
            if (seconds <= 0f) return false;
            double until = now + seconds;
            switch (kind)
            {
                case HitEffect.Blunt:
                case HitEffect.Impact:   // ⭐ CE-1967 — knocked down as a blunt hit, but lethal (no floor)
                case HitEffect.Push:     state.KnockedDownUntil = (SimInstant)(Math.Max(state.KnockedDownUntil, until)); return true;
                case HitEffect.Irritant: state.IrritatedUntil   = (SimInstant)(Math.Max(state.IrritatedUntil, until));   return true;
                case HitEffect.Stun:     state.StunnedUntil     = (SimInstant)(Math.Max(state.StunnedUntil, until));     return true;
                case HitEffect.Burning:  state.BurningUntil     = (SimInstant)(Math.Max(state.BurningUntil, until));     return true;   // ⭐ CE-4635
                default: return false;
            }
        }

        public static bool IsStunned(EntityRepository repo, Entity e)     => Read(repo, e, out var s) && s.StunnedUntil > HitModel.Now(repo);
        public static bool IsIrritated(EntityRepository repo, Entity e)   => Read(repo, e, out var s) && s.IrritatedUntil > HitModel.Now(repo);
        public static bool IsKnockedDown(EntityRepository repo, Entity e) => Read(repo, e, out var s) && s.KnockedDownUntil > HitModel.Now(repo);
        public static bool IsCowering(EntityRepository repo, Entity e)    => Read(repo, e, out var s) && s.Cowering != 0;
        public static bool IsBurning(EntityRepository repo, Entity e)     => Read(repo, e, out var s) && s.BurningUntil > HitModel.Now(repo);

        /// <summary>⭐⭐ <c>CE-2571</c> (Injury States §10 HS-5) — THE gate for firing and moving: stunned OR knocked down. ⛔ Before, the fire and
        /// move gates read only <see cref="IsStunned"/>, so a man knocked down (a baton, a vehicle, now a round's hit shock) still fired and walked.</summary>
        public static bool IsDown(EntityRepository repo, Entity e)
        {
            if (!Read(repo, e, out var s)) return false;
            double now = HitModel.Now(repo);
            return s.StunnedUntil > now || s.KnockedDownUntil > now;
        }

        /// <summary>⭐ CE-4635 (flame weapons F-4) — THE renderer's question, on any node and any view: is <paramref name="e"/> on fire at
        /// <paramref name="now"/> (sim seconds)? Reads the replicated <see cref="EffectState.BurningUntil"/>; false without the component.</summary>
        public static bool IsBurning(ISimulationView view, Entity e, double now)
            => view.HasComponent<EffectState>(e) && view.GetComponentRO<EffectState>(e).BurningUntil > now;

        /// <summary>⭐ F-3 — the behaviour's writer of <see cref="EffectState.Cowering"/>; call it on the node that owns the person's brain
        /// (and so <c>dtEffectState</c>). Leaves the timed effects as they are. False when the type is not registered or the entity is gone.</summary>
        public static bool SetCowering(EntityRepository repo, Entity e, bool on)
        {
            if (!repo.IsAlive(e) || !repo.IsComponentTypeRegistered<EffectState>()) return false;
            if (!repo.HasComponent<EffectState>(e))
            {
                if (!on) return true;
                // N-11 (CE-4473) — added with its final value: inside the brains' parallel phase an add is deferred
                repo.AddComponent(e, new EffectState { Cowering = 1 });
                return true;
            }
            repo.GetComponentRW<EffectState>(e).Cowering = on ? (byte)1 : (byte)0;
            return true;
        }

        private static bool Read(EntityRepository repo, Entity e, out EffectState state)
        {
            state = default;
            if (!repo.IsAlive(e) || !repo.IsComponentTypeRegistered<EffectState>() || !repo.HasComponent<EffectState>(e)) return false;
            state = repo.GetComponentRO<EffectState>(e);
            return true;
        }
    }
}
