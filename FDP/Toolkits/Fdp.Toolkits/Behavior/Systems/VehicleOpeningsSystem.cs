using System;
using System.Collections.Generic;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Behavior.Systems
{
    /// <summary>
    /// ⭐⭐ <c>CE-4670</c> (VA-S2, VA-4; 📄 docs/designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md §4, §5) — THE writer of <see cref="VehicleOpenings"/>,
    /// on the BOARDING ARBITER (the passenger list's owner, <see cref="Embarkation.OwnsVehicle"/>). It WATCHES the passenger list rather than every boarding path:
    /// a seat whose occupant changed (a man boarded or left — embark, dismount, ejection, a re-carry) opens every opening of its type that serves that seat's ROLE
    /// (Opening since now, once); an opening nobody has used for its open seconds + <see cref="HoldSeconds"/> starts Closing. The animation is derived
    /// (<see cref="VehicleOpenings.Progress"/>), so a ramp writes twice per dismount. First sight (a scenario, a reload, a late join, a claim that moved here)
    /// opens nothing. ⭐ A crewman's "head out" (<see cref="OpeningRequestEvent"/>, a request to this owner — the interaction transport carries one raised
    /// elsewhere): his seat's HATCHES open and are marked <see cref="OpeningSlot.CrewExposed"/>, which the idle close never closes; head in closes them; his seat
    /// changing hands clears it.
    /// ⭐ Parallel contract: serial, in the <c>Interactions</c> capability (after the appliers); writes only vehicles whose passenger list this node owns; the
    /// component is ADDED with its final value (D-31). 0 B per steady frame (a track is allocated on first sight).
    /// </summary>
    [UpdateInPhase(SystemPhase.Simulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public sealed class VehicleOpeningsSystem : IEcsModuleSystem
    {
        /// <summary>How long an opening stays open after its last use before it closes (s).</summary>
        public const double HoldSeconds = 2.0;
        /// <summary>⭐ CE-19038 — how long a ship lies still at the quay before her gangway goes down (s).</summary>
        public const double GangwayAfterSeconds = 3.0;

        private sealed class Track
        {
            public readonly Entity[] Occupant = new Entity[PassengerBuffer.Capacity];
            public readonly double[] LastUse = new double[VehicleOpenings.Capacity];
            /// <summary>⭐ CE-13409 (§6h) — a door used by a man getting in or out: when its leaf starts to open and to close (sim s; 0 = nothing planned).</summary>
            public readonly double[] OpenAt = new double[VehicleOpenings.Capacity], CloseAt = new double[VehicleOpenings.Capacity];
            /// <summary>⭐ CE-13418 — how long that swing takes, each way (s), and whether it shuts a door that was held open (a cuffed man's: the escort opened it).</summary>
            public readonly float[] OpenOver = new float[VehicleOpenings.Capacity], CloseOver = new float[VehicleOpenings.Capacity];
            public int ShutsHeld;
            public double LiesSince = -1;   // ⭐ CE-19038 — since when the gangway may be down; −1 = it may not
        }

        [Fdp.Core.SimulationMemory("per-vehicle LastUse times drive closing idle openings after OpenSeconds+HoldSeconds; empty closes hatches")]
        private readonly Dictionary<Entity, Track> _tracks = new();
        private EntityRepository? _for;
        private int _epoch;
        private EntityQuery? _vehicles;

        /// <summary>Openings this node opened (rails, diagnostics).</summary>
        [field: Fdp.Core.WorldDerived("diagnostic counter of openings opened")]
        public long Opened { get; private set; }

        /// <summary>Head-out / head-in requests this node applied (rails, diagnostics).</summary>
        [field: Fdp.Core.WorldDerived("diagnostic counter of head-out/head-in requests")]
        public long Requests { get; private set; }

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<PassengerBuffer>() || !repo.IsComponentTypeRegistered<VehicleOpenings>()
                || !repo.IsComponentTypeRegistered<TkbIdentity>()) return;
            if (Fdp.Toolkit.Replay.ReplayState.IsActive(repo)) { _tracks.Clear(); return; }   // the recording holds what the arbiter wrote
            if (Fdp.Toolkit.Replication.Services.WorldEpoch.Moved(repo, ref _epoch) | !ReferenceEquals(repo, _for) || _vehicles == null)
            {
                _for = repo;
                _tracks.Clear();
                _vehicles = repo.Query().With<PassengerBuffer>().With<TkbIdentity>().Build();
                _people = null; _aboard = null; _movers = null;
            }
            if (!repo.HasSingletonUnmanaged<GlobalTime>() || !repo.HasSingletonManaged<ITkbDatabase>() || repo.GetSingletonManaged<ITkbDatabase>() is not { } tkb) return;
            double now = repo.GetSingletonUnmanagedRO<GlobalTime>().TotalTime;
            bool seatRoles = repo.IsComponentTypeRegistered<CarrierSeats>();
            if (repo.Bus.IsRegistered<OpeningRequestEvent>()) ApplyRequests(repo, tkb, now, seatRoles);

            foreach (var v in _vehicles!)
            {
                if (!Embarkation.OwnsVehicle(repo, v) || !tkb.TryGetByType(repo.GetComponentRO<TkbIdentity>(v).TkbType, out var type)) continue;
                var openings = VehicleOpeningsCatalog.Of(type);
                if (openings.Length == 0) continue;
                ref readonly var list = ref repo.GetComponentRO<PassengerBuffer>(v);

                if (!_tracks.TryGetValue(v, out var track))
                {
                    // ⭐ first sight: remember who sits where; a vehicle without the component gets it, every opening closed (added with its final value, D-31)
                    track = NewTrack(v, in list);
                    if (!repo.HasComponent<VehicleOpenings>(v)) repo.AddComponent(v, new VehicleOpenings { Count = (byte)openings.Length });
                    continue;
                }

                // ① a seat changed hands ⇒ the openings serving its role are used now
                int used = 0;
                for (int s = 0; s < PassengerBuffer.Capacity; s++)
                {
                    var who = list.Passengers[s];
                    if (who == track.Occupant[s]) continue;
                    bool leaves = who.IsNull;
                    var whom = leaves ? track.Occupant[s] : who;
                    track.Occupant[s] = who;
                    var role = seatRoles && repo.HasComponent<CarrierSeats>(v) ? repo.GetComponentRO<CarrierSeats>(v).Roles[s] : SeatRole.Passenger;
                    int serving = VehicleOpeningsCatalog.ServingMask(openings, s, role);
                    if (BoardingDoors.RampOf(repo, v, s, out int over, out _)) serving = 1 << over;   // ⭐ CE-16050 — the way he goes, not the hatch over his seat
                    // ⭐⭐ CE-13409 (§6h, the IG's timing) — a man gets in or out through a door by himself: its leaf opens and closes INSIDE his crossing, so that his hand meets it
                    Fdp.Toolkit.Tkb.Domain.OpeningDto his = null!;
                    bool doored = repo.IsAlive(whom) && BoardingDoors.DoorFor(repo, whom, v, s, out his, out _, out _);
                    if (doored)   // ⭐ CE-13447 (DB-22, DB-23) — the door he USES, when it is not the one that names his seat
                    {
                        int bit = 0;
                        for (int i = 0; i < openings.Length; i++) if (ReferenceEquals(openings[i], his)) bit = 1 << i;
                        if ((serving & bit) == 0) serving = bit;
                    }
                    if (doored && Fdp.Toolkit.Combat.Injury.IsInTheFight(repo, whom)
                        && (leaves ? BoardingDoors.On(repo, whom, Fdp.Toolkit.Navigation.TraversalKind.ExitVehicle) || !Embarkation.OwnsPosition(repo, whom) : BoardingDoors.StillGettingIn(repo, whom, v)))
                    {
                        // ⭐⭐ CE-13418 — when and how fast: the door's own data. A CUFFED man opens nothing: his escort has, or does it now
                        var clip = BoardingDoors.ClipOf(his, leaves);
                        bool cuffed = Fdp.Toolkit.Civilians.CustodyRules.IsRestrained(repo, whom);
                        for (int i = 0; i < openings.Length; i++)
                            if ((serving & (1 << i)) != 0)
                            {
                                track.OpenAt[i] = cuffed ? now : now + clip.OpensAt;
                                track.CloseAt[i] = now + clip.ShutsAt;
                                track.OpenOver[i] = clip.OpenSeconds; track.CloseOver[i] = clip.ShutSeconds;
                                if (cuffed) track.ShutsHeld |= 1 << i; else track.ShutsHeld &= ~(1 << i);
                            }
                        continue;
                    }
                    used |= serving;
                }
                // ⭐ CE-3759 — a man in a cabin stands up and sits down without the doors: they open for who ASKS for them (📌 bus-firefight-moving: eight men leaving their seats opened both doors at 10 m/s)
                if (used != 0) used &= ~LayoutDoors(repo, v, openings);
                // ⭐ CE-5087 (OS-R6) — an open-sea hull's ramps open only while it is moored; elsewhere they are shut (never on a man on them)
                bool berthed = Fdp.Toolkit.Motion.Moored.MayOpenRamps(repo, v);
                if (!berthed) used &= ~Ramps(openings);
                // ⭐⭐ CE-19038 (DESIGN_Gangway G-4, G-5) — a ship's gangway goes down by itself once she lies still at the quay, stays down, and comes up when she is ordered to sail
                int gangway = -1; bool gangwayDown = false;
                if (Fdp.Toolkit.Motion.Gangways.Of(openings, out int gw, out var gwo))
                {
                    gangway = gw;
                    gangwayDown = Fdp.Toolkit.Motion.Gangways.MayBeDown(repo, v, gwo);
                    if (!gangwayDown) { track.LiesSince = -1; used &= ~(1 << gw); }
                    else if (track.LiesSince < 0) track.LiesSince = now;
                    if (gangwayDown && now - track.LiesSince >= GangwayAfterSeconds) used |= 1 << gw;
                }
                int byHand = 0;   // ⭐ CE-13418 — swung by a man getting in or out: at his clip's pace
                for (int i = 0; i < openings.Length; i++) if (track.OpenAt[i] > 0d && now >= track.OpenAt[i]) { used |= 1 << i; track.OpenAt[i] = 0d; byHand |= 1 << i; }   // ⭐ CE-13409
                for (int i = 0; i < openings.Length; i++) if ((used & (1 << i)) != 0) track.LastUse[i] = now;

                // ② open what is used; close what has been idle past its open time + the hold
                if (!repo.HasComponent<VehicleOpenings>(v)) continue;
                ReopenUnderClimbers(repo, v, openings, now);
                ref readonly var cur = ref repo.GetComponentRO<VehicleOpenings>(v);
                int toOpen = 0, toClose = 0;
                int shutByDriving = DoorsShutByDrivingOff(repo, v, openings, in cur);
                for (int i = 0; i < openings.Length && i < cur.Count; i++)
                {
                    bool open = cur.IsOpenOrOpening(i);
                    if ((shutByDriving & (1 << i)) != 0) { if (open) toClose |= 1 << i; continue; }   // ⭐ CE-13308
                    if (open && (!berthed || (i == gangway && !gangwayDown)) && openings[i].Kind == OpeningKind.Ramp && !SomeoneOnRamp(repo, v, openings[i])) { toClose |= 1 << i; continue; }
                    if (i == gangway) { if (!open && (used & (1 << i)) != 0) toOpen |= 1 << i; continue; }   // it never idles shut
                    if ((used & (1 << i)) != 0) { if (!open) toOpen |= 1 << i; }
                    else if (track.CloseAt[i] > 0d)   // ⭐ CE-13409 — he pulls it shut behind him; a door HELD open (men being loaded) stays
                    {
                        if (now < track.CloseAt[i]) continue;
                        track.CloseAt[i] = 0d;
                        if (open && (!cur.Slots[i].CrewExposed || (track.ShutsHeld & (1 << i)) != 0)) { toClose |= 1 << i; byHand |= 1 << i; }
                        track.ShutsHeld &= ~(1 << i);
                    }
                    else if (open && !cur.Slots[i].CrewExposed && now - track.LastUse[i] >= openings[i].OpenSeconds + HoldSeconds)
                    {
                        if (SomeoneOnRamp(repo, v, openings[i])) continue;   // ⭐ CE-3749 (C-5) — never shut on a man walking off
                        if (SomeoneOnHisWay(repo, v, openings[i])) { track.LastUse[i] = now; continue; }   // ⭐ CE-13394 — nor in the face of one on his way to it
                        if (InDoorway(repo, v, openings[i])) track.LastUse[i] = now;   // ⭐ CE-3757 — never shut on a man in the doorway; the hold restarts when he leaves
                        else toClose |= 1 << i;
                    }
                }
                int exposedUsed = 0;
                for (int i = 0; i < openings.Length && i < cur.Count; i++) if ((used & (1 << i)) != 0 && cur.Slots[i].CrewExposed) exposedUsed |= 1 << i;
                if ((toOpen | toClose | exposedUsed) == 0) continue;
                ref var rw = ref repo.GetComponentRW<VehicleOpenings>(v);
                for (int i = 0; i < openings.Length && i < rw.Count; i++)
                {
                    // his seat changed hands: nobody's head is out now. ⭐ CE-13308 — a DOOR held open is no head: it stays held while men are loaded through it
                    if ((used & (1 << i)) != 0 && openings[i].Kind is not (OpeningKind.Door or OpeningKind.CargoDoor)) rw.Slots[i].CrewExposed = false;
                    if ((toOpen & (1 << i)) != 0) { rw.Slots[i] = new OpeningSlot { State = OpeningState.Opening, Since = now, Seconds = (byHand & (1 << i)) != 0 ? track.OpenOver[i] : 0f }; Opened++; }
                    else if ((toClose & (1 << i)) != 0) rw.Slots[i] = new OpeningSlot { State = OpeningState.Closing, Since = now, Seconds = (byHand & (1 << i)) != 0 ? track.CloseOver[i] : 0f };
                }
            }
        }

        /// <summary>
        /// ⭐ <c>CE-13308</c> (Urban Incident §20.1, SD-7) — driving away shuts the doors: a GROUND vehicle moving at <see cref="MovingMps"/> or faster shuts its
        /// <c>Door</c> and <c>CargoDoor</c> openings, held ones too. ⛔ Not a layout's doors (their own rule, CE-3757), not an aircraft's (CE-13163).
        /// </summary>
        private static int DoorsShutByDrivingOff(EntityRepository repo, Entity v, Fdp.Toolkit.Tkb.Domain.OpeningDto[] openings, in VehicleOpenings cur)
        {
            int mask = 0;
            for (int i = 0; i < openings.Length; i++)
                if (openings[i].Kind is OpeningKind.Door or OpeningKind.CargoDoor && cur.IsOpenOrOpening(i)) mask |= 1 << i;
            // nothing open ⇒ nothing asked of the layout (its lookup allocates; this runs every tick)
            if (mask == 0 || Speed(repo, v) < MovingMps || Fdp.Toolkit.Motion.Locomotions.IsAircraft(repo, v)) return 0;
            return mask & ~LayoutDoors(repo, v, openings);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3749</c> (Vehicles_With_Decks C-5) — a SHAPED ramp does not close while anything stands on it (a body <c>Aboard</c> the vehicle whose place in
        /// its frame is on the ramp's plan, beyond the hinge): a closing ramp would trap a man or a jeep inside a wall. Asked only when a ramp is about to close.
        /// </summary>
        private bool SomeoneOnRamp(EntityRepository repo, Entity v, Fdp.Toolkit.Tkb.Domain.OpeningDto o)
        {
            if (o.Kind != Fdp.Toolkit.Tkb.Domain.OpeningKind.Ramp || o.LengthM <= 0f) return false;
            if (SomeoneClimbingOnto(repo, v, o)) return true;   // ⭐ CE-3801 — a man mid-climb from the water onto it is on it
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.Aboard>()) return false;
            _aboard ??= repo.Query().With<Fdp.Toolkit.Terrain.Aboard>().Build();
            foreach (var e in _aboard)
            {
                ref readonly var a = ref repo.GetComponentRO<Fdp.Toolkit.Terrain.Aboard>(e);
                float fc = o.FacingDegrees * (MathF.PI / 180f), ox = MathF.Cos(fc), oy = MathF.Sin(fc);   // ⭐ CE-3785 — along the way it opens, across it
                float along = (a.Local.X - o.HingeX) * ox + (a.Local.Y - o.HingeY) * oy, side = -(a.Local.X - o.HingeX) * oy + (a.Local.Y - o.HingeY) * ox;
                if (along < -RampClearM || MathF.Abs(side) > o.WidthM * 0.5f + RampClearM) continue;
                if (a.Frame.Resolve(repo) == v) return true;
            }
            return false;
        }

        /// <summary>⭐ <c>CE-13394</c> — is anyone on his way over this ramp, off or on (<see cref="RampTraffic.Anyone"/>)? Asked only when a ramp is about to close.</summary>
        private bool SomeoneOnHisWay(EntityRepository repo, Entity v, Fdp.Toolkit.Tkb.Domain.OpeningDto o)
        {
            if (o.Kind != Fdp.Toolkit.Tkb.Domain.OpeningKind.Ramp || o.LengthM <= 0f || !repo.IsComponentTypeRegistered<Fdp.Toolkit.Navigation.NavigationIntent>()) return false;
            _movers ??= repo.Query().With<Fdp.Toolkit.Navigation.NavigationIntent>().Build();
            return RampTraffic.Anyone(repo, v, o, _movers);
        }

        [Fdp.Core.WorldDerived("a cached query, rebuilt from the world")]
        private EntityQuery? _movers;

        /// <summary>⭐ CE-3801 — a ramp already CLOSING when a man started climbing onto it (the raise and his climb in the same tick) goes down again, from where it is.</summary>
        private void ReopenUnderClimbers(EntityRepository repo, Entity v, Fdp.Toolkit.Tkb.Domain.OpeningDto[] openings, double now)
        {
            var cur = repo.GetComponentRO<VehicleOpenings>(v);
            for (int i = 0; i < openings.Length && i < cur.Count; i++)
            {
                if (cur.Slots[i].State != OpeningState.Closing || openings[i].Kind != Fdp.Toolkit.Tkb.Domain.OpeningKind.Ramp || openings[i].LengthM <= 0f
                    || !SomeoneClimbingOnto(repo, v, openings[i])) continue;
                double since = now - cur.ProgressAt(i, openings[i].OpenSeconds, now) * openings[i].OpenSeconds;
                repo.GetComponentRW<VehicleOpenings>(v).Slots[i] = new OpeningSlot { State = OpeningState.Opening, Since = since };
            }
        }

        /// <summary>⭐ CE-3801 — a man on the over-the-side climb whose end lies on this vehicle's ramp (he is not <c>Aboard</c> until he stands on it). Asked only when a ramp is about to close.</summary>
        private bool SomeoneClimbingOnto(EntityRepository repo, Entity v, Fdp.Toolkit.Tkb.Domain.OpeningDto o)
        {
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Navigation.LinkTraversal>() || !repo.HasComponent<SimTransform>(v)) return false;
            _climbing ??= repo.Query().With<Fdp.Toolkit.Navigation.LinkTraversal>().Build();
            ref readonly var t = ref repo.GetComponentRO<SimTransform>(v);
            var inverse = System.Numerics.Quaternion.Conjugate(t.Rotation);
            foreach (var e in _climbing)
            {
                var c = repo.GetComponentRO<Fdp.Toolkit.Navigation.LinkTraversal>(e);
                if (c.Kind != Fdp.Toolkit.Navigation.TraversalKind.OverSide) continue;
                var at = System.Numerics.Vector3.Transform(c.To - t.Position.AsVector3, inverse);
                if (OnRampPlan(o, at) && at.Z < o.HingeZ + o.LengthM) return true;
            }
            return false;
        }

        /// <summary>Is the frame point <paramref name="local"/> on the ramp's plan (beyond the hinge, within its width), grown by a body's half-width?</summary>
        private static bool OnRampPlan(Fdp.Toolkit.Tkb.Domain.OpeningDto o, System.Numerics.Vector3 local)
        {
            float fc = o.FacingDegrees * (MathF.PI / 180f), ox = MathF.Cos(fc), oy = MathF.Sin(fc);   // ⭐ CE-3785 — along the way it opens, across it
            float along = (local.X - o.HingeX) * ox + (local.Y - o.HingeY) * oy, side = -(local.X - o.HingeX) * oy + (local.Y - o.HingeY) * ox;
            return along >= -RampClearM && along <= o.LengthM + RampClearM && MathF.Abs(side) <= o.WidthM * 0.5f + RampClearM;
        }

        /// <summary>How far round the ramp's plan a body still holds it open (m): his body's half-width.</summary>
        private const float RampClearM = 0.4f;

        [Fdp.Core.WorldDerived("a cached query, rebuilt from the world")]
        private EntityQuery? _aboard;

        [Fdp.Core.WorldDerived("a cached query, rebuilt from the world")]
        private EntityQuery? _climbing;

        /// <summary>
        /// ⭐ VA-4 — apply the head-out / head-in requests for vehicles this node arbitrates (others' were carried to their arbiter by the transport): the man must
        /// sit in the vehicle; the HATCHES serving his seat's role open (Opening since now, unless already open) and are marked exposed, or — head in — close
        /// (Closing since now) and are unmarked.
        /// <para>⭐ <c>CE-3757</c> — a request may NAME an opening (<see cref="OpeningRequestEvent.DoorPlus1"/>): a man seated, standing <c>Aboard</c> or within
        /// <see cref="ReachM"/> of the hull asks, or (⭐ CE-19028) a vehicle with no seat for a person, for itself. A door of the vehicle's layout (a template door naming it) opens only while the vehicle is slower than
        /// <see cref="MovingMps"/>, is not pinned open (the idle close shuts it after the hold) and never closes on a man in its doorway.</para>
        /// </summary>
        private void ApplyRequests(EntityRepository repo, ITkbDatabase tkb, double now, bool seatRoles)
        {
            var events = repo.ReadEvents<OpeningRequestEvent>();
            for (int e = 0; e < events.Length; e++)
            {
                ref readonly var req = ref events[e];
                var v = req.Vehicle;
                if (!Embarkation.OwnsVehicle(repo, v) || !repo.HasComponent<TkbIdentity>(v)
                    || !tkb.TryGetByType(repo.GetComponentRO<TkbIdentity>(v).TkbType, out var type)) continue;
                var openings = VehicleOpeningsCatalog.Of(type);
                if (openings.Length == 0 || !repo.HasComponent<PassengerBuffer>(v)) continue;
                bool way = req.Verb is OpeningVerb.Lower or OpeningVerb.Raise or OpeningVerb.LowerToPass;
                int mask;
                int seat = SeatOf(repo.GetComponentRO<PassengerBuffer>(v), req.Man);
                if (req.DoorPlus1 != 0)
                {
                    int named = -1;
                    for (int i = 0; i < openings.Length; i++) if (openings[i].Id == req.DoorPlus1 - 1) { named = i; break; }
                    if (named < 0 || (seat < 0 && !(req.Man == v && !SeatsPeople(repo, v)) && !(way && (Reaches(repo, v, type, req.Man) || AtBoarding(repo, v, req.Man, openings, named))))) continue;   // ⭐ CE-19028 — a crewless vehicle asks for itself
                    mask = 1 << named;
                }
                else
                {
                    if (seat < 0) continue;   // not aboard: nothing of his to open
                    var role = seatRoles && repo.HasComponent<CarrierSeats>(v) ? repo.GetComponentRO<CarrierSeats>(v).Roles[seat] : SeatRole.Passenger;
                    mask = VehicleOpeningsCatalog.ServingMask(openings, role);
                }
                // ⭐ CE-3745 (H-8) — HeadOut / HeadIn work the HATCHES; Lower / Raise the ramps and doors (a ramp is no hatch to put a head out of)
                for (int i = 0; i < openings.Length; i++) if ((openings[i].Kind == OpeningKind.Hatch) == way) mask &= ~(1 << i);
                if (mask == 0) continue;   // no such opening for him (a passenger in the back, a car)
                bool opens = req.Verb is OpeningVerb.HeadOut or OpeningVerb.Lower or OpeningVerb.LowerToPass, holds = req.Verb != OpeningVerb.LowerToPass;   // ⭐ CE-15028 — lowered to pass: not held down
                if (Fdp.Toolkit.Motion.Gangways.Of(openings, out int gw, out var gwo) && (!opens || !Fdp.Toolkit.Motion.Gangways.MayBeDown(repo, v, gwo))) mask &= ~(1 << gw);   // ⭐ CE-19038 — no man shuts it behind him, none lowers it at sea
                if (opens && !Fdp.Toolkit.Motion.Moored.MayOpenRamps(repo, v)) mask &= ~Ramps(openings);   // ⭐ CE-5087 — no ramp lowered at sea
                int layout = LayoutDoors(repo, v, openings);
                if (opens && (mask & layout) != 0 && Speed(repo, v) >= MovingMps && !Fdp.Toolkit.Motion.Locomotions.IsAircraft(repo, v)) mask &= ~layout;   // ⭐ CE-3757 — no door opens on a moving vehicle; ⭐ CE-13163 — an aircraft's do: they are its jump doors
                if (mask == 0) continue;

                if (!_tracks.TryGetValue(v, out var track)) track = NewTrack(v, in repo.GetComponentRO<PassengerBuffer>(v));
                if (opens) for (int i = 0; i < openings.Length; i++) if ((mask & (1 << i)) != 0) track.LastUse[i] = now;

                if (!repo.HasComponent<VehicleOpenings>(v))
                {
                    var fresh = new VehicleOpenings { Count = (byte)openings.Length };
                    if (opens)
                        for (int i = 0; i < openings.Length; i++)
                            if ((mask & (1 << i)) != 0) { fresh.Slots[i] = new OpeningSlot { State = OpeningState.Opening, Since = now, CrewExposed = holds && (layout & (1 << i)) == 0 }; Opened++; }
                    repo.AddComponent(v, fresh);   // with its final value (D-31)
                    Requests++;
                    continue;
                }
                ref var rw = ref repo.GetComponentRW<VehicleOpenings>(v);
                for (int i = 0; i < openings.Length && i < rw.Count; i++)
                {
                    if ((mask & (1 << i)) == 0) continue;
                    bool open = rw.IsOpenOrOpening(i);
                    if (opens)
                    {
                        if (!open) { rw.Slots[i] = new OpeningSlot { State = OpeningState.Opening, Since = now }; Opened++; }
                        if (holds) rw.Slots[i].CrewExposed = (layout & (1 << i)) == 0;   // ⭐ CE-3745 — a LOWERED ramp exposes the compartment behind it, and the mark holds it down (the idle close spares it) until Raise; ⭐ CE-3757 — a layout door closes by itself
                    }
                    else
                    {
                        rw.Slots[i].CrewExposed = false;
                        if (open && !SomeoneOnRamp(repo, v, openings[i]) && !SomeoneOnHisWay(repo, v, openings[i]) && !InDoorway(repo, v, openings[i]))
                            rw.Slots[i] = new OpeningSlot { State = OpeningState.Closing, Since = now };   // ⭐ CE-3749 (C-5), CE-3757
                    }
                }
                Requests++;
            }
        }

        private Track NewTrack(Entity v, in PassengerBuffer list)
        {
            var track = new Track();
            for (int s = 0; s < PassengerBuffer.Capacity; s++) track.Occupant[s] = list.Passengers[s];
            _tracks[v] = track;
            return track;
        }

        /// <summary>⭐ CE-3757 — how near the hull a man must be to work a door from outside (m).</summary>
        public const float ReachM = 3f;

        /// <summary>⭐ CE-5123 — how much farther out (m) than the ramp's foot a VEHICLE may wait for it: a beached craft's ramp comes down in the wash, and the vehicle waits on the dry sand behind it.</summary>
        public const float RampWaitM = 15f;
        /// <summary>⭐ CE-3757 — a layout door opens only below this speed (m/s).</summary>
        public const float MovingMps = 0.5f;
        /// <summary>⭐ CE-3757 — how near the doorway a live man keeps a layout door open (m).</summary>
        public const float DoorwayM = 0.6f;

        private static float Speed(EntityRepository repo, Entity v)
        {
            if (!repo.IsComponentTypeRegistered<SimVelocity>() || !repo.HasComponent<SimVelocity>(v)) return 0f;
            var l = repo.GetComponentRO<SimVelocity>(v).Linear;
            return MathF.Sqrt(l.X * l.X + l.Y * l.Y);
        }

        /// <summary>The template layout of the vehicle (its frame's pieces), or null when it carries none.</summary>
        private static Fdp.Toolkit.Terrain.FramePieces? Layout(EntityRepository repo, Entity v)
            => repo.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.FramedBuilding>() && repo.HasComponent<Fdp.Toolkit.Terrain.FramedBuilding>(v)
               && repo.HasSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() && repo.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() is { } world
                ? Fdp.Toolkit.Terrain.FramePieces.Of(world.FrameAssets, repo.GetComponentRO<Fdp.Toolkit.Terrain.FramedBuilding>(v).Template.ToString()) : null;

        private static int Ramps(Fdp.Toolkit.Tkb.Domain.OpeningDto[] openings)
        {
            int mask = 0;
            for (int i = 0; i < openings.Length; i++) if (openings[i].Kind == OpeningKind.Ramp) mask |= 1 << i;
            return mask;
        }

        /// <summary>The slots of <paramref name="openings"/> that a door of the vehicle's layout names.</summary>
        private static int LayoutDoors(EntityRepository repo, Entity v, Fdp.Toolkit.Tkb.Domain.OpeningDto[] openings)
        {
            if (Layout(repo, v) is not { } pieces) return 0;
            var doors = pieces.Local.Doors;
            int mask = 0;
            for (int d = 0; d < doors.Count; d++)
                for (int i = 0; i < openings.Length; i++) if (openings[i].Id == doors[d].VehicleOpening) mask |= 1 << i;
            return mask;
        }

        private static System.Numerics.Vector3 InFrame(EntityRepository repo, Entity v, System.Numerics.Vector3 world)
        {
            var tr = repo.GetComponentRO<SimTransform>(v);
            System.Numerics.Quaternion r = tr.Rotation;
            var q = r.LengthSquared() > 1e-12f ? System.Numerics.Quaternion.Normalize(r) : System.Numerics.Quaternion.Identity;
            return System.Numerics.Vector3.Transform(world - tr.Position.AsVector3, System.Numerics.Quaternion.Conjugate(q));
        }

        /// <summary>⭐ CE-3757 — <paramref name="man"/> stands <c>Aboard</c> <paramref name="v"/>, or within <see cref="ReachM"/> of its hull (the layout's box; else the
        /// type's length and width).</summary>
        private static float RampLength(TkbTemplate type)
        {
            float m = 0f;
            foreach (var o in VehicleOpeningsCatalog.Of(type)) if (o.Kind == OpeningKind.Ramp) m = System.MathF.Max(m, o.LengthM);
            return m;
        }

        private static bool Reaches(EntityRepository repo, Entity v, TkbTemplate type, Entity man)
        {
            if (man.IsNull || !repo.IsAlive(man)) return false;
            if (repo.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.Aboard>() && repo.HasComponent<Fdp.Toolkit.Terrain.Aboard>(man)
                && repo.GetComponentRO<Fdp.Toolkit.Terrain.Aboard>(man).Frame.Resolve(repo) == v) return true;
            if (!repo.HasComponent<SimTransform>(man) || !repo.HasComponent<SimTransform>(v)) return false;
            var at = InFrame(repo, v, repo.GetComponentRO<SimTransform>(man).Position.AsVector3);
            System.Numerics.Vector2 min, max;
            if (Layout(repo, v) is { } pieces) { min = new(pieces.Min.X, pieces.Min.Y); max = new(pieces.Max.X, pieces.Max.Y); }
            else if (type.GetDescriptor<Fdp.Toolkit.Tkb.Domain.VehicleParametersDto>() is { } p) { max = new(p.Length * 0.5f, p.Width * 0.5f); min = -max; }
            else return false;
            var here = new System.Numerics.Vector2(at.X, at.Y);
            // ⭐ CE-5123 — a VEHICLE waits for the RAMP clear of its swing: its own half length and the wash farther out than the foot
            float reach = ReachM + RampLength(type);   // ⭐ CE-5132 — a man too waits at the ramp's FOOT: 📐 the Cinderella's lip is 9 m off her hull, and four marines there asked in vain
            if (repo.IsComponentTypeRegistered<global::CarKinem.Core.VehicleParams>() && repo.HasComponent<global::CarKinem.Core.VehicleParams>(man)
                && Fdp.Toolkit.Motion.Locomotions.IsVehicle(repo, man))   // ⛔ never a man (he has VehicleParams too)
                reach += repo.GetComponentRO<global::CarKinem.Core.VehicleParams>(man).Length * 0.5f + RampWaitM;
            return System.Numerics.Vector2.Distance(here, System.Numerics.Vector2.Clamp(here, min, max)) <= reach;
        }

        /// <summary>⭐ CE-3757 — a live man (not seated) stands within <see cref="DoorwayM"/> of the layout doorway of opening <paramref name="o"/>, inside or outside
        /// (generalises <see cref="SomeoneOnRamp"/>). Asked only when a door is about to close.</summary>
        private bool InDoorway(EntityRepository repo, Entity v, Fdp.Toolkit.Tkb.Domain.OpeningDto o)
        {
            if (o.Kind != OpeningKind.Door || Layout(repo, v) is not { } pieces || !repo.HasComponent<SimTransform>(v)
                || !repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>()) return false;
            var local = pieces.Local;
            for (int d = 0; d < local.Doors.Count; d++)
            {
                var door = local.Doors[d];
                if (door.VehicleOpening != o.Id) continue;
                var panel = local.Panels[door.Panel];
                var along = System.Numerics.Vector2.Normalize(panel.B - panel.A) * (panel.Openings[door.Opening].Width * 0.5f);
                var a = door.Center - along; var ab = along * 2f;
                _people ??= repo.Query().With<SimTransform>().With<Fdp.Toolkit.Combat.Components.Health>().Build();
                foreach (var man in _people)
                {
                    if (man == v || !People.IsPersonBody(repo, man) || repo.GetComponentRO<Fdp.Toolkit.Combat.Components.Health>(man).Current <= 0f) continue;
                    if (repo.IsComponentTypeRegistered<IsEmbarkedTag>() && repo.HasComponent<IsEmbarkedTag>(man)) continue;
                    var at = InFrame(repo, v, repo.GetComponentRO<SimTransform>(man).Position.AsVector3);
                    if (MathF.Abs(at.Z - door.SillZ) > 2f) continue;
                    var here = new System.Numerics.Vector2(at.X, at.Y);
                    float t = Math.Clamp(System.Numerics.Vector2.Dot(here - a, ab) / ab.LengthSquared(), 0f, 1f);
                    if (System.Numerics.Vector2.Distance(here, a + ab * t) <= DoorwayM) return true;
                }
            }
            return false;
        }

        [Fdp.Core.WorldDerived("a cached query, rebuilt from the world")]
        private EntityQuery? _people;

        /// <summary>⭐ CE-19028 — has the vehicle a seat for a person (any seat but a weapon / cargo station)? One without may ask for its own openings.</summary>
        private static bool SeatsPeople(EntityRepository repo, Entity v)
        {
            if (!repo.IsComponentTypeRegistered<CarrierSeats>() || !repo.HasComponent<CarrierSeats>(v)) return false;
            ref readonly var seats = ref repo.GetComponentRO<CarrierSeats>(v);
            for (int s = 0; s < seats.SeatCount && s < PassengerBuffer.Capacity; s++) if (seats.Roles[s] != SeatRole.Station) return true;
            return false;
        }

        /// <summary>
        /// ⭐ <c>CE-13308</c> — a man close enough to BOARD (<see cref="Embarkation.BoardingRange"/>) reaches the vehicle's own door or cargo door: 📐 a van's boarding
        /// point is 3.35 m off its hull, beyond <see cref="ReachM"/>, so a loader standing there could not open the ambulance. ⛔ Not a layout's doors (walked through).
        /// </summary>
        private static bool AtBoarding(EntityRepository repo, Entity v, Entity man, Fdp.Toolkit.Tkb.Domain.OpeningDto[] openings, int slot)
        {
            if (openings[slot].Kind is not (OpeningKind.Door or OpeningKind.CargoDoor) || (LayoutDoors(repo, v, openings) & (1 << slot)) != 0
                || man.IsNull || !repo.IsAlive(man) || !repo.HasComponent<SimTransform>(man) || !repo.HasComponent<SimTransform>(v)) return false;
            var d = repo.GetComponentRO<SimTransform>(man).Position.AsVector3 - repo.GetComponentRO<SimTransform>(v).Position.AsVector3;
            float range = Embarkation.BoardingRange(repo, v);
            return d.X * d.X + d.Y * d.Y <= range * range;
        }

        private static int SeatOf(in PassengerBuffer list, Entity man)
        {
            if (man.IsNull) return -1;
            for (int s = 0; s < PassengerBuffer.Capacity; s++) if (list.Passengers[s] == man) return s;
            return -1;
        }
    }
}
