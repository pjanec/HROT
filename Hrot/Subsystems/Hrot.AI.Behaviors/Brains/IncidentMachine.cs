using System.Numerics;
using Fdp.Core;
using Hrot.Map.Definitions.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior;
using Fdp.Core.CommandHierarchy;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Squad.Command;
using Fdp.Toolkit.Tkb.Domain;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-13315</c> (📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §21.5, IR-24 / IR-41) — the HQ's incident machine: Called →
    /// Dispatched → Assessing → Securing → Working, one step per tick, never back. "On scene" is the HQ's own knowledge of where its vehicles are (a roster
    /// group's vehicle within <c>OnSceneM</c> of the point). The first group on scene leads, then the police; each service's first group on scene is its
    /// scene commander, replaced by the next one on scene when it is destroyed or leaves the roster. Writes only the slot of the HQ's own <see cref="IncidentBook"/> it is given.
    /// </summary>
    public static class IncidentMachine
    {
        public static void Advance(in SupportCommandParams p, ref IncidentBook book, int slot, Entity self, EntityRepository world, SimInstant now)
        {
            ref var picture = ref book.Slots[slot];
            picture.MergeMetres = p.IncidentMergeM;

            if (picture.State == IncidentState.Called)
            {
                if (picture.Dispatches > 0) Enter(ref picture, IncidentState.Dispatched, now);
                return;
            }

            Leads(ref book, slot, self, world, p.OnSceneM);
            switch (picture.State)
            {
                case IncidentState.Dispatched:
                    if (picture.HasLead != 0) Enter(ref picture, IncidentState.Assessing, now);
                    // ⭐ slice C — with no police at all nobody may ever be on scene (the others wait at the rendezvous until Working): work starts anyway
                    else if (now - picture.StateSince >= NoPoliceWait(in p) && !PoliceExpected(in p, in book, slot, self, world, now))
                        Enter(ref picture, IncidentState.Working, now);
                    break;
                // ⭐ CE-13364 (Everyday Calls §9) — an accident has no attacker: work starts with the first service on scene, nothing has to be secured
                case IncidentState.Assessing when IncidentPictureOps.IsSmall(picture.Kind):
                    Enter(ref picture, IncidentState.Working, now);
                    break;
                case IncidentState.Assessing:
                    if (picture.PoliceLeadNetId != 0) Enter(ref picture, IncidentState.Securing, now);
                    else if (now - picture.StateSince >= NoPoliceWait(in p))
                        Enter(ref picture, IncidentState.Working, now);
                    break;
                case IncidentState.Securing when picture.ShotsFired != 0:   // ⭐⭐ CE-13391 — nobody goes in to work while they shoot: the armed team has to have the scene (or nobody comes for too long)
                    if (ArmedTeamHasIt(in book, slot, self, world)) { picture.Secure = 1; Enter(ref picture, IncidentState.Working, now); }
                    else if (now - picture.StateSince >= NoPoliceWait(in p)) Enter(ref picture, IncidentState.Working, now);
                    break;
                case IncidentState.Securing:
                    if (PoliceReportedSecure(in picture, self, world)) { picture.Secure = 1; Enter(ref picture, IncidentState.Working, now); }
                    else if (now - picture.StateSince >= p.StandoffSeconds) Enter(ref picture, IncidentState.Working, now);
                    break;
                case IncidentState.Working:
                    if (picture.Secure == 0 && PoliceReportedSecure(in picture, self, world)) picture.Secure = 1;
                    break;
            }
        }

        // ── ⭐⭐ CE-13432 S3 (Urban Incident Response §21.5a D-5) — closing ─────────────────────────────────────────

        private static readonly int FireResponseHash = BehaviorHash.FromName(BehaviorNames.FireResponse), ArmedResponseHash = BehaviorHash.FromName(BehaviorNames.ArmedResponse),
            ArrestHash = BehaviorHash.FromName(BehaviorNames.Arrest), MedicalHash = BehaviorHash.FromName(BehaviorNames.MedicalResponse),
            BreakUpHash = BehaviorHash.FromName(BehaviorNames.BreakUpFight), AnimalHash = BehaviorHash.FromName(BehaviorNames.AnimalControl),
            RunHash = BehaviorHash.FromName(BehaviorNames.EmergencyRun), MoveHash = BehaviorHash.FromName(BehaviorNames.MoveToLocation),
            FirefightHash = BehaviorHash.FromName(BehaviorNames.Firefight);

        /// <summary>
        /// ⭐⭐ <c>CE-13432</c> S3 — the incident's tail, after its orders of the tick: Working ⇒ Closing once no job of it is left (<see cref="StillWorking"/>; ⛔ never a
        /// timer); Closing ⇒ Closed once what only held a place has been sent home (<see cref="IncidentScene.StandDown"/>).
        /// </summary>
        public static void Close(ref IncidentBook book, int slot, Entity self, EntityRepository world, SimInstant now)
        {
            ref var picture = ref book.Slots[slot];
            if (picture.State == IncidentState.Working)
            {
                if (StillWorking(ref book, slot, self, world, now)) return;
                Enter(ref picture, IncidentState.Closing, now);
            }
            if (picture.State != IncidentState.Closing || IncidentScene.StandDown(ref book, slot, self, world, now)) return;
            Enter(ref picture, IncidentState.Closed, now);
            picture.ClosedAt = now;
        }

        /// <summary>
        /// A job of the incident is left: an order still landing, a call not yet answered, a group at its fire or armed job, a man of it at his (officer, medic), or a
        /// vehicle still driving. ⭐ What only HOLDS a place (a parked car with nothing more to do, a cordon, a lane closure, a watching helicopter) is no job.
        /// Allocation-free.
        /// </summary>
        private static bool StillWorking(ref IncidentBook book, int slot, Entity self, EntityRepository world, SimInstant now)
        {
            ref var picture = ref book.Slots[slot];
            if (Landing(in picture, now) || SupportCommandBehavior.RequestPending(world, self, slot)) return true;
            for (int i = 0; i < picture.CrewCount; i++)
            {
                var man = picture.Crew[i];
                if (!world.IsAlive(man) || !CombatLife.IsAlive(world, man)) continue;
                if (Runs(world, self, man, BehaviorNames.Arrest, ArrestHash) || Runs(world, self, man, BehaviorNames.MedicalResponse, MedicalHash) || Runs(world, self, man, BehaviorNames.BreakUpFight, BreakUpHash) || Runs(world, self, man, BehaviorNames.AnimalControl, AnimalHash)) return true;
            }
            if (!world.HasComponent<UnitRoster>(self)) return false;
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            for (int i = 0; i < roster.Count; i++)
            {
                var g = roster.SubordinateEntities[i];
                if (g.IsNull || !world.IsAlive(g)) continue;
                var v = SupportCommandBehavior.CarOf(world, g);
                if (v.IsNull || !CombatLife.IsAlive(world, v)) continue;
                int unit = CommandPictureOps.NetIdOf(world, v);
                if (!picture.Holds(unit)) continue;
                if (Runs(world, self, g, BehaviorNames.FireResponse, FireResponseHash) || Runs(world, self, g, BehaviorNames.ArmedResponse, ArmedResponseHash)) return true;
                if (Runs(world, self, v, BehaviorNames.MoveToLocation, MoveHash) || Runs(world, self, v, BehaviorNames.Firefight, FirefightHash)) return true;
                if (Runs(world, self, v, BehaviorNames.EmergencyRun, RunHash) && !Holding(ref picture, world, v, unit, SupportCommandBehavior.KindOf(world, g))) return true;
            }
            return false;
        }

        /// <summary>An order went out for this incident too short a while ago to have reached the one it is for.</summary>
        internal static bool Landing(in IncidentPicture picture, SimInstant now)
            => picture.LastOrderAt > 0d && now - picture.LastOrderAt < SupportCommandBehavior.OrderGraceSeconds;

        /// <summary><paramref name="member"/> still runs <paramref name="behaviour"/> as this HQ's order.</summary>
        internal static bool Runs(EntityRepository world, Entity self, Entity member, string behaviour, int hash)
            => CommandOrders.Running(world, self, member, behaviour, hash);

        /// <summary>
        /// A vehicle whose run only holds its place: standing on scene, no casualty aboard, and what it came to do has been ordered (an ambulance's medics, an officer's
        /// job, the armed team).
        /// </summary>
        internal static bool Holding(ref IncidentPicture picture, EntityRepository world, Entity v, int unit, SupportAsset kind)
        {
            if (!OnScene(in picture, world, v, kind) || Transports(world, v)) return false;
            if (kind == SupportAsset.Ambulance) return picture.Ordered(unit, IncidentOrders.GaveMedics);
            if (kind == SupportAsset.ArmedResponse) return picture.Ordered(unit, IncidentOrders.GaveArmedResponse);
            if (kind == SupportAsset.Police && (picture.Kind == IncidentKind.ManDown || IncidentPictureOps.OfficersJob(picture.Kind)))
                return picture.Ordered(unit, IncidentOrders.GaveArrest);
            return true;
        }

        /// <summary>Somebody aboard is still to be delivered: a casualty, or a man in custody (📐 the officer had seated his prisoner, the car had not yet pulled away, and
        /// the incident closed under it).</summary>
        internal static bool Transports(EntityRepository world, Entity v)
            => EmergencyRunBehavior.CarriesCasualty(world, v) || Fdp.Toolkit.Civilians.CustodyHandover.CarriesPrisoner(world, v);

        /// <summary>The vehicle stands still within the HQ's "on scene" of its place at the incident.</summary>
        internal static bool OnScene(in IncidentPicture picture, EntityRepository world, Entity v, SupportAsset kind)
        {
            if (!world.HasComponent<SimTransform>(v) || !IncidentScene.Standing(world, v)) return false;
            var service = kind == SupportAsset.Ambulance ? EmergencyService.Ambulance : EmergencyService.Police;
            var at = (Vector3)world.GetComponentRO<SimTransform>(v).Position;
            return Vector2.Distance(Flat(at), Flat(IncidentScene.StandOf(world, v, service, in picture))) <= EmergencyRunBehavior.HeldOnSceneM;
        }

        /// <summary>⭐ <c>CE-13432</c> S3 — a closed incident's slot is freed <see cref="IncidentPicture.HoldSeconds"/> after it closed, its scene sensors with it.</summary>
        public static void Reuse(ref IncidentBook book, int slot, Entity self, EntityRepository world, SimInstant now)
        {
            if (now - book.Slots[slot].ClosedAt < book.Slots[slot].KeptSeconds) return;
            IncidentScene.DropSensors(slot, self, world);
            book.Slots[slot] = default;
        }

        /// <summary>How long work waits for police that are not there (never less than the standoff).</summary>
        private static SimDuration NoPoliceWait(in SupportCommandParams p)
            => p.NoPoliceSeconds > p.StandoffSeconds ? p.NoPoliceSeconds : p.StandoffSeconds;

        /// <summary>A police vehicle is in the roster (wherever it is), or a police station was ordered to launch one not long ago.</summary>
        private static bool PoliceExpected(in SupportCommandParams p, in IncidentBook book, int slot, Entity self, EntityRepository world, SimInstant now)
        {
            ref readonly var picture = ref book.Slots[slot];
            if (picture.PoliceLaunchedAt > 0d && now - picture.PoliceLaunchedAt < p.NoPoliceSeconds) return true;
            if (!world.HasComponent<UnitRoster>(self)) return false;
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            for (int i = 0; i < roster.Count; i++)
            {
                var g = roster.SubordinateEntities[i];
                if (g.IsNull || !world.IsAlive(g) || SupportCommandBehavior.KindOf(world, g) != SupportAsset.Police) continue;
                var car = SupportCommandBehavior.CarOf(world, g);
                if (CombatLife.IsAlive(world, car) && !book.HeldElsewhere(slot, CommandPictureOps.NetIdOf(world, car))) return true;   // ⭐ CE-13432 — not another incident's
            }
            return false;
        }

        private static void Enter(ref IncidentPicture picture, IncidentState state, SimInstant now)
        {
            picture.State = state;
            picture.StateSince = now;
        }

        /// <summary>⭐ <c>CE-13391</c> — an armed response team of the roster reported the scene secure.</summary>
        private static bool ArmedTeamHasIt(in IncidentBook book, int slot, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<UnitRoster>(self) || !world.HasComponent<CommandPicture>(self)) return false;
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            ref readonly var command = ref world.GetComponentRO<CommandPicture>(self);
            for (int i = 0; i < roster.Count; i++)
            {
                var g = roster.SubordinateEntities[i];
                if (g.IsNull || !world.IsAlive(g) || SupportCommandBehavior.KindOf(world, g) != SupportAsset.ArmedResponse) continue;
                var car = SupportCommandBehavior.CarOf(world, g);
                if (!car.IsNull && book.HeldElsewhere(slot, CommandPictureOps.NetIdOf(world, car))) continue;   // ⭐ CE-13432 — another incident's team
                int row = CommandPictureOps.RowOf(command, CommandPictureOps.NetIdOf(world, g));
                if (row >= 0 && SecureSinceTheCall(in command.Subordinates.Items[row], book.Slots[slot].CalledAt)) return true;
            }
            return false;
        }

        private static bool PoliceReportedSecure(in IncidentPicture picture, Entity self, EntityRepository world)
        {
            if (picture.PoliceLeadNetId == 0 || !world.HasComponent<CommandPicture>(self)) return false;
            ref readonly var command = ref world.GetComponentRO<CommandPicture>(self);
            int row = CommandPictureOps.RowOf(command, picture.PoliceLeadNetId);
            return row >= 0 && SecureSinceTheCall(in command.Subordinates.Items[row], picture.CalledAt);
        }

        /// <summary>⭐ <c>CE-13432</c> — an ObjectiveSecure of THIS incident: reported since its call, on an order (if any) given since it. An earlier incident's row secures nothing.</summary>
        private static bool SecureSinceTheCall(in SubordinateRow row, SimInstant calledAt)
            => row.Progress == ProgressKind.ObjectiveSecure && row.LastReportAt >= calledAt && (!(row.OrderedAt > 0f) || row.OrderedAt >= calledAt);

        /// <summary>Keeps each service's scene commander and the incident's lead: a held one stays while its group is in the roster with a live vehicle.</summary>
        private static void Leads(ref IncidentBook book, int slot, Entity self, EntityRepository world, float onSceneM)
        {
            ref var picture = ref book.Slots[slot];
            float onScene = onSceneM;
            if (!world.HasComponent<UnitRoster>(self)) return;
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            bool police = false, fire = false, ambulance = false;   // the held one is still there
            int newPolice = 0, newFire = 0, newAmbulance = 0;       // the first on scene of each, should it not be
            int first = 0;                                          // the first on scene of any service
            bool heldSent = false;                                  // the held police lead is a car that was sent
            EmergencyService firstService = default;
            bool leadThere = false, sentThere = false;              // ⭐ CE-13487 — a police car SENT here is on scene
            for (int i = 0; i < roster.Count; i++)
            {
                var g = roster.SubordinateEntities[i];
                if (g.IsNull || !world.IsAlive(g)) continue;
                var v = SupportCommandBehavior.CarOf(world, g);
                if (v.IsNull || !CombatLife.IsAlive(world, v) || book.HeldElsewhere(slot, CommandPictureOps.NetIdOf(world, v))) continue;   // ⭐ CE-13432 — not another incident's
                var service = SupportCommandBehavior.ServiceOf(world, v)!.Service;
                if (service == EmergencyService.Police && picture.ShotsFired != 0)   // ⭐ CE-13391 — the patrols wait out of the fight: there is on scene
                    onScene = System.MathF.Max(onSceneM, Vector2.Distance(Flat(IncidentScene.StandOf(world, v, service, in picture)), Flat(picture.Point)) + IncidentScene.PoliceStandM);
                else onScene = onSceneM;
                if (service is not (EmergencyService.Police or EmergencyService.Fire or EmergencyService.Ambulance)) continue;
                // ⭐ CE-13357 — a helicopter over the scene WATCHES; it is never the scene's commander. 📐 Without this the police helicopter, overhead first,
                //   became the police lead, the cordon waited for it at the police stand, and the scene fell back on the 120 s standoff (ir-incident-helicopters)
                if (SupportCommandBehavior.IsAircraft(world, v)) continue;
                int id = CommandPictureOps.NetIdOf(world, g);
                if (id == picture.PoliceLeadNetId) police = true;
                if (id == picture.FireLeadNetId) fire = true;
                if (id == picture.AmbulanceLeadNetId) ambulance = true;
                if (id == picture.LeadNetId) leadThere = true;
                if (!world.HasComponent<SimTransform>(v)) continue;
                var at = world.GetComponentRO<SimTransform>(v).Position;
                if (Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(picture.Point.X, picture.Point.Y)) > onScene) continue;
                // ⭐⭐ CE-13487 — a beat car that only DRIVES PAST commands nothing. 📐 ir-patrol: Patrol 2 was sent, Patrol 1 passed the scene on its beat 20 s before and was made the police lead; the cordon waited for it at the
                //   police stand, and the car that had been sent sat there with its officers aboard to the end
                bool sent = picture.Holds(CommandPictureOps.NetIdOf(world, v));
                if (service == EmergencyService.Police && !sent && !IncidentScene.Standing(world, v)) continue;
                if (first == 0) { first = id; firstService = service; }
                if (service == EmergencyService.Police)
                {
                    if (newPolice == 0 || sent && !sentThere) newPolice = id;
                    sentThere |= sent;
                    if (id == picture.PoliceLeadNetId) heldSent = sent;
                }
                else if (service == EmergencyService.Fire) { if (newFire == 0) newFire = id; }
                else if (newAmbulance == 0) newAmbulance = id;
            }
            if (!police || sentThere && !heldSent) picture.PoliceLeadNetId = newPolice;
            if (!fire) picture.FireLeadNetId = newFire;
            if (!ambulance) picture.AmbulanceLeadNetId = newAmbulance;

            // IR-41: the police take over; else the lead stays; else the same service's next, else whoever is on scene
            if (picture.PoliceLeadNetId != 0) SetLead(ref picture, EmergencyService.Police, picture.PoliceLeadNetId);
            else if (picture.HasLead != 0 && leadThere) return;
            else
            {
                int same = picture.HasLead == 0 ? 0
                    : picture.LeadService == EmergencyService.Fire ? picture.FireLeadNetId
                    : picture.LeadService == EmergencyService.Ambulance ? picture.AmbulanceLeadNetId : 0;
                if (same != 0) SetLead(ref picture, picture.LeadService, same);
                else if (first != 0) SetLead(ref picture, firstService, first);
                else { picture.HasLead = 0; picture.LeadNetId = 0; picture.LeadService = default; }
            }
        }

        private static Vector2 Flat(Vector3 v) => new(v.X, v.Y);

        private static void SetLead(ref IncidentPicture picture, EmergencyService service, int netId)
        {
            picture.HasLead = 1;
            picture.LeadService = service;
            picture.LeadNetId = netId;
        }
    }
}
