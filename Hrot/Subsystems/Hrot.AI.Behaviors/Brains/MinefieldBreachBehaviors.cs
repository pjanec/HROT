using System;
using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Core.CommandHierarchy;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Combat;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐ <c>CE-4624</c> MS-B3 (MR-11; R-2126) — the mine clearer's EQUIPMENT SWITCH, the one seam the brain uses: terrain's
    /// <see cref="Fdp.Toolkit.Terrain.MineClearing"/> marker on the clearer ITSELF (component 325, recorded; a per-entity write) — <c>Active</c>, and
    /// on switching on the <c>Tool</c> and the swath's <c>WidthM</c>. The engine's swath clear (the Muscle) reads it and clears the mines under it,
    /// and raises <c>LaneCleared</c>. ⛔ The brain never writes the field. A clearer without the marker (not a TKB 116) answers false and clears nothing.
    /// ⛔ HISTORY: a stand-in that returned false until terrain named the switch (`NOTE_Terrain_To_Behaviors_Minefield_Switch.md`).
    /// </summary>
    public static class ClearerEquipment
    {
        /// <summary>Switch <paramref name="clearer"/>'s tool <paramref name="on"/> / off; true when the clearer carries the marker (after this call).
        /// ⭐ <c>CE-6603</c> — the type carries NO marker at birth (Minefields §3f: "the brain adds it on its first ClearLane order"), so switching ON a clearer
        /// without one ADDS it, with its final value (one structural change — the parallel rule). 📐 ui's T12 tutorial: a clearer placed from the picker drove its whole
        /// lane with the flail OFF (the marker never added, this returned false unread), struck the field's mines and backed out — the lane was never cut.</summary>
        public static bool SetActive(EntityRepository world, Entity clearer, bool on,
                                     Fdp.Toolkit.Terrain.MineClearingTool tool = Fdp.Toolkit.Terrain.MineClearingTool.Flail, float widthM = ClearLaneBehavior.DefaultWidth)
        {
            if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.MineClearing>()) return false;
            if (!world.HasComponent<Fdp.Toolkit.Terrain.MineClearing>(clearer))
            {
                if (!on) return false;   // nothing to switch off
                world.AddComponent(clearer, new Fdp.Toolkit.Terrain.MineClearing { Active = 1, Tool = tool, WidthM = widthM });
                return true;
            }
            ref var m = ref world.GetComponentRW<Fdp.Toolkit.Terrain.MineClearing>(clearer);
            m.Active = on ? (byte)1 : (byte)0;
            if (on) { m.Tool = tool; m.WidthM = widthM; }
            return true;
        }
    }

    /// <summary>
    /// ⭐⭐ <c>CE-4624</c> MS-B3 (Minefields MF-9, MR-11, MR-15; 📄 docs/designs/minefields/DESIGN_Minefields.md §11) — <c>ClearLane</c>, run by the mine
    /// clearer: drive to the lane's start (its own move channel), switch the tool ON (<see cref="ClearerEquipment"/>), drive the lane to its end at the
    /// TOOL's pace (a flail ~0.5 m/s), switch it OFF, Success. ⛔ It never writes the field: the swath's mines are cleared by the engine.
    /// </summary>
    public static class ClearLaneBehavior
    {
        public const float DefaultWidth = 4.5f, DefaultPace = 0.5f, DefaultSpeed = 5f, StartRadius = 3f, EndRadius = 2f;
        /// <summary>⭐ <c>CE-5040</c> (terrain) — how far behind the lane's start, on its axis, the clearer lines up before driving in. 📌 mf-clear-lane-and-cross:
        /// straight to a start 1 m off the field's edge, the clearer cut the field's corner and struck three mines (1500 → 337) before the lane began.</summary>
        public const float ApproachMetres = 15f;
        /// <summary>⭐ <c>CE-6603</c> — on the lane's axis the clearer drives in LEGS this long (m), the next given when the one in hand is <see cref="LegNextMetres"/>
        /// from its end: a leg this short cannot be routed round the field. 📐 <c>mf-clear-lane-and-cross</c>: the field KNOWN and priced very high (MS-T3), the
        /// 15 m planned move from the lining-up point to the mouth swung south round the field and into it at its edge (a mine, 1500 → 337).</summary>
        public const float LegMetres = 3f, LegNextMetres = 1.5f;
        /// <summary>⭐ <c>CE-6603</c> — off the axis by more than this (m) before the mouth ⇒ it lines up again from the approach point. 📐 T12: rammed off the axis it came
        /// back heading south and a 3 m leg east lay inside its turning circle — it arced into the field. ⭐ `2026-12-24` (user: "roll the clearer back to the working
        /// build, keep the measured fixes"): the 12-23 way in is kept as built; a clearer that cannot line up is stopped by <see cref="StuckSeconds"/>.</summary>
        public const float ReLineMetres = 2.5f;
        /// <summary>⭐ <c>CE-6603</c> — the lane runs on this far (m) past the field's KNOWN far edge on the axis (<c>MinefieldKnowledgeOps.TryOutline</c>): the swath
        /// leaves the field, and the turn for the proofing pass is made outside it. With no known outline: <see cref="ExitMetres"/> past the lane's end.
        /// 📐 editor probe of <c>mf-clear-lane-and-cross</c>: the lane's end lay inside Field D; turned 20 m past it, still inside, the clearer left its swath.</summary>
        public const float ClearOfFieldMetres = 10f, ExitMetres = 20f, MouthMarginMetres = 3f;
        /// <summary>⭐ <c>CE-6603</c> ② — back on the near side after its proofing pass it parks this far (m) off the lane's axis, so the lane is free.</summary>
        public const float AsideMetres = 15f;
        /// <summary>⭐ <c>CE-6603</c> — no 0.5 m of progress for this long (s) ⇒ Failure: a clearer never stands for ever. 📐 the editor probe: 700 s 15 m off the lane.</summary>
        public const float StuckSeconds = 20f;
        /// <summary>⭐ <c>CE-6603</c> (`2026-12-24`, measured) — a vehicle cannot reach a point inside its turning circle: it ORBITS it. 📐 verify A/B of
        /// <c>mf-clear-lane-and-cross</c> (the 12-23 tree and today's, position for position the same): the clearer (9 m long ⇒ wheelbase 5.4 m, lock 0.8 rad ⇒
        /// ~7.5 m turning radius) circled its lining-up point 340 s — asked to arrive within 1.5 m of it, then 3 m legs, and <see cref="ReLineMetres"/> sent it back
        /// round. ⇒ the lining-up point lies <see cref="ApproachTurns"/> turning radii back, counts as reached within one; on the axis it steers at a point
        /// <see cref="LookaheadTurns"/> turning radii ahead (pure pursuit: converges where a shorter look-ahead orbits); off the axis is judged once, AT the mouth,
        /// and it lines up again at most <see cref="MaxReLines"/> times.</summary>
        public const float ApproachTurns = 4f, LookaheadTurns = 1.5f;
        public const byte MaxReLines = 2;
        public const byte ToStart = 0, Clearing = 1, Proofing = 2, Aside = 3;

        /// <summary>The lane's direction (Start → End), flat; +X when they coincide.</summary>
        public static Vector3 Axis(in ClearLaneParams p)
        {
            var d = new Vector3(p.End.X - p.Start.X, p.End.Y - p.Start.Y, 0f);
            return d.LengthSquared() < 1e-6f ? Vector3.UnitX : Vector3.Normalize(d);
        }

        /// <summary>The lining-up point: <see cref="ApproachMetres"/> back from <c>Start</c> along the lane's axis (Start → End).</summary>
        public static Vector3 Approach(in ClearLaneParams p) => p.Start - Axis(in p) * ApproachMetres;

        /// <summary>The parking point: <see cref="AsideMetres"/> square to the axis from the lining-up point (left of the way in).</summary>
        public static Vector3 AsidePoint(in ClearLaneParams p)
        {
            var u = Axis(in p);
            return Approach(in p) + new Vector3(-u.Y, u.X, 0f) * AsideMetres;
        }

        [ThreadStatic] private static System.Collections.Generic.List<Vector2>? _outline;

        /// <summary>⭐ CE-6603 — how far along the axis from <c>Start</c> the lane runs: <see cref="ClearOfFieldMetres"/> past where the axis leaves the side's KNOWN
        /// outline of the field (never short of the lane's own end); <see cref="ExitMetres"/> past the end when the outline is not known. The brain reads the field's
        /// outline as recon and the strike drill do (knowledge, R-2037), never the terrain.</summary>
        public static float FarAlong(EntityRepository world, in ClearLaneParams p) { Along(world, in p, out _, out float far, out _); return far; }

        /// <summary>⭐ CE-6603 (`2026-12-24`) — where on the axis (m from <c>Start</c>, ≤ 0) the clearer's MOUTH is: <see cref="MouthMarginMetres"/> before the axis ENTERS
        /// the side's known outline of the field — the tool goes on there, not at the order's start. 📐 <c>mf-clear-lane-and-cross</c>: the breach's start is where the
        /// patrol struck its mine, INSIDE Field D, so the clearer drove into the field with its flail OFF and struck a mine at the edge (1500 → 337). 0 with no known outline.</summary>
        public static float NearAlong(EntityRepository world, in ClearLaneParams p) { Along(world, in p, out float near, out _, out _); return near; }

        /// <summary>⭐ CE-6603 — the mouth (<see cref="NearAlong"/>) and the far end (<see cref="FarAlong"/>) in one pass over the outline.</summary>
        public static void Along(EntityRepository world, in ClearLaneParams p, out float nearAlong, out float farAlong, out bool known)
        {
            known = false;
            var u = Axis(in p);
            float len = Vector2.Distance(new Vector2(p.Start.X, p.Start.Y), new Vector2(p.End.X, p.End.Y));
            var field = p.FieldNetId != 0 ? new Fdp.Toolkit.Replication.EntityRef(p.FieldNetId).Resolve(world) : Entity.Null;
            var outline = _outline ??= new System.Collections.Generic.List<Vector2>(16);
            nearAlong = 0f; farAlong = len + ExitMetres;
            if (field.IsNull || !Fdp.Toolkit.Terrain.MinefieldKnowledgeOps.TryOutline(world, field, outline, out _) || outline.Count < 3) return;
            var s = new Vector2(p.Start.X, p.Start.Y); var d = new Vector2(u.X, u.Y);
            float far = float.NegativeInfinity, near = float.PositiveInfinity;
            for (int i = 0; i < outline.Count; i++)
            {
                var a = outline[i]; var b = outline[(i + 1) % outline.Count]; var e = b - a;
                float den = d.X * e.Y - d.Y * e.X;
                if (MathF.Abs(den) < 1e-6f) continue;
                var w = a - s;
                float t = (w.X * e.Y - w.Y * e.X) / den, k = (w.X * d.Y - w.Y * d.X) / den;
                if (k < 0f || k > 1f) continue;
                if (t > far) far = t;
                if (t < near) near = t;
            }
            if (float.IsNegativeInfinity(far)) return;
            known = true;
            farAlong = MathF.Max(len, far) + ClearOfFieldMetres;
            nearAlong = MathF.Min(0f, near - MouthMarginMetres);
        }

        /// <summary>⭐ <c>CE-6603</c> — how far (m) <paramref name="here"/> lies off the line through <paramref name="from"/> and <paramref name="to"/>.</summary>
        public static float OffAxis(Vector3 from, Vector3 to, Vector3 here)
        {
            var d = new Vector2(to.X - from.X, to.Y - from.Y);
            float len = d.Length();
            if (len < 1e-3f) return Flat(here, to);
            var u = d / len;
            var r = new Vector2(here.X - from.X, here.Y - from.Y);
            return MathF.Abs(r.X * u.Y - r.Y * u.X);
        }

        /// <summary>⭐ <c>CE-6603</c> — the next leg's end: the point on <paramref name="from"/> → <paramref name="to"/> <see cref="LegMetres"/> past
        /// <paramref name="here"/>'s projection on it, never past <paramref name="to"/>.</summary>
        public static Vector3 LegToward(Vector3 from, Vector3 to, Vector3 here) => LegToward(from, to, here, LegMetres);

        /// <summary>⭐ <c>CE-6603</c> — the leg's end <paramref name="ahead"/> m past <paramref name="here"/>'s projection (the look-ahead), never past <paramref name="to"/>.</summary>
        public static Vector3 LegToward(Vector3 from, Vector3 to, Vector3 here, float ahead)
        {
            var d = new Vector2(to.X - from.X, to.Y - from.Y);
            float len = d.Length();
            if (len < 1e-3f) return to;
            var u = d / len;
            float along = Math.Clamp(Vector2.Dot(new Vector2(here.X - from.X, here.Y - from.Y), u), 0f, len);
            float t = MathF.Min(len, along + ahead);
            return t >= len ? to : new Vector3(from.X + u.X * t, from.Y + u.Y * t, to.Z);
        }

        /// <summary>⭐ <c>CE-6603</c> — keeps the clearer on the axis <paramref name="from"/> → <paramref name="to"/> by legs: a new leg when none is in hand, or the
        /// one in hand is nearly done or has ended. False when the move cannot be issued.</summary>
        private static bool Legs(ref ClearLaneState s, EntityRepository world, Entity self, Vector3 from, Vector3 to, Vector3 here, float speed, float arrive, Fdp.Toolkit.Behavior.Diagnostics.MoveSource source)
        {
            float ahead = Lookahead(s.Turn);
            var leg = LegToward(from, to, here, ahead);
            // the leg in hand is kept while it runs, is not nearly done, and still lies near where the look-ahead now points (knocked off the axis ⇒ a new one)
            if (s.Issued != 0 && Flat(here, s.LegEnd) > LegNextMetres && Flat(leg, s.LegEnd) <= MathF.Max(LegNextMetres, ahead * 0.5f)
                && LocomotionMoveTo.Status(world, self) == NodeStatus.Running) return true;
            if (!LocomotionMoveTo.Issue(world, self, leg, speed, leg == to ? arrive : LegNextMetres * 0.5f, MoveGait.Keep, source: source)) return false;
            s.LegEnd = leg;
            s.Issued = 1;
            return true;
        }

        /// <summary>⭐ CE-6603 — one planned move to <paramref name="at"/> (re-issued when the one in hand has ended short of it); true once within <paramref name="radius"/>.</summary>
        private static bool MoveThere(ref ClearLaneState s, EntityRepository world, Entity self, Vector3 at, Vector3 here, float speed, float radius, Fdp.Toolkit.Behavior.Diagnostics.MoveSource source, out bool failed)
        {
            failed = false;
            if (Flat(here, at) <= radius) { s.Issued = 0; return true; }
            if (s.Issued != 0 && (Flat(s.LegEnd, at) > 0.1f || LocomotionMoveTo.Status(world, self) != NodeStatus.Running)) s.Issued = 0;
            if (s.Issued == 0)
            {
                if (!LocomotionMoveTo.Issue(world, self, at, speed, radius * 0.5f, MoveGait.Keep, source: source)) { failed = true; return false; }
                s.LegEnd = at;
                s.Issued = 1;
            }
            return false;
        }

        /// <summary>⭐ CE-6603 — one pass's way in to <paramref name="mouth"/> heading <paramref name="dir"/>: one planned move to the lining-up point
        /// (<see cref="ApproachBack"/> behind the mouth, reached within <see cref="Reach"/>), then legs on the axis with the look-ahead (<see cref="Lookahead"/>); AT the
        /// mouth, more than <see cref="ReLineMetres"/> off the axis ⇒ line up again, at most <see cref="MaxReLines"/> times. <paramref name="acceptMouth"/> false ⇒
        /// only the lining-up point counts (the proofing pass starts AT the far mouth facing away: it must turn first). Success at the mouth.
        /// ⛔ SUPERSEDED (`2026-12-24`): re-lined whenever 2.5 m off the axis before the mouth, approach reached within 1.5 m, 3 m legs — inside the turning circle, a loop.</summary>
        private static NodeStatus WayIn(ref ClearLaneState s, EntityRepository world, Entity self, Vector3 mouth, Vector3 dir, Vector3 here, float speed, bool acceptMouth, Fdp.Toolkit.Behavior.Diagnostics.MoveSource source)
        {
            var approach = mouth - dir * ApproachBack(s.Turn);
            float reach = Reach(s.Turn);
            if (s.Lined == 0)
            {
                if (Flat(here, approach) <= reach || (acceptMouth && Flat(here, mouth) <= StartRadius)) { s.Lined = 1; s.Issued = 0; }
                else
                {
                    if (s.Issued != 0 && LocomotionMoveTo.Status(world, self) != NodeStatus.Running) s.Issued = 0;
                    if (s.Issued == 0)
                    {
                        if (!LocomotionMoveTo.Issue(world, self, approach, speed, reach * 0.5f, MoveGait.Keep, source: source)) return NodeStatus.Failure;
                        s.Issued = 1;
                    }
                    return NodeStatus.Running;
                }
            }
            // ⭐ CE-6603 — judged once, AT the mouth: on the axis ⇒ in; off it ⇒ line up again (at most MaxReLines times, then Failure — never a loop)
            float along = Vector2.Dot(new Vector2(here.X - mouth.X, here.Y - mouth.Y), new Vector2(dir.X, dir.Y));
            if (along >= -StartRadius)
            {
                s.Issued = 0;
                if (OffAxis(approach, mouth, here) <= ReLineMetres) return NodeStatus.Success;
                if (s.ReLines >= MaxReLines) { LocomotionMoveTo.Stop(world, self); return NodeStatus.Failure; }
                s.ReLines++; s.Lined = 0;
                return NodeStatus.Running;
            }
            // legs on the axis, the look-ahead carried on past the mouth so the last one never lies inside the turning circle
            return Legs(ref s, world, self, approach, mouth + dir * Lookahead(s.Turn), here, speed, StartRadius * 0.5f, source) ? NodeStatus.Running : NodeStatus.Failure;
        }

        /// <summary>⭐ CE-6603 — the clearer's own turning radius (m, at full lock; wider when the speed's lateral acceleration needs it); 0 with no vehicle params.</summary>
        public static float TurnRadiusOf(EntityRepository world, Entity self, float speed)
        {
            if (!world.IsComponentTypeRegistered<global::CarKinem.Core.VehicleParams>() || !world.HasComponent<global::CarKinem.Core.VehicleParams>(self)) return 0f;
            var vp = world.GetComponentRO<global::CarKinem.Core.VehicleParams>(self);
            float r = global::CarKinem.Controllers.HullClearance.TurnRadius(in vp);
            return vp.MaxLatAccel > 0f ? MathF.Max(r, speed * speed / vp.MaxLatAccel) : r;
        }
        /// <summary>How far back the lining-up point lies (m).</summary>
        public static float ApproachBack(float turn) => MathF.Max(ApproachMetres, ApproachTurns * turn);
        /// <summary>The look-ahead on the axis (m).</summary>
        public static float Lookahead(float turn) => MathF.Max(LegMetres, LookaheadTurns * turn);
        /// <summary>Within this (m) a point counts as reached.</summary>
        public static float Reach(float turn) => MathF.Max(StartRadius, turn);

        [StructLayout(LayoutKind.Sequential)]
        public struct ClearLaneParams
        {
            public int FieldNetId;
            public Vector3 Start, End;
            public float Width, Pace, Speed;
            /// <summary>Terrain's <c>MineClearingTool</c>: 1 plough, 2 flail.</summary>
            public byte Tool;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct ClearLaneState
        {
            public byte Phase, Issued;
            /// <summary>1 while the brain has asked the tool ON.</summary>
            public byte ToolOn;
            /// <summary>⭐ CE-5040 — 1 once lined up behind the start on the lane's axis (<see cref="Approach"/>).</summary>
            public byte Lined;
            /// <summary>⭐ CE-6603 — the end of the leg in hand (on the axis, <see cref="LegMetres"/> at most).</summary>
            public Vector3 LegEnd;
            /// <summary>⭐ CE-6603 — 1 when the side knows the field's outline: only then is the far end clear of it, and only then the proofing pass runs.</summary>
            public byte Known;
            /// <summary>⭐ CE-6603 — the lane's far end along the axis from <c>Start</c> (m): past the field's known far edge; 0 = not worked out yet.</summary>
            public float FarAlong;
            /// <summary>⭐ CE-6603 — the mouth along the axis from <c>Start</c> (m, ≤ 0): before the field's known near edge.</summary>
            public float NearAlong;
            /// <summary>⭐ CE-6603 — where it last made progress, and when: no 0.5 m in <see cref="StuckSeconds"/> ⇒ Failure.</summary>
            public Vector3 ProgressAt;
            public SimInstant ProgressSince;
            /// <summary>⭐ CE-6603 — its turning radius (m, <see cref="TurnRadiusOf"/>) and how many times it has lined up again this pass.</summary>
            public float Turn;
            public byte ReLines;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct ClearLaneBlackboard
        {
            public ClearLaneParams Params;
            public ClearLaneState State;
        }

        [BehaviorResolver(BehaviorNames.ClearLane)]
        public static void Resolve(in ClearLaneParamsJsonDto a, ref ClearLaneBlackboard block, EntityRepository world, Entity self)
        {
            block.Params = new ClearLaneParams
            {
                FieldNetId = a.Field.Ref.NetworkId, Start = a.Start.Local, End = a.End.Local,
                Width = a.Width > 0f ? a.Width : DefaultWidth, Pace = a.Pace > 0f ? a.Pace : DefaultPace, Speed = a.Speed > 0f ? a.Speed : DefaultSpeed,
                Tool = a.Tool == (byte)Fdp.Toolkit.Terrain.MineClearingTool.Plough ? a.Tool : (byte)Fdp.Toolkit.Terrain.MineClearingTool.Flail,
            };
            block.State = default;
        }

        [Behavior(BehaviorNames.ClearLane, Classes = new[] { "MineClearer" } /* CE-6558 */, Params = typeof(ClearLaneParamsJsonDto), Categories = BehaviorCategory.MilitaryApc,
            Description = "The mine clearer drives a lane through a minefield with its plough / flail on.")]
        [BTreeDefinition(BehaviorNames.ClearLane, Curated = true, Group = "Library/Casualties and engineering", ParamsType = typeof(ClearLaneBlackboard))]
        public static BTreeBuilder<ClearLaneBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<ClearLaneBlackboard, BTreeContext>()
                .StatefulAction(bb => bb.Params, bb => bb.State, Tick);

        public static NodeStatus Tick(ref ClearLaneParams p, ref ClearLaneState s, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<SimTransform>(self)) return NodeStatus.Failure;
            var here = world.GetComponentRO<SimTransform>(self).Position;
            var source = LocomotionMoveTo.OrderSource(world, self);
            double now = world.HasSingleton<GlobalTime>() ? world.GetSingleton<GlobalTime>().TotalTime : world.SimulationTime;
            // ⭐ CE-6603 — never for ever: no 0.5 m of progress in StuckSeconds ⇒ the tool off and Failure (the order ends, the breach reports it)
            if ((double)s.ProgressSince <= 0d || Flat(here, s.ProgressAt) > 0.5f) { s.ProgressAt = here; s.ProgressSince = (SimInstant)Math.Max(now, 1e-3); }
            else if (now - (double)s.ProgressSince >= StuckSeconds && s.Phase != Aside)
            {
                LocomotionMoveTo.Stop(world, self);
                if (s.ToolOn != 0) { ClearerEquipment.SetActive(world, self, false); s.ToolOn = 0; }
                return NodeStatus.Failure;
            }
            var u = Axis(in p);
            if (s.FarAlong <= 0f) { Along(world, in p, out float nearA, out float farA, out bool known); s.NearAlong = nearA; s.FarAlong = farA; s.Known = known ? (byte)1 : (byte)0; s.Turn = TurnRadiusOf(world, self, p.Speed); }
            var farEnd = p.Start + u * s.FarAlong;
            var mouth = p.Start + u * s.NearAlong;   // ⭐ CE-6603 — before the field's known near edge (the order's start may lie inside it)
            if (s.Phase == ToStart)
            {
                var st = WayIn(ref s, world, self, mouth, u, here, p.Speed, acceptMouth: true, source);
                if (st != NodeStatus.Success) return st;
                ClearerEquipment.SetActive(world, self, true, (Fdp.Toolkit.Terrain.MineClearingTool)p.Tool, p.Width);   // the tool on at the lane's mouth
                s.ToolOn = 1;
                s.Phase = Clearing; s.Issued = 0;
            }
            if (s.Phase == Clearing)
            {
                // ⭐ CE-6603 — the lane at the tool's pace, by legs on its axis, on OUT past the field's known far edge (a known field would route a planned move round it)
                if (Flat(here, farEnd) > EndRadius)
                    return Legs(ref s, world, self, mouth, farEnd, here, p.Pace, EndRadius * 0.5f, source) ? NodeStatus.Running : NodeStatus.Failure;
                if (s.Known != 0) { s.Phase = Proofing; s.Lined = 0; s.Issued = 0; s.ReLines = 0; }
                else { ClearerEquipment.SetActive(world, self, false); s.ToolOn = 0; s.Phase = Aside; s.Issued = 0; }
            }
            if (s.Phase == Proofing)
            {
                // ⭐⭐ CE-6603 ② — the PROOFING pass, only past a KNOWN field's far edge (the turn is then outside it): the same way in, mirrored, then back down the
                //   lane in its own track to the near mouth at the tool's pace (MR-15: a second pass takes most of the flail's seeded ~2 %)
                if (s.Lined < 3)
                {
                    var st = WayIn(ref s, world, self, farEnd, -u, here, p.Speed, acceptMouth: false, source);
                    if (st != NodeStatus.Success) return st;
                    s.Lined = 3; s.Issued = 0;
                }
                if (Flat(here, mouth) > EndRadius)
                    return Legs(ref s, world, self, farEnd, mouth, here, p.Pace, EndRadius * 0.5f, source) ? NodeStatus.Running : NodeStatus.Failure;
                ClearerEquipment.SetActive(world, self, false);
                s.ToolOn = 0;
                s.Phase = Aside; s.Issued = 0;
            }
            // ③ off the axis where it ended (the near side after a proofing pass, else the far side), tool off; Success there
            var side = new Vector3(-u.Y, u.X, 0f) * AsideMetres;
            var aside = s.Known != 0 ? mouth - u * ApproachBack(s.Turn) + side : farEnd + side;
            if (MoveThere(ref s, world, self, aside, here, p.Speed, Reach(s.Turn), source, out bool failed)) { LocomotionMoveTo.Stop(world, self); return NodeStatus.Success; }
            return failed ? NodeStatus.Failure : NodeStatus.Running;
        }

        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.ClearLaneBehavior.Tick")]
        public static void Deactivate(ref ClearLaneParams p, ref ClearLaneState s, Entity self, EntityRepository world)
        {
            if (s.ToolOn != 0) ClearerEquipment.SetActive(world, self, false);   // a cut-off clearing never leaves the tool on
            s.ToolOn = 0;
        }

        internal static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.X, a.Y), new Vector2(b.X, b.Y));
    }

    /// <summary>
    /// ⭐⭐ <c>CE-4624</c> MS-B3 (MF-11) — <c>CrossLane</c>, a squad's crossing of a cleared lane in SINGLE FILE: every live man to the ASSEMBLY point on
    /// the lane's axis <see cref="AssemblyMetres"/> short of its start (the side he came from); then man i goes once man i − 1 has gone
    /// <c>Spacing</c> on, STRAIGHT down the axis to <see cref="ExitMetres"/> past its end — so no man ever leaves the lane. Orders through
    /// <see cref="CommandOrders.Assign"/>. Success once every live man is out.
    /// </summary>
    public static class CrossLaneBehavior
    {
        public const float DefaultSpacing = 5f, DefaultSpeed = 1.5f, AssemblyMetres = 10f, ExitMetres = 10f, ThereMetres = 4f, LimitSeconds = 600f;

        [StructLayout(LayoutKind.Sequential)]
        public struct CrossLaneParams
        {
            public Vector3 Start, End;
            public float Spacing, Speed;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct CrossLaneState
        {
            public byte Assembled, Ordered, Released;
            public SimInstant Since;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct CrossLaneBlackboard
        {
            public CrossLaneParams Params;
            public CrossLaneState State;
        }

        [BehaviorResolver(BehaviorNames.CrossLane)]
        public static void Resolve(in CrossLaneParamsJsonDto a, ref CrossLaneBlackboard block, EntityRepository world, Entity self)
        {
            block.Params = new CrossLaneParams
            {
                Start = a.Start.Local, End = a.End.Local, Spacing = a.Spacing > 0f ? a.Spacing : DefaultSpacing, Speed = a.Speed > 0f ? a.Speed : DefaultSpeed,
            };
            block.State = default;
        }

        [Behavior(BehaviorNames.CrossLane, Classes = new[] { "InfantrySquad" } /* CE-6558 */, Params = typeof(CrossLaneParamsJsonDto), Categories = BehaviorCategory.Commander,
            Description = "A squad crosses a cleared minefield lane in single file along its axis.")]
        [BTreeDefinition(BehaviorNames.CrossLane, Curated = true, Group = "Library/Casualties and engineering", ParamsType = typeof(CrossLaneBlackboard))]
        public static BTreeBuilder<CrossLaneBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<CrossLaneBlackboard, BTreeContext>()
                .StatefulAction(bb => bb.Params, bb => bb.State, Tick);

        /// <summary>The lane's axis (unit, flat), start → end.</summary>
        public static Vector3 Axis(in CrossLaneParams p)
        {
            var d = new Vector2(p.End.X - p.Start.X, p.End.Y - p.Start.Y);
            d = d.LengthSquared() > 1e-4f ? Vector2.Normalize(d) : Vector2.UnitX;
            return new Vector3(d, 0f);
        }

        public static Vector3 Assembly(in CrossLaneParams p) => p.Start - Axis(in p) * AssemblyMetres;
        public static Vector3 Exit(in CrossLaneParams p) => p.End + Axis(in p) * ExitMetres;

        public static NodeStatus Tick(ref CrossLaneParams p, ref CrossLaneState s, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<UnitRoster>(self)) return NodeStatus.Failure;
            var roster = world.GetComponentRO<UnitRoster>(self);
            int n = roster.Count;
            if (n == 0) return NodeStatus.Failure;
            double now = world.HasSingleton<GlobalTime>() ? world.GetSingleton<GlobalTime>().TotalTime : world.SimulationTime;
            if (s.Ordered == 0) { s.Since = (SimInstant)now; s.Ordered = 1; Order(world, self, in roster, Assembly(in p), p.Speed, 0, n); return NodeStatus.Running; }
            if (now - (double)s.Since >= LimitSeconds) return NodeStatus.Failure;
            var assembly = Assembly(in p);
            if (s.Assembled == 0)
            {
                for (int i = 0; i < n; i++)
                {
                    var m = roster.SubordinateEntities[i];
                    if (!Live(world, m)) continue;
                    if (ClearLaneBehavior.Flat(world.GetComponentRO<SimTransform>(m).Position, assembly) > ThereMetres) return NodeStatus.Running;
                }
                s.Assembled = 1;
            }
            // ⭐ single file: man i goes once man i − 1 is Spacing down the lane from the assembly point
            while (s.Released < n)
            {
                int i = s.Released;
                if (i > 0)
                {
                    var ahead = roster.SubordinateEntities[i - 1];
                    if (Live(world, ahead) && ClearLaneBehavior.Flat(world.GetComponentRO<SimTransform>(ahead).Position, assembly) < p.Spacing) break;
                }
                if (Live(world, roster.SubordinateEntities[i])) Order(world, self, in roster, Exit(in p), p.Speed, i, i + 1);
                s.Released++;
            }
            if (s.Released < n) return NodeStatus.Running;
            var exit = Exit(in p);
            for (int i = 0; i < n; i++)
            {
                var m = roster.SubordinateEntities[i];
                if (Live(world, m) && ClearLaneBehavior.Flat(world.GetComponentRO<SimTransform>(m).Position, exit) > ThereMetres) return NodeStatus.Running;
            }
            return NodeStatus.Success;
        }

        private static bool Live(EntityRepository world, Entity m)
            => !m.IsNull && world.IsAlive(m) && world.HasComponent<SimTransform>(m) && Injury.IsInTheFight(world, m);

        private static void Order(EntityRepository world, Entity self, in UnitRoster roster, Vector3 to, float speed, int from, int until)
        {
            for (int i = from; i < until; i++)
            {
                var m = roster.SubordinateEntities[i];
                if (Live(world, m)) CommandOrders.Assign(world, self, m, BehaviorNames.MoveToLocation, MoveJson(to, speed), newOrder: true);
            }
        }

        internal static string MoveJson(Vector3 to, float speed)
            => string.Create(CultureInfo.InvariantCulture, $"{{\"target\":[{to.X:0.##},{to.Y:0.##},{to.Z:0.##}],\"speed\":{speed:0.##},\"arrivalRadius\":2}}");
    }

    /// <summary>
    /// ⭐⭐ <c>CE-4624</c> MS-B3 (Minefields MF-11; the assault's breach, applied) — <c>Breach</c>, a commander's play over its roster: the VEHICLE is the
    /// clearer, the LAST foot unit the assault, every other foot unit the support. ① Suppress: each support unit <c>SupportByFire</c> on the FAR side
    /// (<see cref="FarMetres"/> past the lane's end) and SMOKE is asked there (the company's fire request); ② the clearer <c>ClearLane</c>; ③ once its
    /// order has ended, the assault <c>CrossLane</c>; Success when it has crossed (its order ended). Orders through <see cref="CommandOrders.Assign"/>.
    /// </summary>
    public static class BreachBehavior
    {
        public const float FarMetres = 60f, LimitSeconds = 1800f, SupportBackMetres = 40f;
        public const byte Suppress = 0, Clear = 1, Cross = 2;

        [StructLayout(LayoutKind.Sequential)]
        public struct BreachParams
        {
            public int FieldNetId;
            public Vector3 Start, End;
            public float Width;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct BreachState
        {
            public byte Phase, Ordered;
            public SimInstant Since, PhaseSince;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct BreachBlackboard
        {
            public BreachParams Params;
            public BreachState State;
        }

        [BehaviorResolver(BehaviorNames.Breach)]
        public static void Resolve(in BreachParamsJsonDto a, ref BreachBlackboard block, EntityRepository world, Entity self)
        {
            block.Params = new BreachParams { FieldNetId = a.Field.Ref.NetworkId, Start = a.Start.Local, End = a.End.Local, Width = a.Width > 0f ? a.Width : ClearLaneBehavior.DefaultWidth };
            block.State = default;
        }

        [Behavior(BehaviorNames.Breach, Classes = new[] { "InfantrySquad", "InfantryPlatoon" } /* CE-6558 */, Params = typeof(BreachParamsJsonDto), Categories = BehaviorCategory.Commander,
            Description = "Breaches a minefield: fire and smoke on the far side, the clearer cuts a lane, the assault crosses in single file.")]
        [BTreeDefinition(BehaviorNames.Breach, Curated = true, Group = "Library/Casualties and engineering", ParamsType = typeof(BreachBlackboard))]
        public static BTreeBuilder<BreachBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<BreachBlackboard, BTreeContext>()
                .StatefulAction(bb => bb.Params, bb => bb.State, Tick);

        /// <summary>The far side's aim point.</summary>
        public static Vector3 Far(in BreachParams p)
        {
            var d = new Vector2(p.End.X - p.Start.X, p.End.Y - p.Start.Y);
            d = d.LengthSquared() > 1e-4f ? Vector2.Normalize(d) : Vector2.UnitX;
            return p.End + new Vector3(d * FarMetres, 0f);
        }

        public static NodeStatus Tick(ref BreachParams p, ref BreachState s, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<UnitRoster>(self)) return NodeStatus.Failure;
            var roster = world.GetComponentRO<UnitRoster>(self);
            int clearer = -1, assault = -1;
            for (int i = 0; i < roster.Count; i++)
            {
                var m = roster.SubordinateEntities[i];
                if (m.IsNull || !world.IsAlive(m)) continue;
                if (clearer < 0 && Fdp.Toolkit.Motion.Locomotions.IsVehicle(world, m)) clearer = i;
                else if (!Fdp.Toolkit.Motion.Locomotions.IsVehicle(world, m)) assault = i;
            }
            if (clearer < 0 || assault < 0) return NodeStatus.Failure;   // a breach needs a clearer and someone to cross
            double now = world.HasSingleton<GlobalTime>() ? world.GetSingleton<GlobalTime>().TotalTime : world.SimulationTime;
            if (s.Since <= 0d) s.Since = (SimInstant)now;
            if (now - (double)s.Since >= LimitSeconds) return NodeStatus.Failure;
            var json = Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed;
            if (s.Ordered == 0)
            {
                s.Ordered = 1;
                s.PhaseSince = (SimInstant)now;
                if (s.Phase == Suppress)
                {
                    var far = Far(in p);
                    var back = p.Start - Vector3.Normalize(new Vector3(p.End.X - p.Start.X, p.End.Y - p.Start.Y, 0f) + new Vector3(1e-4f, 0f, 0f)) * SupportBackMetres;
                    for (int i = 0; i < roster.Count; i++)
                    {
                        var m = roster.SubordinateEntities[i];
                        if (i == clearer || i == assault || m.IsNull || !world.IsAlive(m)) continue;
                        CommandOrders.Assign(world, self, m, BehaviorNames.SupportByFire,
                            System.Text.Json.JsonSerializer.Serialize(new SupportByFireParamsJsonDto { Position = back, Post1 = far }, json), newOrder: true);
                    }
                    CompanyAttackBehavior.AskFires(world, self, far, Fdp.Toolkit.Squad.Command.FireSupportRound.Smoke);
                    s.Phase = Clear;
                    s.Ordered = 0;
                    return NodeStatus.Running;
                }
                if (s.Phase == Clear)
                {
                    CommandOrders.Assign(world, self, roster.SubordinateEntities[clearer], BehaviorNames.ClearLane,
                        System.Text.Json.JsonSerializer.Serialize(new ClearLaneParamsJsonDto { Field = new Fdp.Toolkit.Replication.EntityLink(new Fdp.Toolkit.Replication.EntityRef(p.FieldNetId)), Start = new Fdp.Toolkit.Replication.PointLink(p.Start), End = new Fdp.Toolkit.Replication.PointLink(p.End), Width = p.Width }, json), newOrder: true);
                    return NodeStatus.Running;
                }
                CommandOrders.Assign(world, self, roster.SubordinateEntities[assault], BehaviorNames.CrossLane,
                    System.Text.Json.JsonSerializer.Serialize(new CrossLaneParamsJsonDto { Start = new Fdp.Toolkit.Replication.PointLink(p.Start), End = new Fdp.Toolkit.Replication.PointLink(p.End) }, json), newOrder: true);
                return NodeStatus.Running;
            }
            // the phase's unit is done once its order no longer runs (an order lands a tick later: a 2 s grace)
            if (now - (double)s.PhaseSince < 2d) return NodeStatus.Running;
            var who = roster.SubordinateEntities[s.Phase == Clear ? clearer : assault];
            var order = Hrot.AI.Behaviors.Orders.CurrentOrders.Of(world, who);
            if (order.Exists && !order.Paused) return NodeStatus.Running;
            if (s.Phase == Cross) return NodeStatus.Success;
            s.Phase = Cross;
            s.Ordered = 0;
            return NodeStatus.Running;
        }
    }
}
