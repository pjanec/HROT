using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Tkb.Domain;
using Fdp.Toolkit.Weather;

namespace Fdp.Toolkit.Motion
{
    /// <summary>
    /// ⭐⭐ <c>CE-13135</c> / <c>CE-13136</c> / <c>CE-13137</c> (📄 docs/designs/air-attack/DESIGN_Airfields_And_Runways.md §16c) — a plane and the GROUND: parked, taxiing, taking off, landing, going around.
    /// The procedures have their own geometry (the runway's frame) and speed law; the route follower, the stall clamp and the ground-avoidance reflex do not act in them (§12a A9, A10).
    /// Everything is derived per step from <see cref="FieldProcedure"/> and the terrain's runway table: allocation-free.
    /// </summary>
    public sealed partial class FixedWingModel
    {
        /// <summary>Straight ahead after a lift-off or a go-around until this high over the runway (m).</summary>
        public const float ClimbOutM = 150f;
        /// <summary>The approach gate: this far before the threshold (m); the glide path meets the runway this far past it (m).</summary>
        public const float GateM = 4000f, AimM = 300f;
        /// <summary>On final the plane decides here (m over the runway): a body on the strip, or a bad approach ⇒ go around; below it lands (§12a C5).</summary>
        public const float DecisionM = 30f;
        /// <summary>The flare begins with the wheels this high (m); it sinks no slower than this (m/s).</summary>
        public const float FlareM = 6f, FlareSinkMps = 0.8f;

        /// <summary>
        /// ⭐⭐⭐ <c>CE-14029</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §47, §48) — the share of an ASSISTED strip's length the glide aims
        /// past its threshold: a carrier's wires, not a runway's 300 m <see cref="AimM"/>.
        /// 🔒 Measured: with the land aim and the land flare, a jet crossed a 310 m deck's threshold **11.3 m high**, flared over her, was still
        /// 2.9 m up at her bow and touched down **137 m PAST her, in the water**.
        /// </summary>
        public const float DeckAimShare = 0.25f;

        // ── the ground roll: a corner's speed, the taxi's acceleration and brakes, the nose wheel's rate, the aim ahead on the line ──
        private const float CornerMps = 3f, TaxiAccel = 1f, TaxiBrake = 2.5f, TurnRateDeg = 25f, PivotRateDeg = 15f, LookM = 10f, CornerM = 7f;
        /// <summary>The line-up point past the threshold; the steepest climb-out and descent (rise over run); half an attack plane's length and span (m).</summary>
        private const float LineUpM = 10f, ClimbSlope = 0.2f, DescentSlope = 0.15f, HalfLengthM = 8f, HalfSpanM = 9f;
        /// <summary>Above this share of Vr a take-off is not broken off.</summary>
        private const float CommitShare = 0.6f;
        /// <summary>A headwind or tailwind weaker than this along the runway does not choose the end (§12a C6, m/s).</summary>
        public const float CalmMps = 3f;

        /// <summary>
        /// One step of a plane that is on the ground or using a runway; false ⇒ it flies its order as before (or is a wreck). <paramref name="wanted"/> = there is something to fly for: an order, or a possessing player's throttle.
        /// </summary>
        private static bool OnField(ref MotionFrame f, in NavigationIntent intent, in FlightParams p, bool wanted, float dt)
        {
            var table = Airfields.Table(f.Terrain);
            var w = f.World;
            bool has = w.IsComponentTypeRegistered<FieldProcedure>() && w.HasComponent<FieldProcedure>(f.Self);
            if (!Alive(f))
            {
                if (has && w.GetComponentRO<FieldProcedure>(f.Self).Stage != FieldStage.None) w.GetComponentRW<FieldProcedure>(f.Self).Stage = FieldStage.None;
                return false;
            }
            if (!has)
            {
                if (!Parked(ref f, table) && (table.Count == 0 || !Lands(in f, in intent, 0u, dt))) return false;
                if (!w.IsComponentTypeRegistered<FieldProcedure>()) w.RegisterComponent<FieldProcedure>();
                w.AddComponent(f.Self, default(FieldProcedure));   // stage None IS its first value: parked, or about to start its landing
            }
            ref var s = ref w.GetComponentRW<FieldProcedure>(f.Self);

            if (s.Stage == FieldStage.None)
            {
                if (IsDown(f) || Parked(ref f, table))
                {
                    f.Velocity.Linear = Vector3.Zero;
                    if (!wanted || intent.IntentId == s.DoneIntent && intent.IntentId != 0) return true;
                    if (intent.Mode == NavigationMode.Land) { s.DoneIntent = intent.IntentId; Report(ref f, in intent, NavigationResult.Arrived, NavigationPhase.Landed, 0f); return true; }
                    return Depart(ref f, ref s, table, in intent, in p);
                }
                if (!Lands(in f, in intent, s.DoneIntent, dt)) return false;
                if (!Approach(ref f, ref s, table, in intent, in p)) return false;
            }

            if (!Airfields.TryEnd(table, s.Threshold, out var r, out int end))   // the runway is gone (its feature was deleted)
            {
                s.Stage = FieldStage.None; s.Replan = true;
                return IsDown(f);
            }
            switch (s.Stage)
            {
                case FieldStage.Taxi: case FieldStage.HoldShort: case FieldStage.LineUp:
                    if (!wanted) { s.Stage = FieldStage.None; s.Speed = 0f; f.Velocity.Linear = Vector3.Zero; return true; }   // the order was called off: it stands where it is
                    s.IntentId = intent.IntentId;
                    TaxiOut(ref f, ref s, r, end, in intent, in p, dt);
                    return true;
                case FieldStage.Roll: Roll(ref f, ref s, r, end, in intent, in p, dt); return true;   // a new order never breaks off a roll (§12a A10)
                case FieldStage.ClimbOut: case FieldStage.GoAround: ClimbAhead(ref f, ref s, r, end, in intent, in p, dt); return true;
                case FieldStage.Join: case FieldStage.GateHold: case FieldStage.Final:
                {
                    bool low = s.Stage == FieldStage.Final && f.Transform.Position.Z - r.Threshold(end).Z < DecisionM;
                    if (!low && intent.IntentId != s.LandIntent) { s.Stage = FieldStage.None; s.Replan = true; return false; }   // re-tasked in the air
                    if (s.Stage == FieldStage.Join) Join(ref f, ref s, r, end, in intent, in p, dt);
                    else if (s.Stage == FieldStage.GateHold) GateHold(ref f, ref s, r, end, in intent, in p, dt);
                    else Final(ref f, ref s, r, end, in intent, in p, dt);
                    return true;
                }
                case FieldStage.Rollout: Rollout(ref f, ref s, r, end, in intent, in p, dt); return true;
                default: TaxiIn(ref f, ref s, r, in intent, in p, dt); return true;
            }
        }

        // ── beginning ─────────────────────────────────────────────────────────────────────────────────────────────────────────

        /// <summary>Does this plane stand still on its gear? Then it is DOWN (<c>Airborne</c> 0) and set on its wheels — found here on its first step. ⭐ <c>CE-4272</c> — on ANY ground, not only by a runway: an A-10 placed on a bare field flew off its
        /// spawn point at once and crashed into the ground it stood on. Away from a runway it stays where it is; an order to fly is refused (<see cref="Depart"/>).</summary>
        private static bool Parked(ref MotionFrame f, IReadOnlyList<TerrainRunway> table)
        {
            if (f.Velocity.Linear.LengthSquared() > 0.25f) return false;
            var at = f.Transform.Position; var p = new Vector2(at.X, at.Y);
            int i = Airfields.Near(table, p, Airfields.NearM);
            if (!Gear(in f, out float gear) || at.Z - (i >= 0 && table[i].OnPaved(p, 1f) ? table[i].HeightAt(p) : f.Ground(at.X, at.Y)) > gear + 1f) return false;
            SetDown(ref f);
            Rest(ref f, i < 0 ? null : table[i], p, RotorcraftModel.YawOf(f.Transform.Rotation), gear);
            return true;
        }

        /// <summary>Is it time to land? A <c>Land</c> order, or a drawn route that ends on the ground and is flown to its last point in the air.</summary>
        private static bool Lands(in MotionFrame f, in NavigationIntent intent, uint done, float dt)
        {
            if (intent.IntentId == done && done != 0) return false;
            if (intent.Mode == NavigationMode.Land) return true;
            if (intent.Mode != NavigationMode.FollowRoute) return false;
            var path = PathOf(in f);
            if (path == null || !path.Lands || path.IntentId != intent.IntentId) return false;
            if (path.Points.Length == 0) return true;
            if (!f.World.IsComponentTypeRegistered<AirFollower>() || !f.World.HasComponent<AirFollower>(f.Self)) return false;
            var fol = f.World.GetComponentRO<AirFollower>(f.Self);
            return fol.Progress + (fol.SpeedNow + 1f) * dt >= path.Length;   // before the follower reports the route flown
        }

        private static bool Depart(ref MotionFrame f, ref FieldProcedure s, IReadOnlyList<TerrainRunway> table, in NavigationIntent intent, in FlightParams p)
        {
            var at = new Vector2(f.Transform.Position.X, f.Transform.Position.Y);
            bool named = !IsNone(intent.RunwayEnd) && Airfields.TryEnd(table, intent.RunwayEnd, out _, out _);
            TerrainRunway r; int end;
            if (named) Airfields.TryEnd(table, intent.RunwayEnd, out r, out end);
            else
            {
                int i = Airfields.Near(table, at, Airfields.NearM);
                if (i < 0) return Refuse(ref f, ref s, in intent, "take off from", null);   // down, and nowhere near a runway: it stays where it is, and says so once
                r = table[i];
                if (!IntoWind(in f, r, out end)) end = r.ToLocal(at).X <= r.Length * 0.5f ? 0 : 1;
            }
            if (!Airfields.LongEnoughToTakeOff(r, in p) || !Gear(in f, out _)) return Refuse(ref f, ref s, in intent, "take off from", r);
            var l = r.ToLocal(at);
            s = new FieldProcedure
            {
                Stage = FieldStage.Taxi, IntentId = intent.IntentId, DoneIntent = s.DoneIntent, Waits = named, Threshold = r.Threshold(end), TaxiFrom = PadAlong(r, l.X),
                Leg = MathF.Abs(l.Y) <= r.HalfWidth ? (byte)3 : (byte)0,
            };
            return true;
        }

        private static bool Approach(ref MotionFrame f, ref FieldProcedure s, IReadOnlyList<TerrainRunway> table, in NavigationIntent intent, in FlightParams p)
        {
            var at = new Vector2(f.Transform.Position.X, f.Transform.Position.Y);
            var path = intent.Mode == NavigationMode.FollowRoute ? PathOf(in f) : null;
            Vector3 spot = path != null ? path.LandingSpot : intent.FinalDestination;
            bool given = spot != Vector3.Zero;
            bool named = !IsNone(intent.RunwayEnd) && Airfields.TryEnd(table, intent.RunwayEnd, out _, out _);
            float radius = MathF.Max(1f, p.TurnRadius);
            TerrainRunway r; int end;
            if (named) Airfields.TryEnd(table, intent.RunwayEnd, out r, out end);
            else
            {
                int i = Airfields.Near(table, given ? new Vector2(spot.X, spot.Y) : at, float.MaxValue);
                if (i < 0) return !Refuse(ref f, ref s, in intent, "land on", null);
                r = table[i];
                if (!IntoWind(in f, r, out end)) end = PlanJoin(in f, r, 0, radius, out _) <= PlanJoin(in f, r, 1, radius, out _) ? 0 : 1;
            }
            if (!Airfields.LongEnoughToLand(r, in p) || !Gear(in f, out _)) return !Refuse(ref f, ref s, in intent, "land on", r);
            PlanJoin(in f, r, end, radius, out var join);
            join.Stage = FieldStage.Join; join.IntentId = join.LandIntent = intent.IntentId; join.DoneIntent = s.DoneIntent; join.Threshold = r.Threshold(end); join.Spot = spot;
            join.Waits = named || path is { LandingWaits: true }; join.Speed = MathF.Max(HorizontalSpeed(f), Stall(in p)); join.Roll = (Angle)RotorcraftModel.TiltOf(f.Transform.Rotation).Roll;
            s = join;
            return true;
        }

        /// <summary>The order cannot be carried out here: said once, reported failed, not tried again. Always true.</summary>
        private static bool Refuse(ref MotionFrame f, ref FieldProcedure s, in NavigationIntent intent, string what, TerrainRunway? r)
        {
            s.DoneIntent = intent.IntentId;
            Fdp.Core.Logging.FdpLog<FixedWingModel>.Warn("[AIR] a plane cannot {0} runway {1}: it has no gear, or the strip is shorter than its run", what, r?.Label ?? "(none on this terrain)");
            Report(ref f, in intent, NavigationResult.FailedUnreachable, IsDown(f) ? NavigationPhase.Landed : NavigationPhase.Following, 0f);
            return true;
        }

        /// <summary>The end whose landing and take-off run INTO the wind; false when the wind along the runway is calm (<see cref="CalmMps"/>). ⭐ CE-13141 — the ONE rule, shared with the brain's choice (<see cref="Airfields.IntoWind"/>).</summary>
        private static bool IntoWind(in MotionFrame f, TerrainRunway r, out int end) => Airfields.IntoWind(f.World, r, out end);   // ⭐ CE-14011 — the runway overload: her own wind, and no table walk per frame

        // ── the departure ─────────────────────────────────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// The taxi, in the runway's frame. Leg 0: from the spot to the lane beside the strip; 1: along the lane to the threshold (only from its own pad); 2: onto the centreline; 3: along the strip to the threshold (from the other end's pad,
        /// or already on it). Off the strip it waits (<see cref="FieldStage.HoldShort"/>) until its Brain gives it the runway and nobody is on the strip or landing.
        /// </summary>
        private static void TaxiOut(ref MotionFrame f, ref FieldProcedure s, TerrainRunway r, int end, in NavigationIntent intent, in FlightParams p, float dt)
        {
            var l = r.ToLocal(new Vector2(f.Transform.Position.X, f.Transform.Position.Y));
            float start = end == 0 ? LineUpM : r.Length - LineUpM, lane = r.HalfWidth + TerrainRunway.LaneOffset;
            bool own = MathF.Abs(s.TaxiFrom - start) <= r.PadRun;
            float cross = own ? start : s.TaxiFrom;
            var phase = NavigationPhase.Taxiing;
            if (s.Stage == FieldStage.LineUp)
            {
                float left = end == 0 ? r.Length - l.X : l.X;
                float yaw = Yaw(r.Heading(end)), off = MathF.Abs(Wrap(yaw - RotorcraftModel.YawOf(f.Transform.Rotation)));
                bool lined = MathF.Abs(l.Y) < 1.5f && off < 0.05f;
                // ⭐⭐ CE-14010 (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §25, §38) — "is enough runway LEFT?" is about PHYSICAL deck. On an
                //   ASSISTED strip (a catapult: TakeOffRunAvailable > Length) the aircraft does not need the type's full run of steel — it needs her
                //   length. ⛔ Without this a jet needing 1 500 m on a 310 m deck backtracks and taxis for ever and never rolls.
                // ⭐⭐ CE-14010 (§38) — on an ASSISTED strip there is NO backtrack test: CE-14012's length rule has ALREADY decided she can launch this
                //   type, and the roll reaches Vr within her deck by construction (RollAccelOn). ⛔ Measured: min(TakeOffRun, Length) * 1.05 is
                //   SELF-DEFEATING on a deck — 310 m * 1.05 = 325 m can never be "left" once the aircraft has lined up 20 m in, so a jet taxied back
                //   and forth for ever and never rolled. 🔒 The acceptance decision belongs to the length rule, not to the roll's sanity check.
                bool assisted = r.TakeOffRunAvailable > r.Length;
                if (!assisted && lined && left < p.TakeOffRun * 1.05f) { s.Stage = FieldStage.Taxi; s.Leg = 3; }
                else if (lined && !Airfields.Busy(f.World, f.Self, r, orLanding: false)) { s.Stage = FieldStage.Roll; phase = NavigationPhase.TakingOff; }   // ⭐ CE-14010 — an assisted strip reaches HERE instead
                Taxi(ref f, ref s, r, new Vector2(start, 0f), new Vector2(end == 0 ? r.Length : 0f, 0f), lined ? 0f : CornerMps, in p, dt);
                Report(ref f, in intent, NavigationResult.InProgress, phase, 0f);
                return;
            }
            Vector2 from, to; bool stop = false;
            switch (s.Leg)
            {
                case 0: from = new Vector2(s.TaxiFrom, r.HalfWidth + TerrainRunway.SpotOffset); to = new Vector2(s.TaxiFrom, lane); stop = !own; break;
                case 1: from = new Vector2(s.TaxiFrom, lane); to = new Vector2(start, lane); stop = true; break;
                case 2: from = new Vector2(cross, lane); to = new Vector2(cross, 0f); break;
                default: from = new Vector2(l.X, 0f); to = new Vector2(start, 0f); break;
            }
            bool clear = (!s.Waits || intent.ReleaseHold) && (s.Leg >= 2 || !stop || !Airfields.Busy(f.World, f.Self, r, orLanding: true));
            if (stop && clear) stop = false;
            bool there = Taxi(ref f, ref s, r, from, to, stop ? 0f : CornerMps, in p, dt);
            if (there && stop) { s.Stage = FieldStage.HoldShort; if (s.Waits && !intent.ReleaseHold) phase = NavigationPhase.AwaitingClearance; }
            else if (there)
            {
                s.Stage = FieldStage.Taxi;
                switch (s.Leg)
                {
                    case 0: s.Leg = own ? (byte)1 : (byte)2; break;
                    case 1: s.Leg = 2; break;
                    case 2: if (own) s.Stage = FieldStage.LineUp; else s.Leg = 3; break;
                    default: s.Stage = FieldStage.LineUp; break;
                }
            }
            Report(ref f, in intent, NavigationResult.InProgress, phase, 0f);
        }

        /// <summary>The take-off roll: constant acceleration to Vr on the centreline, the nose coming up over its last tenth; a body on the strip ahead breaks it off while slow.</summary>
        /// <summary>
        /// ⭐⭐⭐ <c>CE-14010</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §25, §38) — the ground roll's acceleration on THIS strip.
        /// <para>🔒 Ashore it is the type's own (<c>Vr² / 2·TakeOffRun</c>). On an ASSISTED strip — a catapult, where
        /// <see cref="TerrainRunway.TakeOffRunAvailable"/> exceeds her physical <see cref="TerrainRunway.Length"/> — it is what reaches Vr within the
        /// deck she actually has, which is what <i>"airborne by the bow"</i> means.</para>
        /// ⛔⛔ §9.3's sign was INVERTED and §24.1 cheered it for the wrong reason: <c>RollAccel</c> falls as the run GROWS, so feeding the
        /// catapult's 1 800 m in would make a jet accelerate more GENTLY and roll off the bow at taxi speed. ⭐ The ACCEPTANCE rule uses the run
        /// AVAILABLE (CE-14012); the PHYSICS uses the PHYSICAL distance. ⭐ <c>Max</c>, so an assist only ever ADDS.
        /// </summary>
        /// <summary>⭐ <c>CE-14010</c> — the share of an assisted strip's roll within which the aircraft must reach Vr: the margin that keeps it off
        /// the bow. ⛔ 1.0 was measured and it put the jet in the water.</summary>
        public const float CatapultShare = 0.6f;

        /// <summary>
        /// ⭐⭐⭐ <c>CE-14029</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §51) — the braking on THIS strip: her ARRESTOR WIRE, the exact
        /// mirror of <see cref="RollAccelOn"/>'s catapult.
        /// <para>🔒 Ashore it is the type's own (<c>Approach² / 2·LandingRun</c>). ⛔ On a deck that is sized for **750 m** of runway and she has
        /// **310** — measured: it touched down correctly at x 1141, rolled out at deck height to **x 1401**, and at x 1409.7 — PAST her bow at 1400 —
        /// fell to **z −23.25**. 260 m of rollout on 259 m of remaining deck.</para>
        /// ⚠ **This change was built and REVERTED once (§43)**, when the aircraft was still landing 137 m PAST her bow and so never reached a
        /// rollout at all: the revert was right THEN and the change is right NOW, because §48 put the wheels on her deck first.
        /// </summary>
        private static float BrakingOn(TerrainRunway r, in FlightParams p)
        {
            if (r.LandingRunAvailable <= r.Length) return p.Braking;
            float roll = MathF.Max(1f, (r.Length - AimOn(r)) * CatapultShare);
            return MathF.Max(p.Braking, p.ApproachMps * p.ApproachMps / (2f * roll));
        }

        private static float RollAccelOn(TerrainRunway r, in FlightParams p, float vr)
        {
            if (r.TakeOffRunAvailable <= r.Length) return p.RollAccel;
            // ⛔ MEASURED: sizing the acceleration to reach Vr at the END of the deck leaves NO margin, and the jet went into the sea at t 30 s
            //    (the roll starts a little after the threshold, and the integrator is per-tick). ⭐ A real catapult has it flying well before the bow:
            //    reach Vr within CatapultShare of the deck.
            float roll = MathF.Max(1f, (r.Length - LineUpM) * CatapultShare);
            return MathF.Max(p.RollAccel, vr * vr / (2f * roll));
        }

        private static void Roll(ref MotionFrame f, ref FieldProcedure s, TerrainRunway r, int end, in NavigationIntent intent, in FlightParams p, float dt)
        {
            float vr = p.VrMps;
            var l = r.ToLocal(new Vector2(f.Transform.Position.X, f.Transform.Position.Y));
            float margin = HalfLengthM;
            if (s.Speed < CommitShare * vr && Airfields.Busy(f.World, f.Self, r, orLanding: false, end == 0 ? l.X + margin : float.MinValue, end == 0 ? float.MaxValue : l.X - margin))
            {
                s.Speed = MathF.Max(0f, s.Speed - p.Braking * dt);
                if (s.Speed <= CornerMps) s.Stage = FieldStage.LineUp;
            }
            else s.Speed = MathF.Min(s.Speed + RollAccelOn(r, in p, vr) * dt, Top(in p));
            float pitch = 0f;
            if (s.Speed > 0.9f * vr) pitch = MathF.Min(s.Pitch + 6f * Deg * dt, 8f * Deg);
            s.Pitch = (Angle)pitch;
            Straighten(ref f, ref s, r, end, l, dt);
            if (s.Speed >= vr)
            {
                SetAirborne(ref f);
                s.Stage = FieldStage.ClimbOut;
                ref var log = ref LogOf(ref f);
                log.LiftOffs++; log.LiftOffSpeed = s.Speed; log.LiftOffPoint = f.Transform.Position;
            }
            Report(ref f, in intent, NavigationResult.InProgress, NavigationPhase.TakingOff, 0f);
        }

        /// <summary>After a lift-off or a go-around: straight on along the runway's line, climbing, until <see cref="ClimbOutM"/> over it. Then its order, or the circuit back to the gate.</summary>
        private static void ClimbAhead(ref MotionFrame f, ref FieldProcedure s, TerrainRunway r, int end, in NavigationIntent intent, in FlightParams p, float dt)
        {
            float want = MathF.Min(Cruise(in p), 1.4f * p.ApproachMps);
            s.Speed = Ease(s.Speed, want, Accel(in p) * dt);
            float rise = MathF.Min(p.ClimbMps, ClimbSlope * s.Speed);
            // it never rises faster than it starts to: the climb builds up over ~2 s
            float up = MathF.Min(rise, f.Velocity.Linear.Z + 0.5f * rise * dt);
            var at = OnLine(ref f, r, end, s.Speed * dt, dt);
            var next = new Vector3(at.X, at.Y, f.Transform.Position.Z + up * dt);
            Bank(ref s, in p, 0f, dt);
            s.Pitch = (Angle)Ease(s.Pitch, MathF.Max(up, 0f) / s.Speed + 3f * Deg, 6f * Deg * dt);
            Pose(ref f, next, Yaw(r.Heading(end)), s.Pitch, s.Roll, dt);
            bool again = s.Stage == FieldStage.GoAround;
            if (next.Z - r.Threshold(end).Z >= ClimbOutM)
            {
                if (again)
                {
                    PlanJoin(in f, r, end, MathF.Max(1f, p.TurnRadius), out var join);
                    s.JoinFrom = join.JoinFrom; s.JoinDir = join.JoinDir; s.Shape = join.Shape; s.Arc1 = join.Arc1; s.Straight = join.Straight; s.Arc2 = join.Arc2; s.Radius = join.Radius; s.Run = 0f;
                    s.Stage = FieldStage.Join;
                }
                else { s.Stage = FieldStage.None; s.Replan = true; }
            }
            Report(ref f, in intent, NavigationResult.InProgress, again ? NavigationPhase.Landing : NavigationPhase.TakingOff, 0f);
        }

        // ── the arrival ───────────────────────────────────────────────────────────────────────────────────────────────────────

        private static Vector2 Gate(TerrainRunway r, int end) { var t = r.Threshold(end); return new Vector2(t.X, t.Y) - r.Heading(end) * GateM; }
        /// <summary>⭐ <c>CE-14029</c> — how far past the threshold the glide aims ON THIS STRIP. Ashore <see cref="AimM"/>; on an ASSISTED strip
        /// (a deck with wires — <c>LandingRunAvailable</c> exceeds her physical length) a quarter of her deck, so the touchdown is ON her and not
        /// beyond her bow. ⭐ The mirror of <c>RollAccelOn</c>'s catapult.</summary>
        private static float AimOn(TerrainRunway r)
            => r.LandingRunAvailable > r.Length ? MathF.Min(AimM, MathF.Max(20f, (r.Length - LineUpM) * DeckAimShare)) : AimM;

        private static float GlideZ(TerrainRunway r, int end, float beforeThreshold, in FlightParams p)
            => r.HeightAt(AimOf(r, end)) + MathF.Tan(p.Glide * Deg) * (beforeThreshold + AimOn(r));
        private static Vector2 AimOf(TerrainRunway r, int end) { var t = r.Threshold(end); return new Vector2(t.X, t.Y) + r.Heading(end) * AimOn(r); }

        private static float PlanJoin(in MotionFrame f, TerrainRunway r, int end, float radius, out FieldProcedure join)
        {
            float yaw = RotorcraftModel.YawOf(f.Transform.Rotation);
            join = new FieldProcedure { JoinFrom = new Vector2(f.Transform.Position.X, f.Transform.Position.Y), JoinDir = new Vector2(MathF.Cos(yaw), MathF.Sin(yaw)), Radius = radius };
            return JoinCurve.Plan(join.JoinFrom, join.JoinDir, Gate(r, end), r.Heading(end), radius, out join.Shape, out join.Arc1, out join.Straight, out join.Arc2);
        }

        private static void Join(ref MotionFrame f, ref FieldProcedure s, TerrainRunway r, int end, in NavigationIntent intent, in FlightParams p, float dt)
        {
            float length = s.Arc1 + s.Straight + s.Arc2, left = MathF.Max(0f, length - s.Run), va = p.ApproachMps;
            // it slows for the approach on the way: 2 m/s² ending at the gate, at most 3
            float want = MathF.Min(Cruise(in p), MathF.Sqrt(va * va + 4f * left));
            s.Speed = s.Speed > want ? MathF.Max(want, s.Speed - 3f * dt) : MathF.Min(want, s.Speed + Accel(in p) * dt);
            s.Run += s.Speed * dt;
            JoinCurve.Sample(s.JoinFrom, s.JoinDir, s.Radius, s.Shape, s.Arc1, s.Straight, s.Arc2, s.Run, out var at, out float yaw, out float k);
            float over = s.Run - length;
            if (over > 0f) at += r.Heading(end) * over;
            Fly(ref f, ref s, at, yaw, k, MathF.Max(GlideZ(r, end, GateM, in p), GroundAhead(in f, at, yaw) + 100f), in p, dt);
            if (over >= 0f)
            {
                bool cleared = !s.Waits || intent.ReleaseHold;
                s.Stage = cleared ? FieldStage.Final : FieldStage.GateHold; s.Run = over;
            }
            Report(ref f, in intent, NavigationResult.InProgress, NavigationPhase.Landing, 0f);
        }

        /// <summary>Not cleared to land (§12a A6): left-hand circles that touch the final approach at the gate; each time round it asks again.</summary>
        private static void GateHold(ref MotionFrame f, ref FieldProcedure s, TerrainRunway r, int end, in NavigationIntent intent, in FlightParams p, float dt)
        {
            float radius = MathF.Max(1f, p.TurnRadius), round = 2f * MathF.PI * radius;
            s.Speed = Ease(s.Speed, MathF.Min(1.3f * p.ApproachMps, Cruise(in p)), 3f * dt);
            s.Run += s.Speed * dt;
            JoinCurve.Sample(Gate(r, end), r.Heading(end), radius, 0, round, 0f, 0f, MathF.Min(s.Run, round), out var at, out float yaw, out float k);
            float over = s.Run - round;
            if (over >= 0f)
            {
                if (intent.ReleaseHold) { at = Gate(r, end) + r.Heading(end) * over; yaw = Yaw(r.Heading(end)); s.Stage = FieldStage.Final; s.Run = 0f; }
                else { s.Run = over; JoinCurve.Sample(Gate(r, end), r.Heading(end), radius, 0, round, 0f, 0f, over, out at, out yaw, out k); }
            }
            Fly(ref f, ref s, at, yaw, k, MathF.Max(GlideZ(r, end, GateM, in p), GroundAhead(in f, at, yaw) + 100f), in p, dt);
            Report(ref f, in intent, NavigationResult.InProgress, s.Stage == FieldStage.Final ? NavigationPhase.Landing : NavigationPhase.AwaitingClearance, 0f);
        }

        /// <summary>Down the glide path on the runway's line; the decision at <see cref="DecisionM"/>; the flare; the touchdown.</summary>
        private static void Final(ref MotionFrame f, ref FieldProcedure s, TerrainRunway r, int end, in NavigationIntent intent, in FlightParams p, float dt)
        {
            Gear(in f, out float gear);
            float va = p.ApproachMps, zWas = f.Transform.Position.Z, rz = r.Threshold(end).Z;
            var at = OnLine(ref f, r, end, s.Speed * dt, dt);
            float along = r.ToLocal(at).X, before = end == 0 ? -along : along - r.Length;   // metres to the threshold (negative = past it)
            float ground = before > 0f ? rz : r.HeightAt(at), wheels = zWas - gear - ground;
            // ⭐⭐⭐ CE-14029 (§48) — ON A DECK THERE IS NO FLARE: an aircraft is flown ONTO it, not floated over it. 📐 Measured: the land flare
            //   bleeds -4.1 → -2.6 → -0.9 m/s over a distance needing 300 m+ to settle, and her WHOLE deck from the threshold is 310 m, so it
            //   touched down 137 m past her bow. ⭐ Holding the glide puts the wheels on at the aim point, which AimOn keeps inside her.
            bool assisted = r.LandingRunAvailable > r.Length;
            bool flare = !assisted && wheels < FlareM && before < AimOn(r);
            float zPath = GlideZ(r, end, before, in p), sinkMost = DescentSlope * s.Speed, z;
            if (flare)
            {
                s.Speed = MathF.Max(1.1f * Stall(in p), s.Speed - 1.5f * dt);
                // ⭐ the sink is measured against the runway: on a strip that falls away it follows it down (else it floats half the strip)
                float along0 = along - (end == 0 ? s.Speed : -s.Speed) * dt;
                float falls = before < 0f ? r.HeightAt(at) - r.At(along0, 0f).Z : 0f;
                z = zWas + falls - MathF.Max(FlareSinkMps, MathF.Tan(p.Glide * Deg) * va * MathF.Max(0f, wheels) / FlareM) * dt;
            }
            else
            {
                s.Speed = Ease(s.Speed, va, 3f * dt);
                z = Math.Clamp(zPath, zWas - sinkMost * dt, zWas + 0.5f * sinkMost * dt);
            }
            if (zWas - rz >= DecisionM && z - rz < DecisionM
                && (z - zPath > 15f || s.Speed > 1.25f * va || Airfields.Busy(f.World, f.Self, r, orLanding: false)))
            {
                s.Stage = FieldStage.GoAround; LogOf(ref f).GoArounds++;
                Report(ref f, in intent, NavigationResult.InProgress, NavigationPhase.Landing, 0f);
                ClimbAhead(ref f, ref s, r, end, in intent, in p, dt);
                return;
            }
            Bank(ref s, in p, 0f, dt);
            s.Pitch = (Angle)Ease(s.Pitch, (flare ? 6f : 2f) * Deg, 3f * Deg * dt);
            if (z - gear <= ground && before < 0f)
            {
                SetDown(ref f);
                s.Stage = FieldStage.Rollout;
                ref var log = ref LogOf(ref f);
                log.Touchdowns++; log.TouchdownSpeed = s.Speed; log.TouchdownPoint = new Vector3(at.X, at.Y, ground);
                Rest(ref f, r, at, Yaw(r.Heading(end)), gear, s.Pitch);
                f.Velocity.Linear = new Vector3(r.Heading(end) * s.Speed, 0f);
            }
            else Pose(ref f, new Vector3(at.X, at.Y, z), Yaw(r.Heading(end)), s.Pitch, s.Roll, dt);
            Report(ref f, in intent, NavigationResult.InProgress, NavigationPhase.Landing, 0f);
        }

        /// <summary>The landing run: brakes to a taxi, the nose coming down. Then it picks its spot: the ordered one while it is free, else the first free one of the landing end, then of the other.</summary>
        private static void Rollout(ref MotionFrame f, ref FieldProcedure s, TerrainRunway r, int end, in NavigationIntent intent, in FlightParams p, float dt)
        {
            s.Pitch = (Angle)Ease(s.Pitch, 0f, 4f * Deg * dt);
            s.Speed = MathF.Max(0f, s.Speed - BrakingOn(r, in p) * dt);   // ⭐ CE-14029 (§51) — her wire: stop on the deck she HAS
            Straighten(ref f, ref s, r, end, r.ToLocal(new Vector2(f.Transform.Position.X, f.Transform.Position.Y)), dt);
            if (s.Speed <= CornerMps)
            {
                s.Stage = FieldStage.TaxiIn; s.Leg = 0;
                Vector3 spot = s.Spot; var q = new Vector2(spot.X, spot.Y);
                var deck = r.DeckSpots;
                if (deck.Length > 0)
                {
                    // ⭐⭐⭐ CE-14029 (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §50) — A DECK PARKS ON THE SPOTS SHE DECLARES.
                    //   🔴 Measured: a framed runway has NO pads (CE-14021), so OnPad is false for every point and this fell through to
                    //   r.Spot(end, 0) — the LAND pad geometry, SpotOffset = 45 m off the centreline — while the loop below is `i < 2 * 0` and never
                    //   ran. The aircraft landed on her, then taxied to y = 220 - 45 = 175, over her side and into the sea; her hull ends at 177.7.
                    //   ⭐ CE-14013 gave her DeckSpots and taught the EQS to offer them; this teaches the MOTION MODEL to park on them.
                    if (!InDeck(deck, q) || Airfields.Taken(f.World, f.Self, spot))
                    {
                        spot = deck[0];
                        for (int i = 0; i < deck.Length; i++)
                            if (!Airfields.Taken(f.World, f.Self, deck[i])) { spot = deck[i]; break; }
                    }
                }
                else if (!r.OnPad(q) || Airfields.Taken(f.World, f.Self, spot))
                {
                    spot = r.Spot(end, 0);
                    for (int i = 0; i < 2 * r.SpotsPerPad; i++)
                    {
                        var c = r.Spot(i < r.SpotsPerPad ? end : 1 - end, i % r.SpotsPerPad);
                        if (Airfields.Taken(f.World, f.Self, c)) continue;
                        spot = c; break;
                    }
                }
                s.Spot = spot;
            }
            Report(ref f, in intent, NavigationResult.InProgress, NavigationPhase.Landing, 0f);
        }

        /// <summary>Along the strip to abreast of its spot, straight across into it, then round to face the strip again: parked.</summary>
        /// <summary>⭐ <c>CE-14029</c> — is this point one of the deck's DECLARED spots (within half a spot's pitch)? The deck's answer to
        /// <c>TerrainRunway.OnPad</c>, which a framed runway can never satisfy because it has no pads (CE-14021).</summary>
        private static bool InDeck(System.ReadOnlySpan<Vector3> deck, Vector2 q)
        {
            const float near2 = 12f * 12f;
            for (int i = 0; i < deck.Length; i++)
                if (Vector2.DistanceSquared(new Vector2(deck[i].X, deck[i].Y), q) <= near2) return true;
            return false;
        }

        private static void TaxiIn(ref MotionFrame f, ref FieldProcedure s, TerrainRunway r, in NavigationIntent intent, in FlightParams p, float dt)
        {
            var at = new Vector2(f.Transform.Position.X, f.Transform.Position.Y);
            var l = r.ToLocal(at); var spot = r.ToLocal(new Vector2(s.Spot.X, s.Spot.Y));
            if (s.Stage == FieldStage.Pivot)
            {
                Gear(in f, out float gear);
                float yaw = RotorcraftModel.YawOf(f.Transform.Rotation), want = Yaw(-r.PadSide);
                yaw = RotorcraftModel.TurnToward(yaw, want, PivotRateDeg, dt);
                Rest(ref f, r, at, yaw, gear); f.Velocity.Linear = Vector3.Zero;
                if (MathF.Abs(Wrap(want - yaw)) > 0.01f) { Report(ref f, in intent, NavigationResult.InProgress, NavigationPhase.Taxiing, 0f); return; }
                s.Stage = FieldStage.None; s.DoneIntent = s.LandIntent;
                if (intent.IntentId == s.LandIntent) Report(ref f, in intent, NavigationResult.Arrived, NavigationPhase.Landed, 0f);
                return;
            }
            bool there = s.Leg == 0
                ? Taxi(ref f, ref s, r, new Vector2(l.X, 0f), new Vector2(spot.X, 0f), CornerMps, in p, dt)
                : Taxi(ref f, ref s, r, new Vector2(spot.X, 0f), spot, 0f, in p, dt);
            if (there) { if (s.Leg == 0) s.Leg = 1; else s.Stage = FieldStage.Pivot; }
            Report(ref f, in intent, NavigationResult.InProgress, NavigationPhase.Taxiing, 0f);
        }

        // ── the ground roll ───────────────────────────────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// One taxi step along the line <paramref name="from"/> → <paramref name="to"/> (the runway's frame), arriving at <paramref name="atEnd"/> m/s; true once there (a corner is cut by its turn). It slows to turn, turns right round only
        /// when nearly stopped, and stops for a body in its way.
        /// </summary>
        private static bool Taxi(ref MotionFrame f, ref FieldProcedure s, TerrainRunway r, Vector2 from, Vector2 to, float atEnd, in FlightParams p, float dt)
        {
            Gear(in f, out float gear);
            var at3 = f.Transform.Position; var at = new Vector2(at3.X, at3.Y); var l = r.ToLocal(at);
            var line = to - from; float length = line.Length(); var dir = length > 0.01f ? line / length : new Vector2(l.X < r.Length * 0.5f ? 1f : -1f, 0f);
            float run = Vector2.Dot(l - from, dir), left = length - run;
            var aimLocal = from + dir * (run + LookM);
            var aim = r.At(aimLocal.X, aimLocal.Y);
            var toAim = new Vector2(aim.X - at.X, aim.Y - at.Y);
            float yaw = RotorcraftModel.YawOf(f.Transform.Rotation), error = Wrap(MathF.Atan2(toAim.Y, toAim.X) - yaw), sharp = MathF.Abs(error);
            float want = sharp > 1f ? 1.5f : p.TaxiMps + (CornerMps - p.TaxiMps) * MathF.Min(1f, sharp / 0.5f);
            float stop = MathF.Max(0f, left - (atEnd > 0f ? CornerM : 0f));
            want = MathF.Min(want, MathF.Sqrt(atEnd * atEnd + 2f * (0.6f * TaxiBrake) * stop));
            if (Airfields.Ahead(f.World, f.Self, at3, Vector2.Normalize(toAim), s.Speed, HalfLengthM, HalfSpanM)) want = 0f;
            s.Speed = s.Speed > want ? MathF.Max(want, s.Speed - TaxiBrake * dt) : MathF.Min(want, s.Speed + TaxiAccel * dt);
            // a wheel does not turn on the spot, and not at speed: the rate falls to 0.2 g across, and to nothing standing still
            float rate = s.Speed > CornerMps + 0.5f && sharp > 1f ? 0f : MathF.Min(TurnRateDeg, 2f / MathF.Max(s.Speed, 0.5f) / Deg) * MathF.Min(1f, s.Speed);
            yaw = RotorcraftModel.TurnToward(yaw, yaw + error, rate, dt);
            var next = at + new Vector2(MathF.Cos(yaw), MathF.Sin(yaw)) * s.Speed * dt;
            Rest(ref f, r, next, yaw, gear);
            f.Velocity.Linear = StepVelocity.Of(at3, f.Transform.Position, dt, f.Velocity.Linear);
            return left <= (atEnd > 0f ? CornerM : 0.3f);
        }

        /// <summary>A roll at speed: the nose wheel holds the centreline.</summary>
        private static void Straighten(ref MotionFrame f, ref FieldProcedure s, TerrainRunway r, int end, Vector2 local, float dt)
        {
            Gear(in f, out float gear);
            var at3 = f.Transform.Position;
            float sign = end == 0 ? 1f : -1f, look = MathF.Max(40f, 2f * s.Speed);
            var aim = r.At(local.X + sign * look, 0f);
            float yaw = RotorcraftModel.YawOf(f.Transform.Rotation), want = MathF.Atan2(aim.Y - at3.Y, aim.X - at3.X);
            yaw = RotorcraftModel.TurnToward(yaw, want, 5f, dt);
            var next = new Vector2(at3.X, at3.Y) + new Vector2(MathF.Cos(yaw), MathF.Sin(yaw)) * s.Speed * dt;
            Rest(ref f, r, next, yaw, gear, s.Pitch);
            f.Velocity.Linear = StepVelocity.Of(at3, f.Transform.Position, dt, f.Velocity.Linear);
        }

        /// <summary>Sets the body on its wheels at <paramref name="p"/>: on the runway's plane where it is paved, else on the ground.</summary>
        private static void Rest(ref MotionFrame f, TerrainRunway? r, Vector2 p, float yaw, float gear, float noseUp = 0f)
        {
            // ⭐⭐⭐ CE-14029 (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §50) — THE SURFACE UNDER IT, her deck included, not the bare terrain.
            //   🔴 Measured: her declared spots sit 26 m off the centreline, OUTSIDE her 30 m strip, and a framed runway has no pads (CE-14021), so
            //   OnPaved is FALSE there and this rested the aircraft on f.Ground — the SEA. It landed on her, taxied to her spot, and fell through her
            //   deck to z 0. ⭐ Exactly the CE-14004 / CE-14005 family, and f.Surface was added for it; ashore it answers the same terrain as before.
            float z = f.Surface(p.X, p.Y, f.Transform.Position.Z), pitch = 0f, roll = 0f;
            if (r != null && r.OnPaved(p, 1f))
            {
                z = r.HeightAt(p);
                float slope = (r.B.Z - r.A.Z) / MathF.Max(1f, r.Length);
                pitch = MathF.Atan(slope * (r.Along.X * MathF.Cos(yaw) + r.Along.Y * MathF.Sin(yaw)));
                roll = MathF.Atan(slope * (-r.Along.X * MathF.Sin(yaw) + r.Along.Y * MathF.Cos(yaw)));
            }
            f.Transform.Position = new Vector3(p.X, p.Y, z + gear);
            f.Transform.Rotation = BodyGeometry.Rotation(yaw, new RestingPose(0f, (Angle)(pitch + noseUp), (Angle)roll));
        }

        // ── in the air ────────────────────────────────────────────────────────────────────────────────────────────────────────

        private static void Fly(ref MotionFrame f, ref FieldProcedure s, Vector2 at, float yaw, float curvature, float height, in FlightParams p, float dt)
        {
            float z = f.Transform.Position.Z, down = MathF.Min(p.ClimbMps, DescentSlope * s.Speed), up = MathF.Min(p.ClimbMps, ClimbSlope * s.Speed);
            // the climb rate follows the height error over 3 s and changes by at most 8 m/s², so it levels off without a jerk
            float want = Math.Clamp((height - z) / 3f, -down, up), now = f.Velocity.Linear.Z;
            float vz = now + Math.Clamp(want - now, -8f * dt, 8f * dt);
            Bank(ref s, in p, -MathF.Atan(s.Speed * s.Speed * curvature / RotorcraftModel.Gravity), dt);
            s.Pitch = (Angle)Ease(s.Pitch, MathF.Atan2(vz, MathF.Max(1f, s.Speed)) + 2f * Deg, 6f * Deg * dt);
            Pose(ref f, new Vector3(at.X, at.Y, z + vz * dt), yaw, s.Pitch, s.Roll, dt);
        }

        /// <summary>The next place on the runway's extended centreline, <paramref name="step"/> m on; an offset from it closes at 2 m/s.</summary>
        private static Vector2 OnLine(ref MotionFrame f, TerrainRunway r, int end, float step, float dt)
        {
            var p = new Vector2(f.Transform.Position.X, f.Transform.Position.Y);
            float off = r.ToLocal(p).Y;
            return p + r.Heading(end) * step - r.PadSide * Math.Clamp(off, -2f * dt, 2f * dt);
        }

        private static float GroundAhead(in MotionFrame f, Vector2 at, float yaw)
        {
            float most = f.Ground(at.X, at.Y); var d = new Vector2(MathF.Cos(yaw), MathF.Sin(yaw));
            for (int i = 1; i <= 4; i++) { var q = at + d * (250f * i); most = MathF.Max(most, f.Ground(q.X, q.Y)); }
            return most;
        }

        private static void Bank(ref FieldProcedure s, in FlightParams p, float target, float dt)
        {
            float max = MaxBank(in p);
            s.Roll = (Angle)Ease(s.Roll, Math.Clamp(target, -max, max), RollRateDeg * Deg * dt);
        }

        // ── small things ──────────────────────────────────────────────────────────────────────────────────────────────────────

        private const float Deg = MathF.PI / 180f;
        private static float Yaw(Vector2 d) => MathF.Atan2(d.Y, d.X);
        private static float Wrap(float a) => MathF.IEEERemainder(a, 2f * MathF.PI);
        private static float Ease(float now, float want, float step) => now + Math.Clamp(want - now, -step, step);
        private static bool IsNone(WorldPoint p) => p.X == 0f && p.Y == 0f && p.Z == 0f;
        /// <summary>Where along the runway a plane leaves or enters its pad: its own place, inside the nearer pad.</summary>
        private static float PadAlong(TerrainRunway r, float along)
            => along <= r.Length * 0.5f ? Math.Clamp(along, 0f, r.PadRun) : Math.Clamp(along, r.Length - r.PadRun, r.Length);

        /// <summary>The height of the body's reference point over level ground on its wheels; false for a body with no landing gear.</summary>
        private static bool Gear(in MotionFrame f, out float height)
        {
            height = 0f;
            if (!CombatTkb.TryGetTemplate(f.World, f.Self, out var t) || t.GetDescriptor<BodyGeometryDto>() is not { GroundContacts.Count: > 0 } g) return false;
            height = BodyGeometry.RestingHeight(g);
            return true;
        }

        private static void SetDown(ref MotionFrame f)
        {
            if (!f.World.IsComponentTypeRegistered<FlightState>() || !f.World.HasComponent<FlightState>(f.Self)) return;
            ref var fs = ref f.World.GetComponentRW<FlightState>(f.Self);
            fs.Airborne = 0; fs.VerticalSpeed = 0f;
        }

        private static ref RunwayLog LogOf(ref MotionFrame f)
        {
            if (!f.World.IsComponentTypeRegistered<RunwayLog>()) f.World.RegisterComponent<RunwayLog>();
            if (!f.World.HasComponent<RunwayLog>(f.Self)) f.World.AddComponent(f.Self, default(RunwayLog));
            return ref f.World.GetComponentRW<RunwayLog>(f.Self);
        }
    }
}
