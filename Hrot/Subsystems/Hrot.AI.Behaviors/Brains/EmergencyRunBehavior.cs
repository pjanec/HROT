using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Navigation;
using Hrot.AI.Behaviors.Orders;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-13324</c> / <c>CE-13325</c> (<c>R-4456</c>; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md **§16a** — the trip as §18.2
    /// revised it) — ONE shared run for the ambulance, the police car and the fire engine.
    /// <para>⛔⛔ <b>§16's own sequence diagram is SUPERSEDED for the trip</b>: it has no RVP and runs priority BOTH ways. ⭐ The live lean is §18.2's revised
    /// <c>IR-28</c> — SUMO legs to the RVP and from the exit crossing, and <b>priority only while carrying a P1 / P2</b>.</para>
    /// <para>⭐ The legs (§16a's state diagram): out of the bay · <see cref="RoadUse.InTrafficPriority"/> to the RVP · <b>WAIT</b> staged until called in ·
    /// our own path to the stand (the cordon closes SUMO inside it) · the crew's work (another row) · our own path back to the exit road ·
    /// <b>home, priority only with a casualty aboard</b> · into its own bay, where the station recovery takes it back to stock (<c>IR-29</c>).</para>
    /// <para>⭐ Parallel rules (<c>R-4212</c>): it writes ONLY this vehicle (its own locomotion and its own <see cref="VehicleLights"/>); a passenger's
    /// <c>InjuryState</c> is a DECLARED cross-entity READ served from the tick-start view — ⛔ never written. Hot path (<c>R-2084</c>): an index loop over the
    /// fixed <see cref="PassengerBuffer"/>, no allocation, no LINQ.</para>
    /// </summary>
    public static class EmergencyRunBehavior
    {
        public const float DefaultSpeed = 12f;
        /// <summary>How near a leg's goal counts as arrived (m) — the handover ends a SUMO route near it, not on it.</summary>
        public const float ArriveM = 8f;
        /// <summary>⭐ <c>CE-9017</c>'s shape — a leg whose move failed while the vehicle can still move is asked again after this long (s).</summary>
        public const float RetrySeconds = 2f;

        /// <summary>The legs of §16a's state diagram, in order. ⚠ Stored as a byte in the state: ⛔ never renumber.</summary>
        public enum Leg : byte
        {
            OutOfBay = 0, ToRvp = 1, AtRvp = 2, ToStand = 3, Working = 4, ToExitRoad = 5, Home = 6, IntoBay = 7, Done = 8,
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct EmergencyRunParams
        {
            public Vector3 Rvp, Stand, ExitRoad, Home;
            public float Speed;
            /// <summary>1 ⇒ called in at once (a Trigger now; the dispatch HQ later, through the same entry).</summary>
            public byte CalledIn;
            /// <summary>⭐ <c>CE-13330</c> — 1 ⇒ hold the stand until a casualty is aboard (an ambulance); 0 ⇒ leave when the leg is reached.</summary>
            public byte WaitsForCasualty;
            /// <summary>⭐ <c>CE-13364</c> — 1 ⇒ it holds the stand until another order.</summary>
            public byte HoldsStand;
            /// <summary>⭐ <c>CE-13375</c> — 1 ⇒ it holds the stand until its crew got out and is all back aboard.</summary>
            public byte WaitsForCrew;
            /// <summary>⭐ <c>CE-13364</c> — the wrecks it goes round (<see cref="WayRound"/>).</summary>
            public Vector3 RoundFrom, RoundTo, RoundStep;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct EmergencyRunState
        {
            /// <summary><see cref="Leg"/>.</summary>
            public byte Leg;
            /// <summary>1 once the current leg's move has been issued.</summary>
            public byte Issued;
            /// <summary>⭐ <c>CE-13465</c> — 1: this leg's move was asked as its OWN driving (not through the traffic): only such a one can be asked again slower or faster.</summary>
            public byte Own;
            /// <summary>⭐ <c>CE-13325</c> — decided ONCE, on leaving the scene: 1 = a P1 / P2 is aboard ⇒ priority home. ⛔ Never re-read per frame: a
            /// casualty who dies on the way must not stand the run down mid-street, and a flapping beacon is a realism defect (<c>R-3130</c>).</summary>
            public byte CarriesCasualty;
            /// <summary>⭐ <c>CE-13462</c> ② — decided with <see cref="CarriesCasualty"/>, on leaving: 1 = a BODY is aboard (admitted dead on arrival, §10a); and how many times
            /// it has come back to its stand for the dead (at most <see cref="MaxReturnsForTheDead"/>).</summary>
            public byte CarriesBody, ReturnsForTheDead;
            /// <summary>⭐ <c>CE-13364</c> — 1 = the issued move ends beside the wrecks, not at the leg's goal.</summary>
            public byte Round;
            /// <summary>Where that move goes.</summary>
            public Vector3 RoundAt;
            /// <summary>When the current leg's move last failed while it could still move; 0 = not waiting.</summary>
            public double BlockedSince;
            /// <summary>⭐ <c>CE-13371</c> — the nearest it has come to its stand on this drive (m), and since when; <see cref="NearestAt"/> 0 = not near it yet.</summary>
            public double NearestAt;
            public float NearestM;
            /// <summary>⭐ <c>CE-13375</c> — the crew aboard when it took its stand (0 = not counted yet), and 1 once one of them got out.</summary>
            public byte CrewAboard, CrewWentOut;
            /// <summary>Since when it stands still near its stand; 0 = it moves.</summary>
            public double StillAt;
            /// <summary>⭐ <c>CE-13434</c> — 1 = the issued move is driven at the scene's speed.</summary>
            public byte Slowly;
            /// <summary>⭐ <c>CE-15056</c> — one of its medics is on his way to get in (1), and when it looks again.</summary>
            public byte MedicComing;
            public double NextMedicLookAt;
        }

        /// <summary>How often a loaded ambulance looks whether its medics are still coming (s).</summary>
        public const float MedicLookSeconds = 0.5f;

        /// <summary>
        /// ⭐⭐ <c>CE-15056</c> (📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §21.6i) — a medic is getting into THIS ambulance (his <see cref="Fdp.Toolkit.Combat.Components.CasualtyClaim"/>
        /// names it): it does not drive off. The claim lapses by itself, so nobody holds it for good. 📐 T119: it left the tick the hurt man was in, and ran over the medic who had just seated him.
        /// </summary>
        private static bool MedicComes(ref EmergencyRunState s, EntityRepository world, Entity self)
        {
            if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.CasualtyClaim>()) return false;
            double now = world.SimulationTime;
            if (now < s.NextMedicLookAt) return s.MedicComing != 0;
            s.NextMedicLookAt = now + MedicLookSeconds;
            s.MedicComing = 0;
            foreach (var medic in world.Query().With<Fdp.Toolkit.Combat.Components.CasualtyClaim>().Build())
            {
                ref readonly var claim = ref world.GetComponentRO<Fdp.Toolkit.Combat.Components.CasualtyClaim>(medic);
                if (claim.Boards != self || claim.Until <= now || !Fdp.Toolkit.Combat.Injury.IsInTheFight(world, medic)) continue;
                if (world.HasComponent<IsEmbarkedTag>(medic) && world.GetComponentRO<IsEmbarkedTag>(medic).VehicleEntity == self) continue;   // he is in
                s.MedicComing = 1;
                break;
            }
            return s.MedicComing != 0;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct EmergencyRunBlackboard
        {
            public EmergencyRunParams Params;
            public EmergencyRunState State;
        }

        [BehaviorResolver(BehaviorNames.EmergencyRun)]
        public static void Resolve(in EmergencyRunOrder order, ref EmergencyRunBlackboard block, EntityRepository world, Entity self)
        {
            block = default;
            block.Params = new EmergencyRunParams
            {
                Rvp = (Vector3)order.Rvp, Stand = (Vector3)order.Stand, ExitRoad = (Vector3)order.ExitRoad, Home = (Vector3)order.Home,
                Speed = order.Speed > 0f ? order.Speed : DefaultSpeed,
                CalledIn = order.CalledIn != 0 ? (byte)1 : (byte)0,
                WaitsForCasualty = order.WaitsForCasualty != 0 ? (byte)1 : (byte)0,
                HoldsStand = order.HoldsStand != 0 ? (byte)1 : (byte)0,
                WaitsForCrew = order.WaitsForCrew != 0 ? (byte)1 : (byte)0,
                RoundFrom = (Vector3)order.RoundFrom, RoundTo = (Vector3)order.RoundTo, RoundStep = order.RoundStep,
            };
        }

        [Behavior(BehaviorNames.EmergencyRun, Params = typeof(EmergencyRunOrder), Fulfils = nameof(OrderKind.EmergencyRun), Categories = BehaviorCategory.Civilian,
            Description = "An emergency service's run: out of its bay, in traffic with beacon and siren to the rendezvous, staged there until called in, its own path to its stand, then home - with priority only while carrying a casualty.")]
        [BTreeDefinition(BehaviorNames.EmergencyRun, Curated = true, Group = "Library/Orders", ParamsType = typeof(EmergencyRunBlackboard))]
        public static BTreeBuilder<EmergencyRunBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<EmergencyRunBlackboard, BTreeContext>()
                .StatefulAction(bb => bb.Params, bb => bb.State, Tick);

        /// <summary>
        /// ⭐ <c>CE-13325</c> — is a P1 (<c>Incapacitated</c>) or P2 (<c>Wounded</c>) aboard <paramref name="vehicle"/>? ⭐ An index loop over the fixed
        /// buffer: ⛔ no allocation, no LINQ (<c>R-2084</c>). ⚠ A cross-entity READ of a passenger's injury, declared and served from the tick-start view.
        /// </summary>
        /// <summary>⭐⭐ <c>CE-13462</c> (R-4482, §20.1f) — LOADED: a living casualty OR a body aboard — the one signal the run leaves on, admits on, and the crew
        /// goes back on (<c>MedicalResponseBehavior</c>). ⛔ A body is not <see cref="CarriesCasualty"/> (no priority, no beacon): 📐 before, a body-only load held
        /// the stand for ever and was never admitted.</summary>
        public static bool Loaded(EntityRepository world, Entity vehicle) => CarriesCasualty(world, vehicle) || CarriesBody(world, vehicle);

        /// <summary>⭐ <c>CE-13462</c> — a dead PERSON rides in <paramref name="vehicle"/>. ⛔ No allocation.</summary>
        public static bool CarriesBody(EntityRepository world, Entity vehicle)
        {
            if (!world.IsComponentTypeRegistered<PassengerBuffer>() || !world.HasComponent<PassengerBuffer>(vehicle)) return false;
            ref readonly var buffer = ref world.GetComponentRO<PassengerBuffer>(vehicle);
            if (buffer.Count == 0) return false;
            for (int i = 0; i < PassengerBuffer.Capacity; i++)
            {
                var p = buffer.Passengers[i];
                if (!p.IsNull && world.IsAlive(p) && Fdp.Toolkit.Combat.Injury.StateOf(world, p) == Fdp.Toolkit.Combat.InjuryState.Dead) return true;
            }
            return false;
        }

        /// <summary>⭐ <c>CE-13462</c> ② — how far round its stand a body brings an ambulance back (m), and how often it comes back.</summary>
        public const float DeadAtStandMetres = 60f;
        public const byte MaxReturnsForTheDead = 4;

        /// <summary>⭐ <c>CE-13462</c> ② — a dead PERSON lies within <see cref="DeadAtStandMetres"/> of <paramref name="at"/>, in nobody's seat or hands: ⛔ not an animal,
        /// not a vehicle (a person has <c>InjuryThresholds</c>). Called once, on coming home — never per frame.</summary>
        public static bool DeadLeftAt(EntityRepository world, Vector3 at)
        {
            if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.InjuryThresholds>()) return false;
            foreach (var e in world.Query().With<Fdp.Toolkit.Combat.Components.InjuryThresholds>().With<SimTransform>().Build())
            {
                if (Fdp.Toolkit.Combat.Injury.StateOf(world, e) != Fdp.Toolkit.Combat.InjuryState.Dead) continue;
                if (world.IsComponentTypeRegistered<IsEmbarkedTag>() && world.HasComponent<IsEmbarkedTag>(e)) continue;
                if (Fdp.Toolkit.Animals.Animals.IsAnimal(world, e)) continue;
                var p = world.GetComponentRO<SimTransform>(e).Position;
                float dx = p.X - at.X, dy = p.Y - at.Y;
                if (dx * dx + dy * dy <= DeadAtStandMetres * DeadAtStandMetres) return true;
            }
            return false;
        }

        public static bool CarriesCasualty(EntityRepository world, Entity vehicle)
        {
            if (!world.IsComponentTypeRegistered<PassengerBuffer>() || !world.HasComponent<PassengerBuffer>(vehicle)) return false;
            ref readonly var buffer = ref world.GetComponentRO<PassengerBuffer>(vehicle);
            if (buffer.Count == 0) return false;
            for (int i = 0; i < PassengerBuffer.Capacity; i++)
            {
                var p = buffer.Passengers[i];
                if (p.IsNull || !world.IsAlive(p)) continue;
                // ⭐ MEASURED 2026-12-29: InjuryState is DERIVED, never stored — Injury.StateOf reads the replicated Health against the type's
                //   InjuryThresholds (CE-2155, docs/DESIGN_Injury_States.md I1), so every node reads the same state. ⛔ There is no InjuryState
                //   COMPONENT to read; a first draft of this method looked for one and did not compile.
                var injury = Fdp.Toolkit.Combat.Injury.StateOf(world, p);
                if (injury == Fdp.Toolkit.Combat.InjuryState.Incapacitated || injury == Fdp.Toolkit.Combat.InjuryState.Wounded) return true;
            }
            return false;
        }

        /// <summary>
        /// ⭐ The road use of the leg <paramref name="leg"/>. ⛔ <c>InTraffic*</c> only where SUMO actually does work — 📌 <c>CE-9010</c> measured that a
        /// vehicle asked <c>InTraffic</c> on a scenario with no traffic settings is handed to NOBODY and stands still for ever; so it falls back to our own
        /// route. ⭐ Home is priority ONLY with a casualty aboard (§18.2 <c>IR-28</c>).
        /// </summary>
        public static RoadUse RoadUseOf(Leg leg, bool carriesCasualty, bool trafficRuns, bool atAccident = false)
        {
            // ⭐ CE-13364 — an accident's stand is in the CLOSED lane, 14 m from the wrecks, whichever way the lane runs: the last metres are the careful approach (WayRound), straight.
            //   📐 Along the street it could only come from the lane's own direction: 30 m from its stand it turned round, passed the wrecks and stuck in the next side street
            if (leg == Leg.ToStand && atAccident) return RoadUse.Never;
            if (!trafficRuns) return RoadUse.StronglyPrefer;            // ⭐ CE-9010 — never strand on a map SUMO does not drive
            return leg switch
            {
                Leg.ToRvp => RoadUse.InTrafficPriority,                  // out: always priority (beacon + siren)
                Leg.Home  => carriesCasualty ? RoadUse.InTrafficPriority : RoadUse.InTraffic,   // ⭐ CE-13325
                // ⭐ CE-18116 (user, 2026-12-30: "if the road leads to the incident, why the vehicles go different way?") — our own planner, but ALONG THE STREET. ⛔ Was Never: "SUMO is closed
                //   in there" had become "stay off the road", so it drove along the shop fronts and caught on a corner (lc-showcase-square)
                Leg.ToStand or Leg.ToExitRoad => RoadUse.StronglyPrefer,
                _         => RoadUse.Never,                              // the bay legs: off the road, in and out of the building
            };
        }

        /// <summary>⭐ Does the beacon burn on this leg? ⛔ OFF on an ordinary drive home — an empty ambulance with its beacon lit is what a viewer notices first.</summary>
        public static bool BeaconOn(Leg leg, bool carriesCasualty)
            => leg == Leg.ToRvp || leg == Leg.ToStand || leg == Leg.AtRvp || (leg == Leg.Home && carriesCasualty);


        /// <summary>
        /// ⭐ <c>CE-13375</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md § CE-13375, D4) — true once a man of the crew got out and as many are aboard again as
        /// were aboard when it took its stand. A man in custody is no crew, so the car never leaves on a prisoner instead of its officer. ⭐ Reads its own passenger list and
        /// each rider's custody (a declared read); writes only the run's state. Allocation-free.
        /// </summary>
        public static bool CrewBack(ref EmergencyRunState s, EntityRepository world, Entity vehicle)
        {
            if (!world.IsComponentTypeRegistered<PassengerBuffer>() || !world.HasComponent<PassengerBuffer>(vehicle)) return false;
            ref readonly var buffer = ref world.GetComponentRO<PassengerBuffer>(vehicle);
            byte crew = 0;
            for (int i = 0; i < PassengerBuffer.Capacity; i++)
            {
                var rider = buffer.Passengers[i];
                if (!rider.IsNull && world.IsAlive(rider) && !Fdp.Toolkit.Civilians.CustodyRules.InCustody(world, rider)) crew++;
            }
            if (crew > s.CrewAboard) s.CrewAboard = crew;   // the most it has carried: what it set out with, and anyone who boarded since
            if (crew < s.CrewAboard) { s.CrewWentOut = 1; return false; }
            return s.CrewWentOut != 0;
        }

        /// <summary>
        /// ⭐ ONE TICK of the run — §16a's state diagram, one leg at a time. ⭐ Writes ONLY this vehicle (its locomotion, its own lights); a passenger's
        /// injury is a declared READ (<c>R-4212</c>).
        /// </summary>
        public static NodeStatus Tick(ref EmergencyRunParams p, ref EmergencyRunState s, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<LocomotionChannel>(self)) return NodeStatus.Failure;
            var leg = (Leg)s.Leg;
            if (leg == Leg.Done) return NodeStatus.Success;
            // ⭐ CE-13401 — the crew is counted from the start of the run: an officer may be out before the run calls itself Working (📐 lc-showcase-shoplifter: the HQ saw the car at its
            //   stand first, the officer got out, and the car counted only its driver — it waited for good with everybody aboard)
            if (p.WaitsForCrew != 0 && leg < Leg.Working) CrewBack(ref s, world, self);

            // ⭐⭐ CE-13364 — out of the bay is a SHORT way to the road (§16a), never the trip. Where SUMO drives, the traffic takes it from beside its lane, or refuses it and it
            //   drives on by itself (CE-9020 ③), so the leg has nothing to do. 📐 Its goal was the rendezvous: every emergency vehicle drove its WHOLE way out by itself, across
            //   yards, beacon and siren dark (`SUMO took vehicle` never named one)
            //   ⚠ The roads keep out of a major incident's inner area from the call on (CordonClosureSource, CE-15046): 📐 the hospital's route ran through the bombed square
            if (leg == Leg.OutOfBay && s.Issued == 0 && TrafficRuns(world)) { Advance(ref s, Leg.ToRvp); return NodeStatus.Running; }

            // ⭐ AtRvp is a WAIT, not a move: staged, engine running, until CALLED IN. ⛔ Never a timer — the dispatch HQ (CE-13315) orders it
            //   through the same entry, and a sleep would race it.
            if (leg == Leg.AtRvp)
            {
                SetBeacon(world, self, BeaconOn(leg, s.CarriesCasualty != 0));
                if (p.CalledIn == 0) return NodeStatus.Running;
                Advance(ref s, Leg.ToStand);
                return NodeStatus.Running;
            }

            // ⭐ Working is another row's; this run holds its stand until it is released (CalledIn cleared by the scene).
            if (leg == Leg.Working)
            {
                // ⭐⭐ CE-13330 (aero, MD-4, §21.8) — AN AMBULANCE WAITS FOR ITS CASUALTY. The passenger IS the signal (⛔ never a timer, and
                //   ⛔ never a blackboard the vehicle cannot see): the medics stretcher him aboard, CarriesCasualty turns true, and only then
                //   does the run leave. ⛔ A fire engine (WaitsForCasualty 0) is untouched — it would otherwise hold its stand for ever.
                if (p.HoldsStand != 0 || (p.WaitsForCasualty != 0 && (!Loaded(world, self) || MedicComes(ref s, world, self)))   /* ⭐ CE-13462 — a body too */ || (p.WaitsForCrew != 0 && !CrewBack(ref s, world, self)))
                {
                    SetBeacon(world, self, BeaconOn(leg, false));
                    return NodeStatus.Running;
                }
                // ⭐ CE-13325 — the home leg is decided ONCE, HERE, on leaving. ⛔ Never re-read per frame (R-3130: a casualty dying mid-street
                //   must not stand the run down, and a flapping beacon is the realism defect).
                s.CarriesCasualty = CarriesCasualty(world, self) ? (byte)1 : (byte)0;
                s.CarriesBody = CarriesBody(world, self) ? (byte)1 : (byte)0;   // ⭐ CE-13462
                Advance(ref s, Leg.ToExitRoad);
                return NodeStatus.Running;
            }

            bool carries = s.CarriesCasualty != 0;
            SetBeacon(world, self, BeaconOn(leg, carries));

            var goal = GoalOf(leg, in p);
            double now = world.HasSingleton<GlobalTime>() ? world.GetSingleton<GlobalTime>().TotalTime : 0d;

            // ⭐ CE-18123 — called in, and nearer to its stand than the rendezvous is: straight in. 📐 ir-incident-medics: the police drove from 45 m off their stand to the rendezvous 110 m off and
            //   back, 25 s, and the man bled out. (An accident has no rendezvous: its first leg is the stand itself.)
            if (leg == Leg.ToRvp && p.CalledIn != 0 && p.RoundStep == Vector3.Zero && world.HasComponent<SimTransform>(self)
                && Flat((Vector3)world.GetComponentRO<SimTransform>(self).Position, p.Stand) <= Flat(p.Rvp, p.Stand))
            {
                LocomotionMoveTo.Stop(world, self);
                Advance(ref s, Leg.ToStand);
                return NodeStatus.Running;
            }

            // ⭐ CE-18124 — home is nearer than the exit road: straight home. 📐 ir-incident-medics: the exit road is the rendezvous BEYOND the scene; the ambulance stayed in the square with the man aboard
            // ⭐ CE-13434 — and so is one the exit road is no way home from: 📐 lc-showcase-square, 318-404 s: the loaded ambulance drove 130 m north to the rendezvous and back down through the scene to a hospital in the
            //   west, twice past the row of its own vehicles, knocking into one
            if (leg == Leg.ToExitRoad && s.Issued == 0 && world.HasComponent<SimTransform>(self)
                && (Vector3)world.GetComponentRO<SimTransform>(self).Position is var from
                && (Flat(from, p.Home) <= Flat(from, p.ExitRoad) || Flat(from, p.ExitRoad) + Flat(p.ExitRoad, p.Home) > Flat(from, p.Home) + ExitDetourM))
            {
                Advance(ref s, Leg.Home);
                return NodeStatus.Running;
            }

            // ⭐ CE-18123 — NOT called in, on its own way to the rendezvous (the traffic has no open road there): never through the scene. It waits at its edge, and goes straight in from there when
            //   called. 📐 ir-incident-medics: the hospital west of the bombed square, the rendezvous east of it: the ambulance stood in the square before the police had it secure
            if (leg == Leg.ToRvp && p.CalledIn == 0 && p.RoundStep == Vector3.Zero && s.Issued != 0 && !InTheTraffic(world, self) && world.HasComponent<SimTransform>(self)
                && Flat((Vector3)world.GetComponentRO<SimTransform>(self).Position, p.Stand) < MathF.Min(SceneEdgeM, Flat(p.Rvp, p.Stand)))
            {
                LocomotionMoveTo.Stop(world, self);
                Advance(ref s, Leg.AtRvp);
                return NodeStatus.Running;
            }

            // ⭐ CE-13315 slice C (behaviors, cross-lane; ship's NOTE "call-in resets the run") — a leg whose goal he already stands at needs no move: it is
            //   passed. 📐 The dispatch HQ calls a staged vehicle in by re-ordering the run (Resolve starts at OutOfBay): the vehicle stands ON its RVP, and a
            //   traffic move to where it already is FAILS — it retried every RetrySeconds for good (ir-command-handover: the ambulance never went in).
            if (s.Issued == 0 && world.HasComponent<SimTransform>(self)
                && Vector2.Distance(new Vector2(world.GetComponentRO<SimTransform>(self).Position.X, world.GetComponentRO<SimTransform>(self).Position.Y),
                                    new Vector2(goal.X, goal.Y)) <= (leg is Leg.OutOfBay or Leg.ToRvp && p.CalledIn != 0 && p.RoundStep == Vector3.Zero ? StopShortM : ArriveM))   // ⭐ CE-18118 — called in from its place in the queue: it is at the rendezvous
            {
                if (leg == Leg.Home) HandOverPrisoners(world, self);
                Advance(ref s, Next(leg));
                if ((Leg)s.Leg == Leg.Done) { SetBeacon(world, self, false); return NodeStatus.Success; }
                return NodeStatus.Running;
            }

            if (s.Issued == 0)
            {
                var use = RoadUseOf(leg, carries, TrafficRuns(world), atAccident: p.RoundStep != Vector3.Zero);
                // ⭐ CE-13364 — its OWN driving goes round the wrecks (📐 a police car that came from ahead drove straight into the burning one)
                var here = world.HasComponent<SimTransform>(self) ? (Vector3)world.GetComponentRO<SimTransform>(self).Position : goal;
                bool own = use is not (RoadUse.InTraffic or RoadUse.InTrafficPriority);
                var next = own ? WayRound(here, goal, in p) : goal;
                s.Round = next != goal ? (byte)1 : (byte)0;
                s.RoundAt = next;
                s.Own = own ? (byte)1 : (byte)0;
                s.Slowly = own && OnScene(here, in p, slowly: false) ? (byte)1 : (byte)0;   // ⭐ CE-13434
                if (!LocomotionMoveTo.Issue(world, self, next, own && p.RoundStep != Vector3.Zero || s.Slowly != 0 ? MathF.Min(p.Speed, SceneSpeed) : p.Speed, s.Round != 0 ? RoundArriveM : p.RoundStep != Vector3.Zero && leg == Leg.ToStand ? OnStandM + 1f : ArriveM, MoveGait.Keep,
                        source: LocomotionMoveTo.OrderSource(world, self), roadUse: use))
                {
                    // ⭐ CE-9017's shape — a leg that cannot be issued is retried, not given up on: a queue or a closed road clears.
                    if (s.BlockedSince <= 0) s.BlockedSince = Math.Max(now, 1e-6);
                    return now - s.BlockedSince < RetrySeconds ? NodeStatus.Running : NodeStatus.Failure;
                }
                s.Issued = 1; s.BlockedSince = 0;
                return NodeStatus.Running;
            }

            // ⭐ CE-13364 — near an accident the traffic leg ends where the traffic lets go of it (its queue, or the end of SUMO's part): from there it is the careful approach, round the
            //   wrecks. 📐 Before, the same move drove straight on for the point, missed it, and ended in a yard with the hurt man aboard
            if (leg == Leg.ToRvp && s.Issued != 0 && p.RoundStep != Vector3.Zero && !InTheTraffic(world, self) && world.HasComponent<SimTransform>(self)
                && Vector3.Distance((Vector3)world.GetComponentRO<SimTransform>(self).Position, goal) <= SceneNearM)
            {
                Advance(ref s, Leg.AtRvp);
                return NodeStatus.Running;
            }

            // ⭐ CE-13364 — AT its stand it stops there, whatever its move still wants. 📐 A police car 3 m from its stand was still "driving", the move failed on the queue beside it,
            //   and the retry sent it round the block again
            if (leg is Leg.ToRvp or Leg.ToStand && s.Issued != 0 && world.HasComponent<SimTransform>(self))
            {
                var now2 = world.GetComponentRO<SimTransform>(self).Position;
                float left = Vector2.Distance(new Vector2(now2.X, now2.Y), new Vector2(goal.X, goal.Y));
                // ⭐ and a wreck in its way near the stand: it stops short of it, there (an accident's own wrecks it goes round)
                // ⭐ CE-13434 — and level with it in its own lane, along the street: it stops THERE. 📐 lc-showcase-square: the place is in the middle of the road; each vehicle drove up level with it, turned square
                //   across the street onto it and stood so (31 to 54 degrees and more), in the way of everyone who left
                if (left <= OnStandM || (p.RoundStep == Vector3.Zero && left <= StopShortM && !InTheTraffic(world, self) && LevelWith(world, self, goal, leg == Leg.ToRvp ? WaitsShortM : 0f))
                    || (leg == Leg.ToRvp && p.CalledIn == 0 && left <= StopShortM && IncidentScene.QueueAhead(world, self))   // ⭐ CE-18118 — behind the one already waiting there; ⛔ never one called in: 📐 at an accident the ambulance queued behind the police car and nobody took the hurt man
                    || (leg == Leg.ToStand && left <= HeldOnSceneM && IncidentScene.ManDownAhead(world, self))   // ⭐ CE-18122 — never over the man it comes for; ⭐ CE-16046 — anywhere on scene: 📐 from 30 m off its stand on he was 2 m before its nose at 5 m/s
                    || (leg == Leg.ToStand && left <= StopShortM && p.RoundStep == Vector3.Zero 
                    && (IncidentScene.WreckAhead(world, self) || IncidentScene.WreckOn(world, goal))))
                {
                    LocomotionMoveTo.Stop(world, self);
                    Advance(ref s, Next(leg));
                    return NodeStatus.Running;
                }
            }

            // ⭐⭐ CE-13371 — HELD FOR GOOD near its stand is ON its stand, whatever holds it (abandoned cars, a queue of its own): it stops there and its crew walks the rest. 📐 ir-dispatch: a car
            //   left standing ON the ambulance's stand; the medics sat aboard to the end. ⛔ Not "standing": a hull looking for a way round backs up, and never stands long
            // ⭐ CE-15054 — and one that has gone PAST its stand at an accident stops there, level with it: its place is full of the queue (it passes the wrecks through the other lane). 📐 ir-traffic-accident: pushed
            //   to the far side by those cars it passed 8.5 m beside its stand and drove on, 28 m past it and past the wrecks
            if (leg == Leg.ToStand && s.Issued != 0 && world.HasComponent<SimTransform>(self)
                && Flat((Vector3)world.GetComponentRO<SimTransform>(self).Position, goal) is var off
                && (HeldForGood(ref s, off, now, IncidentScene.Standing(world, self)) || (p.RoundStep != Vector3.Zero && PastIt(in s, off))))
            {
                LocomotionMoveTo.Stop(world, self);
                Advance(ref s, Next(leg));
                return NodeStatus.Running;
            }

            // ⭐⭐ CE-13434 — among the wounded and the other crews it drives slowly, in and out. 📐 ir-incident-medics, 289 s: one arriving at 10 m/s met the loaded one coming out head-on, and the knock killed the man aboard
            // ⛔ Not a leg through the traffic, whose first stretch back to the road it drives itself: asked again it is no slower. 📐 lc-showcase-buffalo (CE-13465): a police car sent home from a park asked again
            //   every tick, its path never came, and it stood there for good
            if (s.Own != 0 && leg is Leg.ToStand or Leg.ToExitRoad or Leg.Home && p.RoundStep == Vector3.Zero && !InTheTraffic(world, self) && world.HasComponent<SimTransform>(self)
                && OnScene((Vector3)world.GetComponentRO<SimTransform>(self).Position, in p, s.Slowly != 0) != (s.Slowly != 0))
            {
                s.Issued = 0;
                return NodeStatus.Running;
            }

            // ⭐⭐ CE-13434 — driving by itself and standing still this long with a move on: it asks again, with fresh tries to get free. 📌 drone's NOTE (tut-119): the move neither failed nor moved, and nothing noticed
            if (leg != Leg.ToStand && !InTheTraffic(world, self) && world.HasComponent<SimTransform>(self))
            {
                if (!IncidentScene.Standing(world, self)) s.StillAt = 0d;
                else if (s.StillAt <= 0d) s.StillAt = Math.Max(now, 1e-6);
                else if (now - s.StillAt >= HeldSeconds) { s.StillAt = 0d; s.Issued = 0; return NodeStatus.Running; }
            }

            // ⭐ CE-13364 — beside the wrecks it does not have to REACH the point: as soon as the next stretch is clear it drives on (📐 a car circled a point it could not turn onto)
            if (s.Round != 0 && world.HasComponent<SimTransform>(self) && WayRound((Vector3)world.GetComponentRO<SimTransform>(self).Position, goal, in p) != s.RoundAt)
            {
                s.Issued = 0;
                return NodeStatus.Running;
            }

            var status = world.GetComponentRO<LocomotionChannel>(self).Status;
            if (status == NodeStatus.Failure)
            {
                if (s.BlockedSince <= 0) s.BlockedSince = Math.Max(now, 1e-6);
                if (now - s.BlockedSince < RetrySeconds) return NodeStatus.Running;
                s.Issued = 0;                                    // ask again
                return NodeStatus.Running;
            }
            if (status != NodeStatus.Success) return NodeStatus.Running;
            if (s.Round != 0) { s.Issued = 0; return NodeStatus.Running; }   // ⭐ CE-13364 — beside the wrecks: the next stretch

            // ⭐⭐ CE-13348 (§10 admission) — ARRIVING HOME WITH A CASUALTY IS AN ADMISSION. ⭐ The ONE step every carrier calls
            //   (HospitalAdmission.AdmitFrom): the ambulance here, the air ambulance from its own run — ⛔ never a second unload per vehicle kind.
            //   ⚠ A hospital FULL for his priority leaves him aboard and admits nobody: the run then drives on rather than dropping him in the
            //   car park (the "full hospital" case the handoff asked to be named).
            if (leg == Leg.Home && (carries || s.CarriesBody != 0))   // ⭐ CE-13462 — a body is admitted too (dead on arrival)
            {
                var hospital = Fdp.Toolkit.Behavior.HospitalAdmission.HospitalAt(world, world.GetComponentRO<SimTransform>(self).Position.AsVector3);
                // ⭐⭐ CE-15057 (and ship's CE-16049, the same fix found from lc-showcase-patrol-notices) — it unloads and deletes OTHER entities and takes the hospital's bed: inside the brains' parallel phase it is a follow-up (as HandOverPrisoners). 📐 ir-traffic-accident threw here
                //   under HROT_READ_CHECK=1
                if (!hospital.IsNull && AdmitAt(world, self, hospital))
                    s.CarriesCasualty = CarriesCasualty(world, self) ? (byte)1 : (byte)0;   // ⭐ re-read ONCE, here: his load has genuinely changed
            }

            if (leg == Leg.Home) HandOverPrisoners(world, self);
            // ⭐⭐ CE-13462 ② (🔒 R-4482: "the ambulance comes back for the dead after admitting") — home from a run that carried someone, with bodies still lying at
            //   its stand: back to the stand, the beacon off (no emergency), and its crew (riding with it, MedicalResponse) load the next. 📐 lc-showcase-armed-response:
            //   two guards, two gangsters and a medic lay there for good once both ambulances had gone. ⛔ At most MaxReturnsForTheDead — never an endless shuttle
            if (leg == Leg.Home && p.WaitsForCasualty != 0 && (carries || s.CarriesBody != 0) && s.ReturnsForTheDead < MaxReturnsForTheDead && DeadLeftAt(world, p.Stand))
            {
                s.ReturnsForTheDead++;
                s.CarriesCasualty = 0; s.CarriesBody = 0;
                Advance(ref s, Leg.ToStand);
                SetBeacon(world, self, false);
                return NodeStatus.Running;
            }
            // ⭐ CE-13434 — "arrived" is within the move's radius (8 m), its hull still drives to the point itself: at its stand it stops there. 📐 lc-showcase-square, 345 s: 3 m short of the stand it crept on, turned across the street onto it and stood
            //   so for good, people before it, in the way of every other
            if (leg == Leg.ToStand && p.RoundStep == Vector3.Zero && !InTheTraffic(world, self)) LocomotionMoveTo.Stop(world, self);
            Advance(ref s, Next(leg));
            if ((Leg)s.Leg == Leg.Done)
            {
                SetBeacon(world, self, false);                   // ⭐ home and parked: the beacon is out
                return NodeStatus.Success;
            }
            return NodeStatus.Running;
        }

        /// <summary>⭐ <c>CE-13375</c> (D5) — home at a police station with a man in custody: he is handed over (<see cref="Fdp.Toolkit.Civilians.CustodyHandover"/>). It destroys him,
        /// so inside the brains' parallel phase it runs as a follow-up.</summary>
        private static void HandOverPrisoners(EntityRepository world, Entity self)
        {
            if (!world.HasComponent<SimTransform>(self) || !Fdp.Toolkit.Civilians.CustodyHandover.CarriesPrisoner(world, self)) return;
            var station = Fdp.Toolkit.Civilians.CustodyHandover.StationAt(world, world.GetComponentRO<SimTransform>(self).Position.AsVector3);
            if (station.IsNull) return;
            if (ParallelReadCheck.Defers(world)) { ParallelReadCheck.CurrentBatch!.Later(HandOverAfterPhase.Instance, self, 0, (long)station.PackedValue); return; }
            Fdp.Toolkit.Civilians.CustodyHandover.HandOverFrom(world, self, station);
        }

        /// <summary>
        /// ⭐⭐ THE one step a carrier at a hospital calls — the ambulance's home leg and (⭐ <c>CE-13456</c>) the air ambulance's Unload stop on the roof pad:
        /// <see cref="Fdp.Toolkit.Behavior.HospitalAdmission.AdmitFrom"/>. It unloads and deletes OTHER entities and takes the hospital's beds, so inside the brains'
        /// parallel phase it is a follow-up (CE-15057, R-4212) and answers false; outside it, true when someone was admitted.
        /// </summary>
        public static bool AdmitAt(EntityRepository world, Entity carrier, Entity hospital)
        {
            if (ParallelReadCheck.Defers(world)) { ParallelReadCheck.CurrentBatch!.Later(AdmitAfterPhase.Instance, carrier, 0, (long)hospital.PackedValue); return false; }
            return Fdp.Toolkit.Behavior.HospitalAdmission.AdmitFrom(world, carrier, hospital) > 0;
        }

        private sealed class AdmitAfterPhase : Fdp.Core.Jobs.IPhaseFollowUp
        {
            public static readonly AdmitAfterPhase Instance = new();
            public void Apply(EntityRepository repo, Entity e, int code, long arg) => Fdp.Toolkit.Behavior.HospitalAdmission.AdmitFrom(repo, e, new Entity((ulong)arg));
        }

        private sealed class HandOverAfterPhase : Fdp.Core.Jobs.IPhaseFollowUp
        {
            public static readonly HandOverAfterPhase Instance = new();
            public void Apply(EntityRepository repo, Entity e, int code, long arg) => Fdp.Toolkit.Civilians.CustodyHandover.HandOverFrom(repo, e, new Entity((ulong)arg));
        }

        /// <summary>⭐ <c>CE-13364</c> — this near an accident a vehicle the traffic let go of drives the careful approach (m).</summary>
        public const float SceneNearM = 60f;

        /// <summary>Its move is in SUMO's hands (its own intent, or its own kinematics while SUMO holds it).</summary>
        private static bool InTheTraffic(EntityRepository world, Entity self)
            => world.IsComponentTypeRegistered<NavigationIntent>() && world.HasComponent<NavigationIntent>(self)
               && world.GetComponentRO<NavigationIntent>(self).Mode == NavigationMode.Traffic;

        /// <summary>⭐ <c>CE-13364</c> — this near its goal it IS there, though its move has not ended (m).</summary>
        public const float OnStandM = 4f;

        /// <summary>⭐ <c>CE-13364</c> — this near its stand, a wreck in its way ends the drive (m).</summary>
        public const float StopShortM = 30f;

        /// <summary>⭐ <c>CE-13371</c> — no nearer to its stand by <see cref="NearerM"/> (m) for this long (s) is held for good. Going round a parked vehicle (CE-13369) takes up to about 18 s:
        /// 3 s behind it, 12 m back at 2 m/s, and the same 12 m forward again.</summary>
        public const float HeldSeconds = 20f, NearerM = 1f;

        /// <summary>⭐ <c>CE-18123</c> — standing STILL this long (s) near its stand is held as well: one with a way round starts on it after 3 s (CE-13369), so it has none.</summary>
        public const float StillSeconds = 6f;

        /// <summary>⭐ <c>CE-16046</c> — and one that stands STILL for <see cref="HeldSeconds"/> this near its stand (m; the dispatcher's own "on scene"): its crew walks. 📐 ir-incident-medics: an ambulance behind two
        /// police cars in a one-lane street, 39 m from its stand and 31 m from the casualties, sat there with its crew aboard to the end.</summary>
        public const float HeldOnSceneM = SupportCommandBehavior.DefaultOnSceneMetres;

        /// <summary>⭐ <c>CE-18123</c> — a vehicle not called in stops this far from its stand (m): the inner 50 m of a major incident and the room to stop in.</summary>
        public const float SceneEdgeM = 70f;

        /// <summary>⭐ <c>CE-13434</c> — within <see cref="SceneNearM"/> of its stand at a big incident; once driving <paramref name="slowly"/>, until it is 5 m farther off.</summary>
        private static bool OnScene(Vector3 here, in EmergencyRunParams p, bool slowly)
            => p.RoundStep == Vector3.Zero && Flat(here, p.Stand) <= SceneNearM + (slowly ? 5f : 0f);

        /// <summary>⭐ <c>CE-13434</c> — the exit road is taken only when it makes the way home no longer than this (m).</summary>
        public const float ExitDetourM = 40f;

        /// <summary>⭐ <c>CE-13434</c> — how far past its stopping distance it starts to stop (m), how hard it brakes there (m/s²), and how straight along the street it must be driving (cosine: 15 degrees).</summary>
        public const float LevelAheadM = 1f, LevelBrake = 4f, LevelCos = 0.966f, KerbSlackM = 1f;   // ⭐ KerbSlackM — pushed aside by the others it drives up to a metre over the edge of the road (📐 7.1 m off the middle of a 12.8 m street)

        /// <summary>⭐ <c>CE-13461</c> — at a WAITING place it stops in its lane from this far before it on (m). 📐 lc-showcase-armed-response, 298 s: slowing for the bend out of its lane to the middle of the street it was never "about to be level"; it
        /// pulled out to the place, was called in there and swung straight back.</summary>
        public const float WaitsShortM = 15f;

        /// <summary>
        /// ⭐⭐ <c>CE-13434</c> — <paramref name="self"/> drives along the street <paramref name="place"/> (a point in the middle of it) lies on, in a lane of that street, and is about to be level with it. Stopped now it
        /// stands along the kerb of its own lane and leaves the rest of the street free. False off a road, across it, or past the place. Allocation-free.
        /// </summary>
        public static bool LevelWith(EntityRepository world, Entity self, Vector3 place, float atLeast = 0f)
        {
            var t = world.GetComponentRO<SimTransform>(self);
            var f = Vector3.Transform(Vector3.UnitX, t.Rotation);
            var way = new Vector2(f.X, f.Y);
            if (way.LengthSquared() < 1e-4f) return false;
            way = Vector2.Normalize(way);
            var at = new Vector2(place.X, place.Y);
            var to = at - new Vector2(t.Position.X, t.Position.Y);
            float along = Vector2.Dot(to, way), beside = MathF.Abs(to.X * way.Y - to.Y * way.X);
            float speed = world.IsComponentTypeRegistered<SimVelocity>() && world.HasComponent<SimVelocity>(self) ? world.GetComponentRO<SimVelocity>(self).Linear.Length() : 0f;
            if (along < 0f || along > MathF.Max(atLeast, LevelAheadM + speed * speed / (2f * LevelBrake))) return false;
            var holder = Fdp.Toolkit.Spatial.Eqs.RoadWalk.HolderOf(world);
            if (holder == null) return false;
            using var lease = holder.Borrow();
            var roads = lease.Value;
            if (!roads.Segments.IsCreated || roads.Segments.Length == 0 || !roads.GridHead.IsCreated) return false;
            var (segment, on, off) = global::CarKinem.Road.RoadGraphNavigator.FindClosestRoadPoint(at, roads);
            if (segment < 0) return false;
            ref readonly var road = ref roads.Segments[segment];
            float half = 0.5f * road.LaneWidth * Math.Max(1, road.LaneCount);
            if (off > half || beside > half + KerbSlackM) return false;
            // the street's direction there
            int steps = Fdp.Toolkit.Spatial.Eqs.RoadWalk.Steps(road.Length, 5f);
            float best = float.MaxValue;
            var axis = Vector2.Zero;
            var prev = Fdp.Toolkit.Spatial.Eqs.RoadWalk.At(in road, 0f);
            for (int k = 1; k <= steps; k++)
            {
                var next = Fdp.Toolkit.Spatial.Eqs.RoadWalk.At(in road, (float)k / steps);
                float d = Vector2.DistanceSquared((prev + next) * 0.5f, on);
                if (d < best && next != prev) { best = d; axis = next - prev; }
                prev = next;
            }
            return axis != Vector2.Zero && MathF.Abs(Vector2.Dot(Vector2.Normalize(axis), way)) >= LevelCos;
        }

        private static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.X, a.Y), new Vector2(b.X, b.Y));

        /// <summary>⭐ <c>CE-13371</c> — keeps the nearest it has been; true once it is within <see cref="StopShortM"/> and has come no nearer for <see cref="HeldSeconds"/>.</summary>
        private static bool HeldForGood(ref EmergencyRunState s, float left, double now, bool still)
        {
            if (!still || left > HeldOnSceneM) s.StillAt = 0d;
            else if (s.StillAt <= 0d) s.StillAt = Math.Max(now, 1e-6);
            else if (now - s.StillAt >= (left <= StopShortM ? StillSeconds : HeldSeconds)) return true;
            if (s.NearestAt <= 0d ? left <= StopShortM : left < s.NearestM - NearerM)
            {
                s.NearestM = left; s.NearestAt = Math.Max(now, 1e-6);
                return false;
            }
            return s.NearestAt > 0d && left <= StopShortM && now - s.NearestAt >= HeldSeconds;
        }

        /// <summary>⭐ <c>CE-15054</c> — it came this near its stand (m) and is moving away again: it will come no nearer.</summary>
        public const float PastItM = 10f;

        private static bool PastIt(in EmergencyRunState s, float left) => s.NearestAt > 0d && s.NearestM <= PastItM && left > s.NearestM + 0.5f * NearerM;

        /// <summary>⭐ <c>CE-13364</c> — how fast it drives beside an accident (m/s), how near a point beside the wrecks counts as reached, and how close to the wrecks its straight
        /// way may pass (m).</summary>
        public const float SceneSpeed = 6f, RoundArriveM = 2.5f, RoundClearM = 2.7f;

        /// <summary>
        /// ⭐ <c>CE-13364</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §9) — where to drive next from <paramref name="here"/> toward <paramref name="goal"/>: the goal when
        /// the straight way clears the wrecks, else first a point beside their near end, then one beside their far end — a step to the side the order names.
        /// </summary>
        public static Vector3 WayRound(Vector3 here, Vector3 goal, in EmergencyRunParams p)
        {
            var a = new Vector2(p.RoundFrom.X, p.RoundFrom.Y); var b = new Vector2(p.RoundTo.X, p.RoundTo.Y);
            var step = new Vector2(p.RoundStep.X, p.RoundStep.Y);
            float length = Vector2.Distance(a, b);
            if (step.LengthSquared() < 0.01f || length < 0.1f) return goal;
            var h = new Vector2(here.X, here.Y); var g = new Vector2(goal.X, goal.Y);
            if (Clears(h, g, a, b)) return goal;
            var way = (b - a) / length;
            bool fromFront = Vector2.Dot(h - (a + b) * 0.5f, way) > 0f;
            var near = fromFront ? b + way * RoundClearM : a - way * RoundClearM;
            var far = fromFront ? a - way * RoundClearM : b + way * RoundClearM;
            bool beside = Clears(h, far + step, a, b);
            var at = (beside ? far : near) + step;
            return new Vector3(at, goal.Z);
        }

        /// <summary>The straight way from <paramref name="p"/> to <paramref name="q"/> stays <see cref="RoundClearM"/> clear of the segment ab (sampled every half metre).</summary>
        private static bool Clears(Vector2 p, Vector2 q, Vector2 a, Vector2 b)
        {
            int n = Math.Clamp((int)(Vector2.Distance(p, q) * 2f), 1, 400);
            var ab = b - a;
            for (int i = 0; i <= n; i++)
            {
                var x = Vector2.Lerp(p, q, (float)i / n);
                float t = Math.Clamp(Vector2.Dot(x - a, ab) / ab.LengthSquared(), 0f, 1f);
                if (Vector2.Distance(x, a + ab * t) < RoundClearM) return false;
            }
            return true;
        }

        /// <summary>The leg after <paramref name="leg"/> (§16a's state diagram).</summary>
        public static Leg Next(Leg leg) => leg switch
        {
            Leg.OutOfBay => Leg.ToRvp,
            Leg.ToRvp => Leg.AtRvp,
            Leg.AtRvp => Leg.ToStand,
            Leg.ToStand => Leg.Working,
            Leg.Working => Leg.ToExitRoad,
            Leg.ToExitRoad => Leg.Home,
            Leg.Home => Leg.IntoBay,
            _ => Leg.Done,
        };

        private static void Advance(ref EmergencyRunState s, Leg to) { s.Leg = (byte)to; s.Issued = 0; s.BlockedSince = 0; s.NearestAt = 0; s.NearestM = 0f; s.StillAt = 0; }

        /// <summary>⭐ <c>CE-13297</c> — this vehicle's OWN beacon (and the siren with it; <c>LightRuleSystem</c> sounds it only above a speed).
        /// ⭐ Written as a whole value, never mutated in place (CLAUDE.md "NEW COMPONENTS"), and only on this entity (<c>R-4212</c>).</summary>
        public static void SetBeacon(EntityRepository world, Entity self, bool on)
        {
            if (!world.IsComponentTypeRegistered<VehicleLights>() || !world.HasComponent<VehicleLights>(self)) return;
            var lights = world.GetComponentRO<VehicleLights>(self);
            // ⭐ MEASURED 2026-12-29: the beacon and siren live in VehicleLights.Emergency (BeaconBit | SirenBit), NOT in a 'Bits' field — a first
            //   draft guessed the name and did not compile. LightRuleSystem sounds the siren only above a speed (CE-13297).
            // ⭐⭐ CE-3936 — the crew's SWITCH (BeaconSwitchBit), which LightRuleSystem keeps frame to frame, ⛔ never the beacon / siren bits it recomputes
            //   every frame: written directly they fought the rule — 3 → 0 → 3 every frame a car was not priority-driving (stuck, on scene): ~2 400 changes
            //   in 20 min in lc-showcase-square. The beacon bit is set at once (shown this frame); the SIREN stays the rule's alone (driving with priority, moving).
            //   A crew responding switches BOTH (beacon + siren switch): the rule then sounds the siren whenever it moves, lit and silent while it stands.
            const byte Switches = VehicleLights.BeaconSwitchBit | VehicleLights.SirenSwitchBit;
            byte want = (byte)(on ? (lights.Emergency | Switches | VehicleLights.BeaconBit)
                                  : (lights.Emergency & ~(Switches | VehicleLights.BeaconBit | VehicleLights.SirenBit)));
            if (want == lights.Emergency) return;                // ⛔ no write when nothing changes: a chunk-version bump per frame is churn
            lights.Emergency = want;
            world.SetComponent(self, lights);
        }

        /// <summary>⭐ <c>CE-9010</c> — can a vehicle be handed to SUMO here (a SUMO net AND the scenario's traffic settings)? 📌 Measured there: a vehicle
        /// asked <c>InTraffic</c> where SUMO does no work is handed to NOBODY and stands still for ever.</summary>
        public static bool TrafficRuns(EntityRepository world) => PlatformConvoyBehavior.TrafficRuns(world);

        /// <summary>The goal of <paramref name="leg"/> under <paramref name="p"/>.</summary>
        public static Vector3 GoalOf(Leg leg, in EmergencyRunParams p) => leg switch
        {
            Leg.OutOfBay or Leg.ToRvp => p.Rvp,
            Leg.ToStand => p.Stand,
            Leg.ToExitRoad => p.ExitRoad,
            Leg.Home or Leg.IntoBay => p.Home,
            _ => Vector3.Zero,
        };
    }
}
