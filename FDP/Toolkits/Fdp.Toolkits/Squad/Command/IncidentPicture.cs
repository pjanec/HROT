using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Squad.Command
{
    /// <summary>⭐ <c>CE-13315</c> (📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §21.5, IR-24) — where an incident stands. It never goes back.</summary>
    public enum IncidentState : byte { None = 0, Called = 1, Dispatched = 2, Assessing = 3, Securing = 4, Working = 5,
        /// <summary>⭐ <c>CE-13432</c> S3 (§21.5a D-5) — every job is done: the units that only hold a place are being sent home.</summary>
        Closing = 6,
        /// <summary>The incident is over: its units are free, its slot is kept <see cref="IncidentPicture.HoldSeconds"/> for a review, then reused.</summary>
        Closed = 7 }

    /// <summary>⭐ <c>CE-13364</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §9) — what the call said it is: it sizes the response.</summary>
    public enum IncidentKind : byte
    {
        /// <summary>An attack, a blast, an unknown danger: the full response (cordon, staging, helicopters).</summary>
        Major = 0,
        /// <summary>A traffic accident: no attacker, so no cordon, nobody waits at the rendezvous, no helicopters; the police close one lane.</summary>
        TrafficAccident = 1,
        /// <summary>⭐ <c>CE-13375</c> — somebody holds a suspect: the police only, no cordon, no helicopter.</summary>
        Arrest = 2,
        /// <summary>⭐ <c>CE-13381</c> — a man with a gun, gone or still there: the police only, and they search for him.</summary>
        ArmedMan = 3,
        /// <summary>⭐ <c>CE-13378</c> — a street fight: small; its officer breaks it up. Appended.</summary>
        Disturbance = 4,
        /// <summary>⭐ <c>CE-13379</c> — an animal that attacks people: small; its officer deals with it. Appended.</summary>
        DangerousAnimal = 5,
        /// <summary>⭐ <c>CE-13396</c> — a theft: small; the police look for the man by his description. Appended.</summary>
        Theft = 6,
        /// <summary>⭐ <c>CE-16046</c> — somebody lies hurt and nobody knows why: small; the ambulance goes straight to him. Appended.</summary>
        ManDown = 7,
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13315</c> (§21.5) — the dispatch HQ's picture of ONE incident it answers: the FOLD of an emergency request writes the point and the counts
    /// (<see cref="IncidentPictureOps.FoldRequest"/>), the HQ's own brain the state and the leads. ⭐ <c>CE-13432</c> (Urban Incident Response §21.5a D-1) — a SLOT of
    /// the HQ's <see cref="IncidentBook"/>, no component of its own.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct IncidentPicture
    {
        /// <summary>The incident's number, from <see cref="IncidentBook.NextId"/>; the first is 1.</summary>
        public ushort Id;
        public IncidentState State;
        public SimInstant StateSince, CalledAt;
        public Vector3 Point;
        /// <summary>The HIGHEST counts any Casevac request reported (callers re-report the same casualties).</summary>
        public byte Casualties, Wia, Kia;
        /// <summary>The service of the group that leads, meaningful when <see cref="HasLead"/> is 1.</summary>
        public EmergencyService LeadService;
        public byte HasLead;
        /// <summary>Network ids of the leading GROUP and of each service's scene commander (0 = none).</summary>
        public int LeadNetId, PoliceLeadNetId, FireLeadNetId, AmbulanceLeadNetId;
        /// <summary>1 once the police lead reported its cordon up (<see cref="ProgressKind.ObjectiveSecure"/>).</summary>
        public byte Secure;
        /// <summary>The HQ's merge distance (m), copied from its SOP params by its brain; 0 ⇒ <see cref="IncidentPictureOps.DefaultMergeMetres"/>.</summary>
        public float MergeMetres;
        /// <summary>⭐ slice C (§21.6) — the scene plan's places, answered by the EQS once (or the incident point when it gave none): the rendezvous and a
        /// stand per service, each with its "known" flag.</summary>
        public Vector3 Rvp, PoliceStand, AmbulanceStand;
        public byte HasRvp, HasPoliceStand, HasAmbulanceStand;
        /// <summary>When the places were first asked (sim s); 0 = not yet.</summary>
        public SimInstant SceneAskedAt;
        /// <summary>1 once the ambulances waiting at the rendezvous were called in.</summary>
        public byte AmbulancesCalledIn;
        /// <summary>⭐ <c>CE-13315</c> slice C — how many times an empty rendezvous answer was asked again with a smaller ring (<c>IncidentScene</c>).</summary>
        public byte RvpTries;
        /// <summary>⭐ <c>CE-13356</c> (SD-12) — 1 once a responder on scene has reported the incident's fire to the HQ (a FireService request, once).</summary>
        public byte FireReported;
        /// <summary>⭐ <c>CE-13364</c> — what the call said it is.</summary>
        public IncidentKind Kind;
        /// <summary>⭐ <c>CE-13364</c> — the accident's stands were taken from the wrecks: which way their lane runs (unit vector) and where its rear and front ends are.</summary>
        public Vector2 LaneWay;
        public Vector3 WreckRear, WreckFront;
        /// <summary>⭐ <c>CE-13360</c> (§3.1, IR-14) — the scene plan's CASUALTY CLEARING STATION (<c>FindCasualtyClearingStation</c>), where the police carry the
        /// urgent cases and the walking wounded go; <see cref="CcsPublished"/> 1 once it stands on the map as a <c>CCS</c> Point marker.</summary>
        public System.Numerics.Vector3 Ccs;
        public byte HasCcs, CcsPublished;
        /// <summary>⭐⭐ <c>CE-13370</c> (§21.6g) — every place the scene plan gave, and which vehicle holds it: the waiting places round <see cref="Rvp"/> and the stands
        /// (<see cref="PoliceStand"/> and <see cref="AmbulanceStand"/> first). One vehicle, one place, for the whole incident.</summary>
        public IncidentPlaces Waiting, Stands;
        /// <summary>⭐ <c>CE-13371</c> — since when the holder of each of <see cref="Stands"/> stands near it with no move of its own; zero = it does not.</summary>
        public IncidentPlaceTimes StoppedSince;
        /// <summary>⭐ <c>CE-13381</c> — whom an <see cref="IncidentKind.ArmedMan"/> call is about: his network id, 0 = nobody could say.</summary>
        public int SuspectNetId;
        /// <summary>⭐ <c>CE-13391</c> — 1 once a caller said shots are fired: nobody goes in to work before the armed response team has the scene (<c>IncidentMachine</c>).</summary>
        public byte ShotsFired;
        /// <summary>⭐ <c>CE-13391</c> — 1 once the police cars sent before the shots were ordered back from their stands.</summary>
        public byte PulledBack;
        /// <summary>⭐ <c>CE-16046</c> — 1 once a small incident turned out to be a blast: the scene is planned again round it (<see cref="IncidentPictureOps.Raise"/>) · 2 once the vehicles
        /// already on their way were sent to the new places.</summary>
        public byte Raised;
        /// <summary>⭐ <c>CE-13432</c> (§21.5a D-4) — orders and station launches made for THIS incident: the first moves it Called → Dispatched.</summary>
        public ushort Dispatches;
        /// <summary>⭐ <c>CE-13315</c> — when a station of the service was last ordered to launch (asked once per <c>LaunchRetrySeconds</c>).</summary>
        public SimInstant AmbulanceLaunchedAt, PoliceLaunchedAt;
        /// <summary>⭐ <c>CE-13356</c> — when a fire station was last ordered to launch an engine (the same retry as the ambulance's and the police's).</summary>
        public SimInstant FireLaunchedAt;
        /// <summary>⭐ <c>CE-13391</c> — when a police station was last ordered to launch its armed response vehicle.</summary>
        public SimInstant ArmedLaunchedAt;
        /// <summary>⭐ <c>CE-13357</c> (PD-1 / PD-2) — the incident's watching helicopters: 1 once each is ordered over it; when its station was last asked to launch one.</summary>
        public byte PoliceHeliSent, NewsHeliSent;
        public SimInstant PoliceHeliLaunchedAt, NewsHeliLaunchedAt;
        /// <summary>⭐ <c>CE-13465</c> (Everyday Calls §17.3c) — 1 once the officer reported a LARGE dangerous animal; 1 once the marksman's helicopter was sent for it; when its station was last asked to launch it.</summary>
        public byte LargeAnimal, MarksmanSent;
        public SimInstant MarksmanLaunchedAt;
        /// <summary>⭐ <c>CE-13434</c> — 1 while an ambulance waits for a stand to come free: no stand was left when it was sent or called in.</summary>
        public byte AmbulancesWaiting;

        /// <summary>Units one incident can hold: twice the HQ's roster, for the ids of units that have left it stay. ⚠ 8 was too few: 📐 <c>lc-showcase-square</c> sends more, and the
        /// ambulance that fell off the table was never called in.</summary>
        public const int MaxUnits = 2 * Fdp.Core.CommandHierarchy.UnitRoster.Capacity;
        /// <summary>⭐⭐ <c>CE-13432</c> (§21.5a D-3) — the network ids of the VEHICLES the HQ ordered for this incident (the identity <see cref="Stands"/> holds), and per unit
        /// which once-per-incident orders it was given. A unit of an open slot is busy for every other slot.</summary>
        public IncidentUnits Units;
        public IncidentUnitOrders UnitOrders;
        public byte UnitCount;

        /// <summary>⭐ <c>CE-13432</c> S3 — when the HQ last gave an order for this incident (an order takes a moment to land), and when it closed.</summary>
        public SimInstant LastOrderAt, ClosedAt;
        /// <summary>A closed incident's slot is reused this long (s) after <see cref="ClosedAt"/>.</summary>
        public const double HoldSeconds = 60d;
        /// <summary>⭐ <c>CE-13465</c> — one where an ANIMAL was shot is kept longer (s): people who ran from it phone the shots in when they have calmed down. 📐 <c>s6-buffalo</c>: 64 s after it was over; forgotten by then,
        /// the shots were a new, major incident, and its police car was sent to cordon the street off. ⭐ A full book still takes the oldest closed one.</summary>
        public const double AnimalHoldSeconds = 300d;
        /// <summary>How long this closed incident is kept (s).</summary>
        public readonly double KeptSeconds => Kind == IncidentKind.DangerousAnimal ? AnimalHoldSeconds : HoldSeconds;
        /// <summary>Men an incident can record.</summary>
        public const int MaxCrew = MaxUnits;
        /// <summary>⭐ <c>CE-13432</c> S3 — the men the HQ sent out of a unit's vehicle (officers, medics, a cordon's crew) and, per man, that unit: closing waits for their job
        /// and brings them back.</summary>
        public IncidentCrew Crew;
        /// <summary>⭐ <c>CE-13491</c> — the car an <see cref="IncidentKind.Theft"/> call is about (its network id): the one the man sat in when it was phoned in; 0 = none. APPENDED.</summary>
        public int StolenCarNetId;
        public IncidentUnits CrewUnit;
        public byte CrewCount;

        /// <summary>⭐⭐ <c>CE-13499</c> (📄 docs/designs/city-life/DESIGN_Dispatch_Radio.md §3) — the radio: who called it in (his network id; 0 = unknown), and 1 once the HQ said so.</summary>
        public int CallerNetId;
        public byte CallSaid;
        /// <summary>What a unit of the HQ's own asked more of (<see cref="RadioHelp"/>), what of it was said, and who asked (ambulance · fire · police).</summary>
        public RadioHelp HelpAsked, HelpSaid;
        public int AmbulanceAskedBy, FireAskedBy, PoliceAskedBy;
        /// <summary>Per unit of <see cref="Units"/>: what happened and what of it was said (<see cref="RadioSaid"/>), and its callsign's number (0 = none yet).</summary>
        public IncidentUnitOrders UnitRadio, UnitNumber;

        /// <summary>Records <paramref name="man"/> as out of <paramref name="unit"/> for this incident (once; a full table keeps no more).</summary>
        public void Sent(Entity man, int unit)
        {
            for (int i = 0; i < CrewCount; i++) if (Crew[i] == man) { CrewUnit[i] = unit; return; }
            if (CrewCount >= MaxCrew) return;
            Crew[CrewCount] = man;
            CrewUnit[CrewCount] = unit;
            CrewCount++;
        }

        private readonly int IndexOfUnit(int unit)
        {
            if (unit == 0) return -1;
            for (int i = 0; i < UnitCount; i++) if (Units[i] == unit) return i;
            return -1;
        }

        /// <summary><paramref name="unit"/> was ordered for this incident.</summary>
        public readonly bool Holds(int unit) => IndexOfUnit(unit) >= 0;

        /// <summary><paramref name="unit"/> was given <paramref name="what"/> for this incident.</summary>
        public readonly bool Ordered(int unit, IncidentOrders what) => IndexOfUnit(unit) is >= 0 and var i && (UnitOrders[i] & (byte)what) != 0;

        /// <summary><paramref name="unit"/> is ordered for this incident (kept once; a full table keeps no more).</summary>
        public void Give(int unit, IncidentOrders what = default)
        {
            int i = IndexOfUnit(unit);
            if (i < 0)
            {
                if (unit == 0 || UnitCount >= MaxUnits) return;
                i = UnitCount++;
                Units[i] = unit;
                UnitOrders[i] = 0;
            }
            UnitOrders[i] |= (byte)what;
        }
    }

    /// <summary>⭐ <c>CE-13432</c> — the orders an incident gives a unit ONCE.</summary>
    [Flags]
    public enum IncidentOrders : byte { GaveCordon = 1, GaveLaneClosure = 2, GaveArmedResponse = 4, GaveArrest = 8, GaveMedics = 16, GaveHome = 32, GaveFollow = 64 }   // ⚠ the DDS code generator puts every enum here in one scope: names unique

    /// <summary>⭐ <c>CE-13499</c> — a unit on the radio: what it did, and what of it has been said. What is not said yet IS the queue.</summary>
    [Flags]
    public enum RadioSaid : byte { SaidDispatch = 1, SaidAck = 2, CameOnScene = 4, SaidOnScene = 8, WentAway = 16, SaidClear = 32 }

    /// <summary>⭐ <c>CE-13499</c> — what a unit on scene asked the HQ for.</summary>
    [Flags]
    public enum RadioHelp : byte { NoHelp = 0, AskedAmbulance = 1, AskedFire = 2, AskedPolice = 4 }

    [System.Runtime.CompilerServices.InlineArray(IncidentPicture.MaxCrew)]
    public struct IncidentCrew { private Entity _0; }

    [System.Runtime.CompilerServices.InlineArray(IncidentPicture.MaxUnits)]
    public struct IncidentUnits { private int _0; }

    [System.Runtime.CompilerServices.InlineArray(IncidentPicture.MaxUnits)]
    public struct IncidentUnitOrders { private byte _0; }

    /// <summary>The slots of <see cref="IncidentBook"/>.</summary>
    [System.Runtime.CompilerServices.InlineArray(IncidentBook.Capacity)]
    public struct IncidentSlots { private IncidentPicture _element; }

    /// <summary>
    /// ⭐⭐ <c>CE-13432</c> (📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md, Urban Incident Response §21.5a D-1) — the dispatch HQ's incidents, on the HQ's
    /// own entity: a slot is open when its <see cref="IncidentPicture.State"/> is not <see cref="IncidentState.None"/>. Brain-local, never saved.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.IncidentPicture)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct IncidentBook
    {
        /// <summary>Incidents an HQ holds at once.</summary>
        public const int Capacity = 8;
        public IncidentSlots Slots;
        /// <summary>The number of the incident opened last.</summary>
        public ushort NextId;
        /// <summary>⭐ <c>CE-13499</c> (DR-7) — the HQ's one radio channel is free again then (sim s).</summary>
        public SimInstant RadioFreeAt;

        /// <summary>⭐ <c>CE-13432</c> (D-3) — <paramref name="unit"/> belongs to an incident other than <paramref name="slot"/> (−1: to any) that is not over: a closed one holds nobody.</summary>
        public readonly bool HeldElsewhere(int slot, int unit)
        {
            for (int i = 0; i < Capacity; i++)
                if (i != slot && Slots[i].State is not (IncidentState.None or IncidentState.Closed) && Slots[i].Holds(unit)) return true;
            return false;
        }

        /// <summary>⭐ <c>CE-13432</c> S3 — <paramref name="unit"/> was sent home by an incident that is over and no other has taken it: still on its way, it is free for the next call.</summary>
        public readonly bool GoingHome(int unit)
        {
            if (HeldElsewhere(-1, unit)) return false;
            for (int i = 0; i < Capacity; i++)
                if (Slots[i].State == IncidentState.Closed && Slots[i].Ordered(unit, IncidentOrders.GaveHome)) return true;
            return false;
        }
    }

    [System.Runtime.CompilerServices.InlineArray(IncidentPlaces.Max)]
    public struct IncidentPlacePoints { private Vector3 _0; }
    [System.Runtime.CompilerServices.InlineArray(IncidentPlaces.Max)]
    public struct IncidentPlaceHolders { private int _0; }
    [System.Runtime.CompilerServices.InlineArray(IncidentPlaces.Max)]
    public struct IncidentPlaceServices { private byte _0; }

    [System.Runtime.CompilerServices.InlineArray(IncidentPlaces.Max)]
    public struct IncidentPlaceTimes { private SimInstant _0; }

    /// <summary>
    /// ⭐⭐ <c>CE-13370</c> (📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §21.6g) — a fixed table of places: where each is, which service it is kept for
    /// (<see cref="Any"/> = anyone) and the network id of the vehicle that holds it (0 = free). 📐 Before, every vehicle of a service was sent to ONE point: two ambulances waited
    /// 0.9 m apart and the second police car drove onto the first.
    /// </summary>
    public struct IncidentPlaces
    {
        public const int Max = 8;
        /// <summary>A place kept for no service in particular.</summary>
        public const byte Any = 0;
        public IncidentPlacePoints At;
        public IncidentPlaceHolders Holder;
        public IncidentPlaceServices For;
        public byte Count;

        /// <summary>The value of <see cref="For"/> for a service.</summary>
        public static byte Of(EmergencyService service) => (byte)((byte)service + 1);

        /// <summary>One more place, unless the table is full or it is nearer than <paramref name="apart"/> (m) to one already there.</summary>
        public bool Add(Vector3 at, byte forService, float apart)
        {
            if (Count >= Max) return false;
            for (int i = 0; i < Count; i++)
                if (Vector2.Distance(new Vector2(At[i].X, At[i].Y), new Vector2(at.X, at.Y)) < apart) return false;
            At[Count] = at; For[Count] = forService; Holder[Count] = 0;
            Count++;
            return true;
        }

        /// <summary>The place <paramref name="vehicle"/> holds, or −1.</summary>
        public readonly int HeldBy(int vehicle)
        {
            if (vehicle == 0) return -1;
            for (int i = 0; i < Count; i++) if (Holder[i] == vehicle) return i;
            return -1;
        }

        /// <summary>The place <paramref name="vehicle"/> holds; else it takes the first free one kept for its service, else the first free one kept for nobody; −1 when none is free.</summary>
        public int Take(int vehicle, EmergencyService service)
        {
            int held = HeldBy(vehicle);
            if (held >= 0 || vehicle == 0) return held;
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < Count; i++)
                    if (Holder[i] == 0 && For[i] == (pass == 0 ? Of(service) : Any)) { Holder[i] = vehicle; return i; }
            return -1;
        }

        /// <summary>⭐ <c>CE-13391</c> — <paramref name="vehicle"/> takes the free place at least <paramref name="atLeast"/> (m) from <paramref name="from"/> that is nearest to where it comes from
        /// (<paramref name="home"/>), on this side of it: it never drives past the danger to park (it gives up a place too near that it holds); −1 when there is none.</summary>
        public int TakeThisSide(int vehicle, Vector3 from, float atLeast, Vector3 home)
        {
            if (vehicle == 0) return -1;
            int held = HeldBy(vehicle), best = -1;
            if (held >= 0 && Off(held, from) >= atLeast) return held;
            float near = Vector2.Distance(new Vector2(home.X, home.Y), new Vector2(from.X, from.Y));
            for (int i = 0; i < Count; i++)
                if (Holder[i] == 0 && Off(i, from) >= atLeast && Off(i, home) < near) { near = Off(i, home); best = i; }
            if (best < 0) return -1;
            if (held >= 0) Holder[held] = 0;
            Holder[best] = vehicle;
            return best;
        }

        /// <summary>⭐ <c>CE-13434</c> — is a place free that a vehicle of <paramref name="service"/> may take?</summary>
        public readonly bool HasFree(EmergencyService service)
        {
            for (int i = 0; i < Count; i++) if (Holder[i] == 0 && (For[i] == Of(service) || For[i] == Any)) return true;
            return false;
        }

        /// <summary>⭐ <c>CE-13391</c> — <paramref name="vehicle"/> gives up the place it holds.</summary>
        public void Release(int vehicle) { if (HeldBy(vehicle) is >= 0 and var i) Holder[i] = 0; }

        private readonly float Off(int i, Vector3 from) => Vector2.Distance(new Vector2(At[i].X, At[i].Y), new Vector2(from.X, from.Y));
    }

    /// <summary>⭐ <c>CE-13315</c> — how a request report lands in the incident picture.</summary>
    public static class IncidentPictureOps
    {
        /// <summary>A request farther than this from the incident's point does not move it (m).</summary>
        public const float DefaultMergeMetres = 300f;

        /// <summary>⭐ <c>CE-13432</c> (§21.5a D-2) — a call that asks for help at an incident whatever it is: it joins an open incident there of any kind
        /// (a man lying hurt is a casualty call too, CE-16044: no second ambulance for the same scene).</summary>
        public static bool IsServiceCall(RequestKind call)
            => call is RequestKind.Casevac or RequestKind.FireService or RequestKind.Police or RequestKind.ShotsFired or RequestKind.ArmedResponse or RequestKind.ManDown;

        /// <summary>
        /// ⭐⭐ <c>CE-13432</c> (§21.5a D-2) — the ONE answer to "which incident is this call about": the nearest open slot within its merge distance whose kind
        /// is compatible (the same kind, or <see cref="IsServiceCall"/>); else the first free slot (the call opens it); a full book ⇒ the oldest closed one, else the nearest open slot.
        /// ⭐ S3 — an incident that is closing or closed is never joined.
        /// </summary>
        public static int SlotFor(in IncidentBook book, Vector3 at, RequestKind call)
        {
            int best = -1, free = -1, closed = -1;
            float bestM = float.MaxValue;
            for (int i = 0; i < IncidentBook.Capacity; i++)
            {
                ref readonly var p = ref book.Slots[i];
                if (p.State == IncidentState.None) { if (free < 0) free = i; continue; }
                if (p.State == IncidentState.Closed && (closed < 0 || p.ClosedAt < book.Slots[closed].ClosedAt)) closed = i;
                if (!IsLive(p.State)) continue;
                float d = Vector2.Distance(new Vector2(p.Point.X, p.Point.Y), new Vector2(at.X, at.Y));
                float merge = p.MergeMetres > 0f ? p.MergeMetres : DefaultMergeMetres;
                if (d <= merge && d < bestM && (IsServiceCall(call) || p.Kind == KindOf(call))) { bestM = d; best = i; }
            }
            if (best >= 0) return best;
            if (free >= 0) return free;
            if (closed >= 0) return closed;
            int near = NearestOpen(in book, at);
            return near >= 0 ? near : 0;   // ⛔ a call is never dropped: a book of closing incidents only takes it into one of them
        }

        /// <summary>⭐ <c>CE-13432</c> S3 — an incident calls join and orders are given for: opened and not yet closing.</summary>
        public static bool IsLive(IncidentState state) => state is >= IncidentState.Called and <= IncidentState.Working;

        /// <summary>The live slot whose point is nearest <paramref name="at"/>, or −1.</summary>
        public static int NearestOpen(in IncidentBook book, Vector3 at)
        {
            int best = -1;
            float bestM = float.MaxValue;
            for (int i = 0; i < IncidentBook.Capacity; i++)
            {
                ref readonly var p = ref book.Slots[i];
                if (!IsLive(p.State)) continue;
                float d = Vector2.Distance(new Vector2(p.Point.X, p.Point.Y), new Vector2(at.X, at.Y));
                if (d < bestM) { bestM = d; best = i; }
            }
            return best;
        }

        /// <summary>
        /// A Casevac / Police / FireService / accident / held-suspect request that landed at <paramref name="toUnit"/>: it joins the incident <see cref="SlotFor"/>
        /// names, opening it when that slot is free (Called, at the point); a joining call within the merge distance moves the point to it; Casevac counts keep the
        /// highest of each. Any other request is ignored. Serial code only (the staff's inbox): it adds the component with its values.
        /// </summary>
        public static void FoldRequest(EntityRepository repo, Entity toUnit, in CommandReport r, SimInstant now, Entity subject = default, Entity from = default)
        {
            var kind = (RequestKind)r.Subtype;
            if (kind == RequestKind.ShotsFired && AreItsOwnShots(repo, toUnit, r.At)) return;   // ⭐ CE-13379
            if (kind is not (RequestKind.Casevac or RequestKind.Police or RequestKind.FireService or RequestKind.TrafficAccident
                or RequestKind.SuspectHeld or RequestKind.ArmedMan or RequestKind.Disturbance or RequestKind.ShotsFired or RequestKind.DangerousAnimal or RequestKind.LargeAnimal or RequestKind.Theft or RequestKind.ManDown)) return;
            int suspect = (kind is RequestKind.ArmedMan or RequestKind.Theft) && !subject.IsNull ? CommandPictureOps.NetIdOf(repo, subject) : 0;
            int stolen = kind == RequestKind.Theft ? CarOf(repo, subject) : 0;   // ⭐ CE-13491
            if (!repo.IsComponentTypeRegistered<IncidentBook>()) return;
            if (!repo.HasComponent<IncidentBook>(toUnit))
            {
                var book = new IncidentBook();
                book.Slots[0] = Opened(kind, in r, now, suspect);
                book.Slots[0].StolenCarNetId = stolen;
                book.Slots[0].Id = ++book.NextId;
                book.Slots[0].CallerNetId = from.IsNull || !repo.IsAlive(from) ? 0 : CommandPictureOps.NetIdOf(repo, from);   // ⭐ CE-13499
                repo.AddComponent(toUnit, book);
                return;
            }
            ref var held = ref repo.GetComponentRW<IncidentBook>(toUnit);
            int slot = SlotFor(in held, r.At, kind);
            ref var p = ref held.Slots[slot];
            if (p.State is IncidentState.None or IncidentState.Closed)
            {
                p = Opened(kind, in r, now, suspect);
                p.StolenCarNetId = stolen;
                p.Id = ++held.NextId;
                p.CallerNetId = from.IsNull || !repo.IsAlive(from) ? 0 : CommandPictureOps.NetIdOf(repo, from);   // ⭐ CE-13499
                return;
            }
            DispatchRadio.NoteAsked(repo, toUnit, ref p, kind, from);   // ⭐ CE-13499 — one of its own asks for more
            float merge = p.MergeMetres > 0f ? p.MergeMetres : DefaultMergeMetres;
            if (Vector2.Distance(new Vector2(p.Point.X, p.Point.Y), new Vector2(r.At.X, r.At.Y)) <= merge) p.Point = r.At;
            if (p.SuspectNetId == 0) p.SuspectNetId = suspect;
            if (p.StolenCarNetId == 0) p.StolenCarNetId = stolen;
            // ⭐⭐ CE-16046 — the man down turns out to lie at a BLAST (a plain Police call is "an explosion"): it is a major incident after all, nobody works at it until it is secured.
            //   📐 ir-incident-medics: a bystander who only SAW a victim phoned first, the bombing stayed small and the medics walked in before the police had it
            if (kind == RequestKind.Police && p.Kind == IncidentKind.ManDown && Vector2.Distance(new Vector2(p.Point.X, p.Point.Y), new Vector2(r.At.X, r.At.Y)) <= merge)
                Raise(ref p, now);
            if (kind == RequestKind.ShotsFired)    // ⭐ CE-13391 — a man with a gun, a fight: it grew, and nobody works at it until it is secured again
            {
                if (p.ShotsFired == 0 && p.State >= IncidentState.Assessing) { p.State = IncidentState.Assessing; p.StateSince = now; p.Secure = 0; }
                p.ShotsFired = 1; p.Kind = IncidentKind.Major;
            }
            if (kind == RequestKind.LargeAnimal) p.LargeAnimal = 1;   // ⭐ CE-13465
            Count(ref p, kind, in r);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-16046</c> — the small incident is a MAJOR one. Its places were planned round the one man its caller saw and its ambulance was sent straight to him, so the scene is planned again round
        /// the blast, and whoever is on the way is sent to the new places (<c>IncidentScene.SendAgain</c>). 📐 Without it: a paramedic within 40 m of the bomb 66 s in, before the police had it
        /// (<c>ir-incident-medics</c>), and the police car at a stand of the old plan, 22 m off (<c>ir-incident-helicopters</c>).
        /// </summary>
        private static void Raise(ref IncidentPicture p, SimInstant now)
        {
            p.Kind = IncidentKind.Major;
            if (p.State >= IncidentState.Assessing) { p.State = IncidentState.Assessing; p.StateSince = now; }
            p.Secure = 0;
            p.HasRvp = p.HasPoliceStand = p.HasAmbulanceStand = p.HasCcs = p.RvpTries = p.AmbulancesCalledIn = p.AmbulancesWaiting = 0;
            p.SceneAskedAt = SimInstant.Zero;
            p.Waiting = p.Stands = default;
            p.StoppedSince = default;
            p.Raised = 1;
        }

        /// <summary>
        /// ⭐ <c>CE-13364</c> — a <see cref="RequestKind.TrafficAccident"/> call is answered by the requests that exist: which ones it still ASKS for. Called BEFORE
        /// <see cref="FoldRequest"/>: the first call asks for the police and, with hurt people, an ambulance; a later caller of the SAME accident adds only the
        /// ambulance nobody asked for yet — five callers never bring five cars.
        /// </summary>
        public static void Split(EntityRepository repo, Entity toUnit, in CommandReport r, out bool police, out bool casevac)
        {
            bool manDown = (RequestKind)r.Subtype == RequestKind.ManDown;   // ⭐ CE-16046 — an ambulance, and a patrol that is near (the HQ launches none for it); a later caller adds an ambulance only when he reports more hurt
            police = true; casevac = r.Wia > 0;
            if (!HasBook(repo, toUnit)) return;
            ref readonly var book = ref repo.GetComponentRO<IncidentBook>(toUnit);
            ref readonly var p = ref book.Slots[SlotFor(in book, r.At, (RequestKind)r.Subtype)];
            if (!IsLive(p.State))   // it opens a new incident
            {
                // ⭐ CE-13432 S3 — unless they are the officer's own shots at an animal incident that is over: nobody is asked for
                if ((RequestKind)r.Subtype == RequestKind.ShotsFired && AreItsOwnShots(repo, toUnit, r.At)) police = false;
                return;
            }
            float merge = p.MergeMetres > 0f ? p.MergeMetres : DefaultMergeMetres;
            if (Vector2.Distance(new Vector2(p.Point.X, p.Point.Y), new Vector2(r.At.X, r.At.Y)) > merge) return;
            police = false;
            casevac &= manDown ? r.Wia > p.Wia : p.Wia == 0 && p.Casualties == 0;
        }

        /// <summary>⭐ <c>CE-13391</c> — does this <see cref="RequestKind.ShotsFired"/> call still ask for the armed response team: the first one does. Called BEFORE <see cref="FoldRequest"/>.</summary>
        public static bool FirstShots(EntityRepository repo, Entity toUnit, Vector3 at)
        {
            if (AreItsOwnShots(repo, toUnit, at)) return false;
            if (!HasBook(repo, toUnit)) return true;
            ref readonly var book = ref repo.GetComponentRO<IncidentBook>(toUnit);
            ref readonly var p = ref book.Slots[SlotFor(in book, at, RequestKind.ShotsFired)];
            return !IsLive(p.State) || p.ShotsFired == 0;   // a new incident has none
        }

        /// <summary>⭐⭐ <c>CE-13379</c> — "they are shooting", heard where the HQ's own officer is dealing with a dangerous animal: it is he who shoots, and the call changes nothing.
        /// 📐 <c>s6-buffalo</c>: a man in a shop called the officer's shots in 30 s later; the incident became a MAJOR one and his car was sent off without him.</summary>
        public static bool AreItsOwnShots(EntityRepository repo, Entity toUnit, Vector3 at)
        {
            if (!HasBook(repo, toUnit)) return false;
            ref readonly var book = ref repo.GetComponentRO<IncidentBook>(toUnit);
            int joins = SlotFor(in book, at, RequestKind.ShotsFired);
            if (IsLive(book.Slots[joins].State)) return DealsWithAnAnimal(in book.Slots[joins], at);
            // ⭐ CE-13432 S3 — they can be phoned in after it is over: 📐 s6-dog-attack, a call 50 s after the officer fired, his incident closed, brought a second car
            for (int i = 0; i < IncidentBook.Capacity; i++)
                if (DealsWithAnAnimal(in book.Slots[i], at)) return true;
            return false;
        }

        /// <summary>The HQ's officer is, or was, at work on a dangerous animal there.</summary>
        private static bool DealsWithAnAnimal(in IncidentPicture p, Vector3 at)
            => p.State >= IncidentState.Working && p.Kind == IncidentKind.DangerousAnimal
               && Vector2.Distance(new Vector2(p.Point.X, p.Point.Y), new Vector2(at.X, at.Y)) <= (p.MergeMetres > 0f ? p.MergeMetres : DefaultMergeMetres);

        /// <summary>The network id of the vehicle <paramref name="man"/> sits in, or 0.</summary>
        private static int CarOf(EntityRepository repo, Entity man)
            => !man.IsNull && repo.IsAlive(man) && repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>() && repo.HasComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(man)
               && repo.GetComponentRO<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(man).VehicleEntity is var car && !car.IsNull && repo.IsAlive(car) ? CommandPictureOps.NetIdOf(repo, car) : 0;

        private static bool HasBook(EntityRepository repo, Entity unit)
            => repo.IsComponentTypeRegistered<IncidentBook>() && repo.HasComponent<IncidentBook>(unit);

        private static IncidentPicture Opened(RequestKind kind, in CommandReport r, SimInstant now, int suspect)
        {
            var fresh = new IncidentPicture { State = IncidentState.Called, StateSince = now, CalledAt = now, Point = r.At,
                Kind = KindOf(kind), SuspectNetId = suspect,
                ShotsFired = kind == RequestKind.ShotsFired ? (byte)1 : (byte)0, LargeAnimal = kind == RequestKind.LargeAnimal ? (byte)1 : (byte)0 };
            Count(ref fresh, kind, in r);
            return fresh;
        }

        private static IncidentKind KindOf(RequestKind call) => call switch
        {
            RequestKind.TrafficAccident => IncidentKind.TrafficAccident,
            RequestKind.SuspectHeld => IncidentKind.Arrest,
            RequestKind.ArmedMan => IncidentKind.ArmedMan,
            RequestKind.Disturbance => IncidentKind.Disturbance,
            RequestKind.DangerousAnimal or RequestKind.LargeAnimal => IncidentKind.DangerousAnimal,
            RequestKind.ManDown => IncidentKind.ManDown,
            RequestKind.Theft => IncidentKind.Theft,
            _ => IncidentKind.Major,
        };

        /// <summary>⭐ <c>CE-13375</c> — a SMALL incident (no attacker): straight to the stands, nothing to secure before work, nobody watching from the air.</summary>
        public static bool IsSmall(IncidentKind kind) => kind is IncidentKind.TrafficAccident or IncidentKind.Arrest or IncidentKind.ArmedMan or IncidentKind.Disturbance or IncidentKind.DangerousAnimal or IncidentKind.Theft or IncidentKind.ManDown;

        /// <summary>⭐ <c>CE-13375</c> / <c>CE-13378</c> / <c>CE-13381</c> — the police car comes for its OFFICER's job (an arrest, a man with a gun to find, a fight):
        /// it waits for him and drives home once he is back. ⭐ One predicate for all three (merged at the coordinator, `2026-12-31` — aero's <c>TakesAMan</c> and drone's
        /// <c>OfficersJob</c> were the same rule).</summary>
        public static bool OfficersJob(IncidentKind kind) => kind is IncidentKind.Arrest or IncidentKind.ArmedMan or IncidentKind.Disturbance or IncidentKind.DangerousAnimal or IncidentKind.Theft;

        private static void Count(ref IncidentPicture p, RequestKind kind, in CommandReport r)
        {
            if (kind is not (RequestKind.Casevac or RequestKind.TrafficAccident or RequestKind.ManDown)) return;
            p.Casualties = Math.Max(p.Casualties, r.Count);
            p.Wia = Math.Max(p.Wia, r.Wia);
            p.Kia = Math.Max(p.Kia, r.Kia);
        }
    }
}
