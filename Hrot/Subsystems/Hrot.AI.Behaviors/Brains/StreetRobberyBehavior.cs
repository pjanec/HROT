using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Diagnostics;
using Fdp.Toolkit.Civilians;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.Map.Definitions.Behavior;
using Hrot.MuscleCharacter.Animation.Stance;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-13381</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §12) — <c>StreetRobbery</c>: a man in civilian clothes with a hidden weapon walks up to a passer-by, draws it and holds it on her, takes the
    /// bag once her hands are up, hides the weapon, runs to his hiding place and lies low there.
    /// <para>⭐ He never fires: he holds the weapon on a neutral, which the weapon brain holds its fire at. ⛔ Holding it on her is his hostile act (his side changes), drawing it is not (AW-16). What people do about it
    /// is theirs: she freezes and others keep away by the sight of the weapon (§11), somebody phones.</para>
    /// <para>⭐ He writes only himself; the bag changes hands after the phase (<see cref="Bags"/>).</para>
    /// </summary>
    public static class StreetRobberyBehavior
    {
        /// <summary>He draws this near her (m), stands this near while he threatens her, and gives up when she gets this far away.</summary>
        public const float DrawM = 6f, ThreatenM = 2f, LostHerM = 12f;
        /// <summary>He holds it on her at least this long, waits for her hands this long at most, and needs this long to take the bag (s).</summary>
        public const double TalkSeconds = 4.0, PatienceSeconds = 15.0, TakeSeconds = 1.5;
        /// <summary>His walk up to her, the last step, his run (m/s).</summary>
        public const float WalkSpeed = 1.5f, StepSpeed = 1f, RunSpeed = 5f;
        private const float CooldownSeconds = 2f;

        public enum Phase : byte { Approach = 0, Threaten = 1, Take = 2, Flee = 3, Hide = 4 }

        [StructLayout(LayoutKind.Sequential)]
        public struct StreetRobberyParams
        {
            public Entity Victim;
            public Vector3 Escape;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct StreetRobberyState
        {
            public byte Phase, Drawn, Walking, Asked;
            public SimInstant Since;
            public Vector3 WalkTo;
            /// <summary>⭐ <c>CE-13396</c> — where he started to run, and how many ways were closed to him.</summary>
            public Vector3 RanFrom;
            public byte Tries;
            public EngageState Engage;
            /// <summary>⭐ <c>CE-13478</c> — the cover ask at his escape (hidden from where he ran from): its sensor, its answer tick, since when he asks,
            /// 1 once answered (then <see cref="HideAt"/> is where he goes), and that place.</summary>
            public FDP.Eqs.EqsSensorHandle Cover;
            public uint CoverTick;
            public SimInstant CoverSince;
            public byte Covered;
            public Vector3 HideAt;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct StreetRobberyBlackboard
        {
            public StreetRobberyParams Params;
            public StreetRobberyState State;
        }

        [BehaviorResolver(BehaviorNames.StreetRobbery)]
        public static void Resolve(in StreetRobberyParamsJsonDto authored, ref StreetRobberyBlackboard block, EntityRepository world, Entity self)
        {
            block.Params = new StreetRobberyParams { Victim = authored.Victim.Ref.Resolve(world), Escape = authored.Escape.Local };
            block.State = default;
        }

        [Behavior(BehaviorNames.StreetRobbery, Classes = new[] { "Civilian", "Infantry" } /* CE-6558 */, Params = typeof(StreetRobberyParamsJsonDto),
            Categories = BehaviorCategory.Civilian, Description = "Robs a passer-by of the bag at gunpoint, then runs and hides.")]
        [BTreeDefinition(BehaviorNames.StreetRobbery, Curated = true, Group = "Library/Crowd and surrender", ParamsType = typeof(StreetRobberyBlackboard))]
        public static BTreeBuilder<StreetRobberyBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<StreetRobberyBlackboard, BTreeContext>()
                .StatefulAction(bb => bb.Params, bb => bb.State, Tick);

        /// <summary>One tick. Running until he hides (then he stays there); Failure when there is nobody to rob or nothing to threaten with.</summary>
        public static NodeStatus Tick(ref StreetRobberyParams p, ref StreetRobberyState s, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<SimTransform>(self)) return NodeStatus.Failure;
            double now = world.SimulationTime > 0 ? world.SimulationTime : 1e-6;
            var me = (Vector3)world.GetComponentRO<SimTransform>(self).Position;
            if ((Phase)s.Phase == Phase.Hide) { StanceRequest.Set(world, self, StanceId.Crouched, 0.4f); return NodeStatus.Running; }
            if ((Phase)s.Phase == Phase.Flee)
            {
                // ⭐ CE-13478 — the cover asked: the last run, to it (⛔ not the escape walk again — 📐 the rail: it re-issued the run to the escape point for good)
                if (s.Covered != 0)
                {
                    if (s.Covered == 1 && Vector2.Distance(new Vector2(me.X, me.Y), new Vector2(s.HideAt.X, s.HideAt.Y)) > 1.5f)
                    {
                        if (!Walk(ref s, self, world, s.HideAt, RunSpeed, 1f)) return NodeStatus.Running;
                    }
                    s.Covered = 2;   // there (or as near as the walk got): he hides
                    s.Phase = (byte)Phase.Hide;
                    return NodeStatus.Running;
                }
                var to = EscapeOf(s.RanFrom, p.Escape, s.Tries);
                if (!Walk(ref s, self, world, to, RunSpeed, 1.5f)) return NodeStatus.Running;
                // ⭐ CE-13396 — no way there: another direction, as far. 📐 The place picked for him lay in a block of houses, and he stood beside his victim with her bag
                if (Vector2.Distance(new Vector2(me.X, me.Y), new Vector2(to.X, to.Y)) > NotThereM && s.Tries < 7) { s.Tries++; s.Walking = 0; return NodeStatus.Running; }
                // ⭐⭐ CE-13478 — at his escape he hides where the street he fled CANNOT SEE him: the cover EQS (FindCoverFromTarget — hidden from a point, the
                //   robbery's place) near him, then the last run there. 📐 lc-showcase-street-robbery (the user, live): "stopped in crouched position on the lawn
                //   in between houses — did not pick a good cover". ⭐ No answer (none near, or the ask timed out) ⇒ he hides where he is, as before
                if (s.Covered == 0)
                {
                    if (s.CoverSince == default) s.CoverSince = (SimInstant)now;
                    bool got = SquadManeuverRunner.AskTerrainAll(world, self, ref s.Cover, ref s.CoverTick, Fdp.Toolkit.Spatial.Eqs.FindCoverFromTarget.BlueprintId,
                                                                 CoverSite, HideSearchM, self, s.RanFrom, out var answers);
                    if (!got && now - s.CoverSince < CoverAskSeconds) return NodeStatus.Running;
                    if (!got) SquadManeuverRunner.DropSensor(ref s.Cover, world);   // timed out: the ask goes (an answered one is dropped by the ask itself)
                    s.Covered = 1;
                    var found = answers.GetSpanRO();
                    s.HideAt = got && Math.Clamp(answers.Count, 0, found.Length) > 0 ? new Vector3(found[0].PositionX, found[0].PositionY, found[0].PositionZ) : me;
                    s.Walking = 0;
                    return NodeStatus.Running;
                }
                s.Phase = (byte)Phase.Hide;
                return NodeStatus.Running;
            }

            var her = p.Victim;
            if (her.IsNull || !world.IsAlive(her) || !world.HasComponent<SimTransform>(her) || !CombatLife.IsAlive(world, her))
                return s.Drawn == 0 ? NodeStatus.Failure : Run(ref s, self, world);
            var at = (Vector3)world.GetComponentRO<SimTransform>(her).Position;
            float far = Vector3.Distance(me, at);
            switch ((Phase)s.Phase)
            {
                case Phase.Approach:
                    if (s.Drawn == 0 && far <= DrawM)
                    {
                        if (!Station(world, self, WeaponStation.Hands)) { LocomotionMoveTo.Stop(world, self); return NodeStatus.Failure; }   // nothing to threaten her with
                        s.Drawn = 1;
                    }
                    if (far > ThreatenM) { Walk(ref s, self, world, at, WalkSpeed, ThreatenM * 0.6f); return NodeStatus.Running; }
                    Halt(ref s, self, world);
                    s.Phase = (byte)Phase.Threaten; s.Since = (SimInstant)now;
                    HostileActs.Commit(world, self, HostileActKind.NonLethal);
                    Callouts.Tell(world, self, UtteranceKind.CmdHandsUp, her);
                    return NodeStatus.Running;

                case Phase.Threaten:
                    PostureNodes.Fire(world, self, ref s.Engage, CooldownSeconds, 0, her);   // held on her: the weapon brain fires at no neutral
                    if (far > LostHerM || now - s.Since > PatienceSeconds) return Run(ref s, self, world);
                    if (now - s.Since < TalkSeconds || Gestures.Of(world, her) != GestureKind.HandsUp) return NodeStatus.Running;
                    s.Phase = (byte)Phase.Take; s.Since = default;
                    return NodeStatus.Running;

                default:   // Take
                    PostureNodes.Fire(world, self, ref s.Engage, CooldownSeconds, 0, her);
                    if (far > LostHerM) return Run(ref s, self, world);
                    if (far > Bags.ReachM) { Walk(ref s, self, world, at, StepSpeed, ThreatenM); return NodeStatus.Running; }
                    Halt(ref s, self, world);
                    if (s.Since == default) { s.Since = (SimInstant)now; return NodeStatus.Running; }
                    if (now - s.Since < TakeSeconds) return NodeStatus.Running;
                    if (s.Asked == 0)
                    {
                        s.Asked = 1;
                        Objectives.RuleAfterPhase.Run(world, self, w => Bags.Take(w, self, her));
                        return NodeStatus.Running;
                    }
                    return Run(ref s, self, world);
            }
        }

        /// <summary>⭐ <c>CE-13478</c> — the cover ask's site id, how far round him it looks (m), and how long he waits for its answer (s).</summary>
        public const int CoverSite = 0x13478001;
        public const float HideSearchM = 40f;
        public const double CoverAskSeconds = 3.0;

        /// <summary>He is not where he ran to when he stopped farther from it than this (m).</summary>
        private const float NotThereM = 6f;

        /// <summary>⭐ <c>CE-13396</c> — the <paramref name="tries"/>-th way he tries: the place meant for him, then 45° to one side and the other of it, and so on round.</summary>
        public static Vector3 EscapeOf(Vector3 from, Vector3 escape, int tries)
        {
            if (tries <= 0) return escape;
            float a = (tries + 1) / 2 * (MathF.PI / 4f) * ((tries & 1) != 0 ? 1f : -1f), c = MathF.Cos(a), sn = MathF.Sin(a);
            var d = escape - from;
            return from + new Vector3(d.X * c - d.Y * sn, d.X * sn + d.Y * c, 0f);
        }

        /// <summary>Away: the weapon out of sight and off.</summary>
        private static NodeStatus Run(ref StreetRobberyState s, Entity self, EntityRepository world)
        {
            PostureNodes.StopFiring(world, self, ref s.Engage);
            if (s.Drawn != 0) Station(world, self, WeaponStation.Hidden);
            s.Walking = 0;
            s.Tries = 0;
            s.RanFrom = (Vector3)world.GetComponentRO<SimTransform>(self).Position;
            s.Phase = (byte)Phase.Flee;
            return NodeStatus.Running;
        }

        /// <summary>Asks for the first weapon he carries to be put in that station (it is applied after the phase); true when it is there or on its way.</summary>
        private static bool Station(EntityRepository world, Entity self, WeaponStation station)
        {
            int seat = StationWeaponBehavior.SeatFor(world, self, station);
            if (seat < 0 || !world.HasComponent<PassengerBuffer>(self)) return false;
            if (!StationWeaponBehavior.WeaponIn(world, self, seat).IsNull) return true;
            for (int i = 0; i < PassengerBuffer.Capacity; i++)
            {
                var thing = StationWeaponBehavior.WeaponIn(world, self, i);
                if (!thing.IsNull) return CarryStations.Ask(world, self, thing, seat);
            }
            return false;
        }

        /// <summary>Walks to <paramref name="to"/>; true once there (or when there is no way: he stops where he is).</summary>
        private static bool Walk(ref StreetRobberyState s, Entity self, EntityRepository world, Vector3 to, float speed, float arrive)
        {
            if (s.Walking != 0 && Vector3.Distance(s.WalkTo, to) <= 1f) return LocomotionMoveTo.Status(world, self) != NodeStatus.Running;
            if (!LocomotionMoveTo.Issue(world, self, to, speed, arrive, MoveGait.Upright, onSurface: true, source: MoveSource.Order)) return true;
            s.Walking = 1; s.WalkTo = to;
            return false;
        }

        private static void Halt(ref StreetRobberyState s, Entity self, EntityRepository world)
        {
            if (s.Walking != 0) LocomotionMoveTo.Stop(world, self);
            s.Walking = 0;
        }

        /// <summary>He is stopped (told to surrender, a new order): the weapon comes off her.</summary>
        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.StreetRobberyBehavior.Tick")]
        public static void Deactivate_Tick(ref StreetRobberyParams p, ref StreetRobberyState s, Entity self, EntityRepository world)
        {
            PostureNodes.StopFiring(world, self, ref s.Engage);
            Halt(ref s, self, world);
        }
    }
}
