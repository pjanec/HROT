using System.Numerics;
using Fdp.Core;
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
    /// scene commander, replaced by the next one on scene when it is destroyed or leaves the roster. Writes only the HQ's own <see cref="IncidentPicture"/>.
    /// </summary>
    public static class IncidentMachine
    {
        public static void Advance(in SupportCommandParams p, in SupportCommandState ws, Entity self, EntityRepository world, SimInstant now)
        {
            if (!world.IsComponentTypeRegistered<IncidentPicture>() || !world.HasComponent<IncidentPicture>(self)) return;
            ref var picture = ref world.GetComponentRW<IncidentPicture>(self);
            picture.MergeMetres = p.IncidentMergeM;

            if (picture.State == IncidentState.Called)
            {
                if (ws.EmergencyJobs + ws.StationLaunches + ws.FireJobs > 0) Enter(ref picture, IncidentState.Dispatched, now);
                return;
            }

            Leads(ref picture, self, world, p.OnSceneM);
            switch (picture.State)
            {
                case IncidentState.Dispatched:
                    if (picture.HasLead != 0) Enter(ref picture, IncidentState.Assessing, now);
                    // ⭐ slice C — with no police at all nobody may ever be on scene (the others wait at the rendezvous until Working): work starts anyway
                    else if (now - picture.StateSince >= NoPoliceWait(in p) && !PoliceExpected(in p, in ws, self, world, now, picture.Kind))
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
                    if (ArmedTeamHasIt(self, world)) { picture.Secure = 1; Enter(ref picture, IncidentState.Working, now); }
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

        /// <summary>How long work waits for police that are not there (never less than the standoff).</summary>
        private static SimDuration NoPoliceWait(in SupportCommandParams p)
            => p.NoPoliceSeconds > p.StandoffSeconds ? p.NoPoliceSeconds : p.StandoffSeconds;

        /// <summary>A police vehicle is in the roster (wherever it is), or a police station was ordered to launch one not long ago.</summary>
        private static bool PoliceExpected(in SupportCommandParams p, in SupportCommandState ws, Entity self, EntityRepository world, SimInstant now, IncidentKind kind)
        {
            if (ws.PoliceLaunchedAt > 0d && now - ws.PoliceLaunchedAt < p.NoPoliceSeconds) return true;
            if (!world.HasComponent<UnitRoster>(self)) return false;
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            for (int i = 0; i < roster.Count; i++)
            {
                var g = roster.SubordinateEntities[i];
                if (g.IsNull || !world.IsAlive(g) || SupportCommandBehavior.KindOf(world, g) != SupportAsset.Police) continue;
                if (CombatLife.IsAlive(world, OnTheJob(world, g, kind))) return true;
            }
            return false;
        }

        /// <summary>⭐ <c>CE-13378</c> — the vehicle of a roster entry that can work this incident: a patrol car ALONE does an officer's job (an arrest, a fight), ⛔ never commands a
        /// big scene: a cordon needs a group. 📐 Before, a lone patrol car standing at its call left the incident at Dispatched for good and nobody got out (ship's CE-13373 too).</summary>
        private static Entity OnTheJob(EntityRepository world, Entity g, IncidentKind kind)
            => IncidentPictureOps.OfficersJob(kind) ? SupportCommandBehavior.CarOf(world, g) : SupportCommandBehavior.VehicleOf(world, g);

        private static void Enter(ref IncidentPicture picture, IncidentState state, SimInstant now)
        {
            picture.State = state;
            picture.StateSince = now;
        }

        /// <summary>⭐ <c>CE-13391</c> — an armed response team of the roster reported the scene secure.</summary>
        private static bool ArmedTeamHasIt(Entity self, EntityRepository world)
        {
            if (!world.HasComponent<UnitRoster>(self) || !world.HasComponent<CommandPicture>(self)) return false;
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            ref readonly var command = ref world.GetComponentRO<CommandPicture>(self);
            for (int i = 0; i < roster.Count; i++)
            {
                var g = roster.SubordinateEntities[i];
                if (g.IsNull || !world.IsAlive(g) || SupportCommandBehavior.KindOf(world, g) != SupportAsset.ArmedResponse) continue;
                int row = CommandPictureOps.RowOf(command, CommandPictureOps.NetIdOf(world, g));
                if (row >= 0 && command.Subordinates.Items[row].Progress == ProgressKind.ObjectiveSecure) return true;
            }
            return false;
        }

        private static bool PoliceReportedSecure(in IncidentPicture picture, Entity self, EntityRepository world)
        {
            if (picture.PoliceLeadNetId == 0 || !world.HasComponent<CommandPicture>(self)) return false;
            ref readonly var command = ref world.GetComponentRO<CommandPicture>(self);
            int row = CommandPictureOps.RowOf(command, picture.PoliceLeadNetId);
            return row >= 0 && command.Subordinates.Items[row].Progress == ProgressKind.ObjectiveSecure;
        }

        /// <summary>Keeps each service's scene commander and the incident's lead: a held one stays while its group is in the roster with a live vehicle.</summary>
        private static void Leads(ref IncidentPicture picture, Entity self, EntityRepository world, float onSceneM)
        {
            float onScene = onSceneM;
            if (!world.HasComponent<UnitRoster>(self)) return;
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            bool police = false, fire = false, ambulance = false;   // the held one is still there
            int newPolice = 0, newFire = 0, newAmbulance = 0;       // the first on scene of each, should it not be
            int first = 0;                                          // the first on scene of any service
            EmergencyService firstService = default;
            bool leadThere = false;
            for (int i = 0; i < roster.Count; i++)
            {
                var g = roster.SubordinateEntities[i];
                if (g.IsNull || !world.IsAlive(g)) continue;
                var v = OnTheJob(world, g, picture.Kind);
                if (v.IsNull || !CombatLife.IsAlive(world, v)) continue;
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
                if (first == 0) { first = id; firstService = service; }
                if (service == EmergencyService.Police) { if (newPolice == 0) newPolice = id; }
                else if (service == EmergencyService.Fire) { if (newFire == 0) newFire = id; }
                else if (newAmbulance == 0) newAmbulance = id;
            }
            if (!police) picture.PoliceLeadNetId = newPolice;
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
