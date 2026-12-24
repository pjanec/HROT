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

        /// <summary>The lining-up point: <see cref="ApproachMetres"/> back from <c>Start</c> along the lane's axis (Start → End).</summary>
        public static Vector3 Approach(in ClearLaneParams p)
        {
            var d = new Vector3(p.End.X - p.Start.X, p.End.Y - p.Start.Y, 0f);
            return d.LengthSquared() < 1e-6f ? p.Start : p.Start - Vector3.Normalize(d) * ApproachMetres;
        }
        public const byte ToStart = 0, Clearing = 1, Exiting = 2, Proofing = 3, Aside = 4;
        /// <summary>⭐ <c>CE-6603</c> ① (user-approved `2026-12-24`) — at the lane's end the clearer drives on, the tool on, this far (m) past it along the axis: out of the
        /// field, clear of the lane's far edge, room to turn. 📐 T12: it stopped IN the lane exit and the follow-on truck rammed it there.</summary>
        public const float ExitMetres = 20f;
        /// <summary>⭐ <c>CE-6603</c> ② — back on the near side after its proofing pass it steps this far (m) off the lane's axis, so the lane is free.</summary>
        public const float AsideMetres = 15f;
        /// <summary>The point <see cref="ExitMetres"/> past the lane's end on its axis.</summary>
        public static Vector3 ExitPoint(in ClearLaneParams p)
        {
            var d = new Vector3(p.End.X - p.Start.X, p.End.Y - p.Start.Y, 0f);
            return d.LengthSquared() < 1e-6f ? p.End : p.End + Vector3.Normalize(d) * ExitMetres;
        }
        /// <summary>The parking point: <see cref="AsideMetres"/> square to the axis from the lining-up point (left of the way in).</summary>
        public static Vector3 AsidePoint(in ClearLaneParams p)
        {
            var d = new Vector2(p.End.X - p.Start.X, p.End.Y - p.Start.Y);
            if (d.LengthSquared() < 1e-6f) return Approach(in p);
            var u = Vector2.Normalize(d);
            return Approach(in p) + new Vector3(-u.Y, u.X, 0f) * AsideMetres;
        }
        /// <summary>⭐ <c>CE-6603</c> — on the lane's axis the clearer drives in LEGS this long (m), the next given when the one in hand is <see cref="LegNextMetres"/>
        /// from its end: a leg this short cannot be routed round the field. 📐 <c>mf-clear-lane-and-cross</c>: the field KNOWN and priced very high (MS-T3), the
        /// 15 m planned move from the lining-up point to the mouth swung south round the field and into it at its edge (a mine, 1500 → 337); the lane itself
        /// would have been routed round the same way. The back-out's walk does the same for the same reason (§11, <c>TrailWalk</c>).</summary>
        public const float LegMetres = 3f, LegNextMetres = 1.5f;
        /// <summary>⭐ <c>CE-6603</c> — off the axis by more than this (m) before the mouth ⇒ it lines up again from the approach point. 📐 T12: the convoy's lead truck
        /// rammed the clearer on the axis; knocked off it, the clearer came back heading SOUTH, and a 3 m leg east lay inside its turning circle — it arced into
        /// the field off the lane and struck a mine.</summary>
        public const float ReLineMetres = 2.5f;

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
        public static Vector3 LegToward(Vector3 from, Vector3 to, Vector3 here)
        {
            var d = new Vector2(to.X - from.X, to.Y - from.Y);
            float len = d.Length();
            if (len < 1e-3f) return to;
            var u = d / len;
            float along = Math.Clamp(Vector2.Dot(new Vector2(here.X - from.X, here.Y - from.Y), u), 0f, len);
            float t = MathF.Min(len, along + LegMetres);
            return t >= len ? to : new Vector3(from.X + u.X * t, from.Y + u.Y * t, to.Z);
        }

        /// <summary>⭐ <c>CE-6603</c> — keeps the clearer on the axis <paramref name="from"/> → <paramref name="to"/> by legs: a new leg when none is in hand, or the
        /// one in hand is nearly done. False when the move cannot be issued.</summary>
        private static bool Legs(ref ClearLaneState s, EntityRepository world, Entity self, Vector3 from, Vector3 to, Vector3 here, float speed, float arrive, Fdp.Toolkit.Behavior.Diagnostics.MoveSource source)
        {
            if (s.Issued != 0 && Flat(here, s.LegEnd) > LegNextMetres && LocomotionMoveTo.Status(world, self) == NodeStatus.Running) return true;
            var leg = LegToward(from, to, here);
            if (!LocomotionMoveTo.Issue(world, self, leg, speed, leg == to ? arrive : LegNextMetres * 0.5f, MoveGait.Keep, source: source)) return false;
            s.LegEnd = leg;
            s.Issued = 1;
            return true;
        }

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
            if (s.Phase == ToStart && s.Lined == 0)
            {
                var approach = Approach(in p);
                if (Flat(here, approach) <= StartRadius || Flat(here, p.Start) <= StartRadius) { s.Lined = 1; s.Issued = 0; }
                else
                {
                    if (s.Issued == 0)
                    {
                        if (!LocomotionMoveTo.Issue(world, self, approach, p.Speed, StartRadius * 0.5f, MoveGait.Keep, source: source)) return NodeStatus.Failure;
                        s.Issued = 1;
                    }
                    return NodeStatus.Running;
                }
            }
            // ⭐ CE-6603 — knocked off the axis before the mouth (a bump, a detour): line up again, never a leg it cannot turn onto
            if (s.Phase == ToStart && s.Lined != 0 && Flat(here, p.Start) > StartRadius && OffAxis(Approach(in p), p.Start, here) > ReLineMetres)
            {
                s.Lined = 0;
                s.Issued = 0;
                return NodeStatus.Running;
            }
            if (s.Phase == ToStart)
            {
                if (Flat(here, p.Start) <= StartRadius)
                {
                    ClearerEquipment.SetActive(world, self, true, (Fdp.Toolkit.Terrain.MineClearingTool)p.Tool, p.Width);   // the tool on at the lane's mouth
                    s.ToolOn = 1;
                    s.Phase = Clearing;
                    s.Issued = 0;
                }
                else
                {
                    // ⭐ CE-6603 — lined up: on to the mouth by legs on the axis, never a planned move round a known field
                    return Legs(ref s, world, self, Approach(in p), p.Start, here, p.Speed, StartRadius * 0.5f, source) ? NodeStatus.Running : NodeStatus.Failure;
                }
            }
            // ⭐⭐ CE-6603 (user-approved `2026-12-24`) — the lane is not done at its end: ① out past the far edge (tool on), ② back down it in its own track
            //   with the tool on — the PROOFING pass (MR-15: the flail leaves a seeded ~2 %, a second pass takes most of the rest), ③ off the axis on the
            //   near side, tool off. The convoy holds for as long as this runs (BreachWorks reads ClearLane). 📐 T12: it stopped in the lane exit, a flail
            //   survivor went off under the first truck in the cleared lane
            if (s.Phase == Clearing && Flat(here, p.End) <= EndRadius) { s.Phase = Exiting; s.Issued = 0; }
            if (s.Phase == Exiting)
            {
                var exit = ExitPoint(in p);
                if (Flat(here, exit) > EndRadius)
                    return Legs(ref s, world, self, p.End, exit, here, p.Pace, EndRadius * 0.5f, source) ? NodeStatus.Running : NodeStatus.Failure;
                s.Phase = Proofing; s.Issued = 0;
            }
            if (s.Phase == Proofing)
            {
                if (Flat(here, p.Start) > EndRadius)
                    return Legs(ref s, world, self, ExitPoint(in p), p.Start, here, p.Pace, EndRadius * 0.5f, source) ? NodeStatus.Running : NodeStatus.Failure;
                ClearerEquipment.SetActive(world, self, false);
                s.ToolOn = 0;
                s.Phase = Aside; s.Issued = 0;
            }
            if (s.Phase == Aside)
            {
                var aside = AsidePoint(in p);
                if (Flat(here, aside) <= StartRadius)
                {
                    LocomotionMoveTo.Stop(world, self);
                    return NodeStatus.Success;
                }
                if (s.Issued == 0)
                {
                    if (!LocomotionMoveTo.Issue(world, self, aside, p.Speed, StartRadius * 0.5f, MoveGait.Keep, source: source)) return NodeStatus.Failure;
                    s.Issued = 1;
                }
                return NodeStatus.Running;
            }
            // ⭐ CE-6603 — the lane at the tool's pace, by legs on its axis (a known field would route a planned move round it)
            return Legs(ref s, world, self, p.Start, p.End, here, p.Pace, EndRadius * 0.5f, source) ? NodeStatus.Running : NodeStatus.Failure;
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
