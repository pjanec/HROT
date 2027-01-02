using System.Numerics;
using System.Text.Json;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Core.CommandHierarchy;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Spatial.Eqs;
using Fdp.Toolkit.Squad.Command;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.AI.Behaviors.Orders;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-13315</c> slice C (📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §21.6, IR-28, R-3151) — the incident's places, asked
    /// of the scene plan's EQS once per incident on the HQ's own child sensors (keyed by the incident's slot) and kept in the <see cref="IncidentPicture"/>: the rendezvous (outside the
    /// ring, toward the nearest station) and a stand per service (a road point near the incident point). Then the runs: <c>EmergencyRun</c> with those
    /// places, police called in at once, the ambulances when the incident is Working.
    /// </summary>
    public static class IncidentScene
    {
        /// <summary>The three child sensors' sites.</summary>
        public const int RendezvousSite = 0x13315001, PoliceStandSite = 0x13315002, AmbulanceStandSite = 0x13315003, CcsSite = 0x13315004;
        /// <summary>Two vehicles' stands are at least this far apart (m).</summary>
        public const float StandSeparationMetres = 8f;

        /// <summary>Every place is known (answered, or given up on).</summary>
        public static bool Ready(in IncidentPicture picture) => picture.HasRvp != 0 && picture.HasPoliceStand != 0 && picture.HasAmbulanceStand != 0;

        /// <summary>One tick of the asking: ask what is not known yet, take the answers; after <c>SceneWaitSeconds</c> the incident point stands in.</summary>
        public static void Ask(in SupportCommandParams p, ref IncidentPicture picture, int slot, Entity self, EntityRepository world, SimInstant now)
        {
            if (!world.IsComponentTypeRegistered<EqsSensor>() || !world.IsComponentTypeRegistered<EqsCognitiveBuffer>()) return;
            if (picture.Kind == IncidentKind.TrafficAccident) AccidentStands(world, ref picture);   // ⭐ CE-13364 — before the ask: only the rendezvous is left to it
            if (Ready(in picture)) return;
            if (picture.SceneAskedAt <= 0d && picture.Raised != 0)   // ⭐ CE-16046 — planned again: an ask still out is about the old place
                foreach (int site in (System.ReadOnlySpan<int>)[RendezvousSite, PoliceStandSite, AmbulanceStandSite, CcsSite])
                    if (EqsChildSensor.Find(world, self, site, slot) is { IsNull: false } old) EqsChildSensor.Destroy(world, old);
            if (picture.SceneAskedAt <= 0d) picture.SceneAskedAt = (SimInstant)System.Math.Max(now, 1e-3);
            bool late = now - picture.SceneAskedAt >= p.SceneWaitSeconds;

            if (picture.HasRvp == 0)
            {
                var station = StationNear(world, self, null, picture.Point);
                // ⭐ an EMPTY answer (no road in the band — a small town under a large ring) asks again with a smaller ring, down to the hazard's
                //   MinRingM, before the incident point stands in: staging AT the blast is what C1 forbids (📌 ir-command-handover: ring 150 on
                //   living-town answered nothing and the ambulance staged 30 m from the bomb)
                float ring = System.MathF.Max(MinRingM, p.OuterRingM * System.MathF.Pow(RingShrink, picture.RvpTries));
                var config = Sensor(FindRendezvous.BlueprintId, self, picture.Point, ring, station);
                if (!late && picture.RvpTries < MaxRvpTries && ring > MinRingM && EmptyAnswer(world, self, RendezvousSite, slot))
                {
                    EqsChildSensor.Destroy(world, EqsChildSensor.Find(world, self, RendezvousSite, slot));
                    picture.RvpTries++;
                    return;
                }
                if (Answer(world, self, RendezvousSite, slot, in config, late, out var child))
                {
                    picture.Rvp = picture.Point;
                    if (!child.IsNull) Best(world, child, ref picture.Rvp);
                    picture.HasRvp = 1;
                    picture.Waiting = default;
                    picture.Waiting.Add(picture.Rvp, IncidentPlaces.Any, 0f);
                    if (!child.IsNull) MorePlaces(world, child, picture.Rvp, WaitingSpreadM, ref picture.Waiting);   // ⭐ CE-13370
                    EqsChildSensor.Destroy(world, child);
                }
            }
            // ⭐ the stand ring is OnSceneM, not the outer ring: the query's "role's place" is slot 2, which only an ENTITY can fill, so the HQ picks the
            //   candidate nearest the point itself — and a stand is on scene by construction
            if (picture.HasPoliceStand == 0)
            {
                var config = Sensor(FindVehicleStand.BlueprintId, self, picture.Point, p.OnSceneM, Entity.Null);
                if (Answer(world, self, PoliceStandSite, slot, in config, late, out var child))
                {
                    picture.PoliceStand = picture.Point;
                    if (!child.IsNull) Nearest(world, child, picture.Point, null, ref picture.PoliceStand);
                    picture.HasPoliceStand = 1;
                    EqsChildSensor.Destroy(world, child);
                }
            }
            if (picture.HasAmbulanceStand == 0 && picture.HasPoliceStand != 0)
            {
                var config = Sensor(FindVehicleStand.BlueprintId, self, picture.Point, p.OnSceneM, Entity.Null);
                if (Answer(world, self, AmbulanceStandSite, slot, in config, late, out var child))
                {
                    picture.AmbulanceStand = picture.Point;
                    if (!child.IsNull) Nearest(world, child, picture.Point, picture.PoliceStand, ref picture.AmbulanceStand);
                    picture.HasAmbulanceStand = 1;
                    // ⭐ CE-13370 — the two first stands are the ones they were; every other answer, nearest the point first, is one more vehicle's
                    picture.Stands = default;
                    picture.Stands.Add(picture.PoliceStand, IncidentPlaces.Of(EmergencyService.Police), 0f);
                    picture.Stands.Add(picture.AmbulanceStand, IncidentPlaces.Of(EmergencyService.Ambulance), 0f);
                    if (!child.IsNull) MorePlaces(world, child, picture.Point, float.MaxValue, ref picture.Stands);
                    EqsChildSensor.Destroy(world, child);
                }
            }
            // ⭐ CE-13360 (§3.1) — the CASUALTY CLEARING STATION, asked beside the stands (⛔ not part of Ready: the runs never wait for it); no answer in time ⇒
            //   the rendezvous stands in (outside the ring, so never at the blast)
            if (picture.HasCcs == 0 && picture.HasRvp != 0)
            {
                var config = Sensor(FindCasualtyClearingStation.BlueprintId, self, picture.Point, p.OnSceneM, Entity.Null);
                if (Answer(world, self, CcsSite, slot, in config, late, out var child))
                {
                    picture.Ccs = picture.Rvp;
                    if (!child.IsNull) Best(world, child, ref picture.Ccs);
                    picture.HasCcs = 1;
                    EqsChildSensor.Destroy(world, child);
                }
            }
            if (late && Ready(in picture))
                Fdp.Core.Logging.FdpLog<IncidentPicture>.Warn($"Incident scene: not every place was answered in {p.SceneWaitSeconds.Seconds:0} s - the incident point stands in. (entity {self.Index})");
        }

        /// <summary>⭐ <c>CE-13370</c> — how far from the rendezvous its other waiting places may be, and how far apart any two places of the table are: a fire engine's length and room to
        /// open its doors (m).</summary>
        public const float WaitingSpreadM = 160f, PlaceApartM = 12f;   // ⭐ CE-13434 — was 80: the nice city's square got 4 places for 8 vehicles, the rest were all sent to the first one

        /// <summary>⭐ <c>CE-13370</c> — the query's answers as places, the nearest <paramref name="to"/> first, within <paramref name="within"/> of it, each <see cref="PlaceApartM"/> from every
        /// place already in the table.</summary>
        private static void MorePlaces(EntityRepository world, Entity child, Vector3 to, float within, ref IncidentPlaces places)
        {
            if (!world.HasComponent<EqsCognitiveBuffer>(child)) return;
            var buffer = world.GetComponentRO<EqsCognitiveBuffer>(child);
            if (!buffer.IsReady) return;
            var answers = buffer.GetSpanRO();
            uint used = 0;   // at most 16 answers
            for (int n = 0; n < buffer.Count && n < answers.Length && places.Count < IncidentPlaces.Max; n++)
            {
                int next = -1;
                float best = within;
                for (int i = 0; i < buffer.Count && i < answers.Length; i++)
                {
                    if ((used & (1u << i)) != 0) continue;
                    float d = Vector2.Distance(new Vector2(answers[i].PositionX, answers[i].PositionY), new Vector2(to.X, to.Y));
                    if (d < best) { best = d; next = i; }
                }
                if (next < 0) return;
                used |= 1u << next;
                places.Add(new Vector3(answers[next].PositionX, answers[next].PositionY, answers[next].PositionZ), IncidentPlaces.Any, PlaceApartM);
            }
        }

        /// <summary>⭐ <c>CE-13370</c> — where <paramref name="vehicle"/> stands at the scene: the place it holds, else its service's first stand.</summary>
        public static Vector3 StandOf(EntityRepository world, Entity vehicle, EmergencyService service, in IncidentPicture picture)
        {
            int id = CommandPictureOps.NetIdOf(world, vehicle);
            int i = picture.Stands.HeldBy(id);
            if (i < 0 && (StandsOff(service, in picture) || picture.Stands.Count > 0)) return picture.Waiting.HeldBy(id) is >= 0 and var w ? picture.Waiting.At[w] : picture.Rvp;
            return i >= 0 ? picture.Stands.At[i] : service == EmergencyService.Police ? picture.PoliceStand : picture.AmbulanceStand;
        }

        /// <summary>⭐⭐ <c>CE-13391</c> — where shots are fired the patrol cars stay at the waiting places, and the armed team leaves its car at a stand on its own side of it (at least <see cref="StandOffM"/> off; none ⇒ a waiting place) and goes on on foot. 📐 The first car drove to its stand, 10 m from the gang; from
        /// the waiting place, 110 m off, the team walked for three minutes.</summary>
        public const float StandOffM = 35f;
        private static bool StandsOff(EmergencyService service, in IncidentPicture picture) => picture.ShotsFired != 0 && service == EmergencyService.Police;

        /// <summary>⭐ The rendezvous's re-asks: each try shrinks the ring by <see cref="RingShrink"/>, never below <see cref="MinRingM"/> (the hazard).</summary>
        public const float RingShrink = 0.6f, MinRingM = 25f;
        public const byte MaxRvpTries = 3;

        /// <summary>The site answered, with no place in it.</summary>
        private static bool EmptyAnswer(EntityRepository world, Entity self, int site, int slot)
        {
            var child = EqsChildSensor.Find(world, self, site, slot);
            return !child.IsNull && world.HasComponent<EqsCognitiveBuffer>(child)
                && world.GetComponentRO<EqsCognitiveBuffer>(child) is { IsReady: true, Count: <= 0 };
        }

        private static EqsSensor Sensor(uint blueprint, Entity self, Vector3 scene, float ring, Entity toward)
        {
            var config = new EqsSensor
            {
                BlueprintId = blueprint, Epoch = 1, PublishPolicy = (byte)EqsPublishPolicy.AlwaysPush, ContextSlot0 = self, ContextSlot2 = toward,
                SearchRadius = ring,
            };
            config.ContextPoint1 = scene;
            config.ContextPointMask = EqsSensor.Point1Bit;
            return config;
        }

        /// <summary>True when the site is done: answered (<paramref name="child"/> holds it) or given up (<paramref name="late"/>, child may be Null).
        /// Else it makes sure the sensor is asked.</summary>
        private static bool Answer(EntityRepository world, Entity self, int site, int slot, in EqsSensor config, bool late, out Entity child)
        {
            child = EqsChildSensor.Find(world, self, site, slot);
            if (!child.IsNull && world.HasComponent<EqsCognitiveBuffer>(child) && world.GetComponentRO<EqsCognitiveBuffer>(child).IsReady) return true;
            if (late) return true;
            if (child.IsNull) EqsChildSensor.Ensure(world, self, site, in config, slot);   // ⭐ CE-13432 D-7 — a sensor per incident slot
            return false;
        }

        /// <summary>⭐ <c>CE-13364</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §9.3) — how far from the wrecks the services stand, in the wrecks' lane; how far beyond
        /// the stands the lane is closed; how near the called point a damaged standing vehicle belongs to the accident (m).</summary>
        public const float AccidentStandM = 14f, LaneClosedBeyondM = 10f, WreckNearM = 20f;

        /// <summary>
        /// ⭐ <c>CE-13364</c> — an accident's stands, from the wrecks themselves (what a caller says: which way they point): the police BEFORE the rear one, the ambulance PAST the
        /// front one, both in the wrecks' lane, which is the lane the police close. No wreck found (not in the world yet) ⇒ nothing is decided and the scene plan's ask goes on.
        /// </summary>
        public static void AccidentStands(EntityRepository world, ref IncidentPicture picture)
        {
            if (picture.HasPoliceStand != 0 || !world.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>()
                || !world.IsComponentTypeRegistered<CarKinem.Core.VehicleParams>()) return;
            var point = new Vector2(picture.Point.X, picture.Point.Y);
            Entity nearest = Entity.Null;
            float best = WreckNearM;
            foreach (var e in Wrecks(world))
            {
                if (!IsWreck(world, e)) continue;
                var at = world.GetComponentRO<SimTransform>(e).Position;
                float d = Vector2.Distance(new Vector2(at.X, at.Y), point);
                if (d < best) { best = d; nearest = e; }
            }
            if (nearest.IsNull) return;
            var t = world.GetComponentRO<SimTransform>(nearest);
            var f = Vector3.Transform(Vector3.UnitX, t.Rotation);
            var way = Vector2.Normalize(new Vector2(f.X, f.Y));
            var origin = new Vector2(t.Position.X, t.Position.Y);
            float rear = 0f, front = 0f;
            foreach (var e in Wrecks(world))
            {
                if (!IsWreck(world, e)) continue;
                var at = world.GetComponentRO<SimTransform>(e).Position;
                var here = new Vector2(at.X, at.Y);
                if (Vector2.Distance(here, point) > WreckNearM) continue;
                float along = Vector2.Dot(here - origin, way), half = world.GetComponentRO<CarKinem.Core.VehicleParams>(e).Length * 0.5f;
                rear = System.MathF.Min(rear, along - half); front = System.MathF.Max(front, along + half);
            }
            var o = (Vector3)t.Position;
            var w3 = new Vector3(way.X, way.Y, 0f);
            picture.LaneWay = way;
            picture.WreckRear = o + w3 * rear;
            picture.WreckFront = o + w3 * front;
            picture.PoliceStand = picture.WreckRear - w3 * AccidentStandM;
            picture.AmbulanceStand = picture.WreckFront + w3 * AccidentStandM;
            // nobody waits outside an accident: there is no rendezvous to ask for (📐 the ambulance drove PAST the wrecks to one, its crew jumping out on the way)
            picture.Rvp = picture.PoliceStand;
            picture.HasPoliceStand = picture.HasAmbulanceStand = picture.HasRvp = 1;
            // ⭐ CE-13370 — a second car of a service stands behind the first one of it, away from the wrecks, in the same lane
            picture.Stands = default;
            for (int k = 0; k < IncidentPlaces.Max / 2; k++)
            {
                picture.Stands.Add(picture.PoliceStand - w3 * (PlaceApartM * k), IncidentPlaces.Of(EmergencyService.Police), 0f);
                picture.Stands.Add(picture.AmbulanceStand + w3 * (PlaceApartM * k), IncidentPlaces.Of(EmergencyService.Ambulance), 0f);
            }
        }

        private struct WrecksTag { }
        private static EntityQuery Wrecks(EntityRepository world)
            => Fdp.Toolkit.World.PerThreadQuery<WrecksTag>.On(world, static v => v.Query().With<CarKinem.Core.VehicleParams>().With<Fdp.Toolkit.Combat.Components.Health>().With<SimTransform>().Build());

        /// <summary>A vehicle (never a person) that is damaged and stands.</summary>
        private static bool IsWreck(EntityRepository world, Entity e)
        {
            if (world.GetComponentRO<CarKinem.Core.VehicleParams>(e).Class is CarKinem.Core.VehicleClass.Pedestrian or CarKinem.Core.VehicleClass.Quadruped) return false;
            ref readonly var h = ref world.GetComponentRO<Fdp.Toolkit.Combat.Components.Health>(e);
            if (h.Current >= h.Max) return false;
            return Standing(world, e);
        }

        /// <summary>⭐ <c>CE-15046</c> — a wreck this near a stand leaves no room on it (m).</summary>
        public const float StandTakenM = 6f;

        /// <summary>⭐ <c>CE-15046</c> — a wreck lies on <paramref name="stand"/>. 📐 <c>ir-incident-medics</c>: the police stand had one 2 m off; the car could not get there and drove round
        /// the block for it until the casualty had bled out.</summary>
        public static bool WreckOn(EntityRepository world, Vector3 stand)
        {
            if (!world.IsComponentTypeRegistered<CarKinem.Core.VehicleParams>() || !world.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>()) return false;
            foreach (var e in Wrecks(world))
            {
                if (!IsWreck(world, e)) continue;
                var at = world.GetComponentRO<SimTransform>(e).Position;
                if (Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(stand.X, stand.Y)) <= StandTakenM) return true;
            }
            return false;
        }

        /// <summary>
        /// ⭐ <c>CE-15046</c> — a vehicle is on its stand within <paramref name="near"/>, or where a wreck made it stop short (<see cref="EmergencyRunBehavior.StopShortM"/>), standing.
        /// 📐 <c>ir-incident-medics</c>: a police car stood 12 m off behind a wreck, its officers never got out, and the casualty beside them bled out.
        /// </summary>
        public static bool OnItsStand(EntityRepository world, Entity v, in Fdp.Core.WorldPoint at, Vector3 stand, float near)
        {
            float d = Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(stand.X, stand.Y));
            return d <= near || (d <= EmergencyRunBehavior.StopShortM && Standing(world, v) && (WreckAhead(world, v, EmergencyRunBehavior.StopShortM) || WreckOn(world, stand)));
        }

        /// <summary>⭐ <c>CE-13371</c> — this long (s) near its stand with no move of its own, and it has ended its drive there. Longer than a run waits before it asks again
        /// (<see cref="EmergencyRunBehavior.RetrySeconds"/>) and than one called in stands at its rendezvous before it leaves.</summary>
        public const float StoppedSeconds = 4f;

        /// <summary>
        /// ⭐⭐ <c>CE-13371</c> — <paramref name="v"/> is on its stand (<see cref="OnItsStand"/>), or its run has ENDED its drive short of it because it was held for good
        /// (<see cref="EmergencyRunBehavior.HeldSeconds"/>): it stands within <see cref="EmergencyRunBehavior.HeldOnSceneM"/> with no move left. ⛔ The HQ does not judge WHY: the run does, once.
        /// Asked every tick by the order that waits for it, and only once the vehicle has been sent in; it writes only the HQ's own picture (R-4212).
        /// </summary>
        private static bool AtItsStand(EntityRepository world, Entity v, in Fdp.Core.WorldPoint at, EmergencyService service, float near, ref IncidentPicture picture, SimInstant now)
        {
            var stand = StandOf(world, v, service, in picture);
            if (OnItsStand(world, v, at, stand, near)) return true;
            int i = picture.Stands.HeldBy(CommandPictureOps.NetIdOf(world, v));
            if (i < 0) return false;
            bool stopped = Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(stand.X, stand.Y)) <= EmergencyRunBehavior.HeldOnSceneM && Standing(world, v)   // ⭐ CE-16046
                && world.IsComponentTypeRegistered<NavigationIntent>() && world.HasComponent<NavigationIntent>(v) && world.GetComponentRO<NavigationIntent>(v).Mode == NavigationMode.None;
            if (!stopped) { picture.StoppedSince[i] = SimInstant.Zero; return false; }
            if (picture.StoppedSince[i] == SimInstant.Zero) picture.StoppedSince[i] = now;
            return now - picture.StoppedSince[i] >= StoppedSeconds;
        }

        /// <summary>⭐ <c>CE-13364</c> — how far beside a vehicle's line a wreck still blocks it, and how much room it leaves before one (m, centre to centre); how hard it brakes (m/s²).</summary>
        public const float WreckBesideM = 3.5f, WreckRoomM = 8f, WreckBrake = 2f;

        /// <summary>
        /// ⭐ <c>CE-13364</c> — a wreck stands in front of <paramref name="vehicle"/>, inside the distance it needs to stop. 📐 <c>pl-witness</c>: a police car drove at 10 m/s into a car
        /// the bomb had wrecked beside its stand. Only wrecks: a queue is the traffic's.
        /// </summary>
        public static bool WreckAhead(EntityRepository world, Entity vehicle, float atLeast = 0f)
        {
            if (!world.IsComponentTypeRegistered<CarKinem.Core.VehicleParams>() || !world.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>()) return false;
            var t = world.GetComponentRO<SimTransform>(vehicle);
            var f = Vector3.Transform(Vector3.UnitX, t.Rotation);
            var way = Vector2.Normalize(new Vector2(f.X, f.Y));
            var here = new Vector2(t.Position.X, t.Position.Y);
            float speed = world.IsComponentTypeRegistered<SimVelocity>() && world.HasComponent<SimVelocity>(vehicle) ? world.GetComponentRO<SimVelocity>(vehicle).Linear.Length() : 0f;
            float reach = MathF.Max(atLeast, WreckRoomM + speed * speed / (2f * WreckBrake));
            foreach (var e in Wrecks(world))
            {
                if (e == vehicle || !IsWreck(world, e)) continue;
                var at = world.GetComponentRO<SimTransform>(e).Position;
                var d = new Vector2(at.X, at.Y) - here;
                float along = Vector2.Dot(d, way);
                if (along > 0f && along <= reach && MathF.Abs(d.X * way.Y - d.Y * way.X) <= WreckBesideM) return true;
            }
            return false;
        }

        /// <summary>⭐ <c>CE-18122</c> — how far beside the hull a man down still lies in its way, and the room it leaves before him, from its nose (m).</summary>
        public const float ManDownBesideM = 0.8f, ManDownRoomM = 3f;

        /// <summary>
        /// ⭐ <c>CE-18122</c> — a living man lies in front of <paramref name="vehicle"/> (incapacitated, in nobody's hands), inside the distance it needs to stop. 📐 <c>ir-incident-medics</c>: the second
        /// ambulance rolled over the casualty the police had carried to the collection point. The dead do not hold it.
        /// </summary>
        public static bool ManDownAhead(EntityRepository world, Entity vehicle)
        {
            if (!world.IsComponentTypeRegistered<CarKinem.Core.VehicleParams>() || !world.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>()
                || !world.HasComponent<CarKinem.Core.VehicleParams>(vehicle)) return false;
            var t = world.GetComponentRO<SimTransform>(vehicle);
            var f = Vector3.Transform(Vector3.UnitX, t.Rotation);
            var way = Vector2.Normalize(new Vector2(f.X, f.Y));
            var here = new Vector2(t.Position.X, t.Position.Y);
            ref readonly var hull = ref world.GetComponentRO<CarKinem.Core.VehicleParams>(vehicle);
            float speed = world.IsComponentTypeRegistered<SimVelocity>() && world.HasComponent<SimVelocity>(vehicle) ? world.GetComponentRO<SimVelocity>(vehicle).Linear.Length() : 0f;
            float reach = 0.5f * hull.Length + ManDownRoomM + speed * speed / (2f * WreckBrake);
            foreach (var e in Wrecks(world))
            {
                if (world.GetComponentRO<CarKinem.Core.VehicleParams>(e).Class != CarKinem.Core.VehicleClass.Pedestrian) continue;
                var at = world.GetComponentRO<SimTransform>(e).Position;
                var d = new Vector2(at.X, at.Y) - here;
                float along = Vector2.Dot(d, way);
                if (along <= 0f || along > reach || MathF.Abs(d.X * way.Y - d.Y * way.X) > 0.5f * hull.Width + ManDownBesideM) continue;
                if (world.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>() && world.HasComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(e)) continue;
                var hurt = Fdp.Toolkit.Combat.Injury.StateOf(world, e);
                if (hurt == Fdp.Toolkit.Combat.InjuryState.Incapacitated || (hurt == Fdp.Toolkit.Combat.InjuryState.Wounded && WaitsForHelp(world, e))) return true;
            }
            return false;
        }

        /// <summary>⭐ <c>CE-16046</c> — a wounded CIVILIAN who stands: he waits to be treated and steps aside for nobody (CE-18124, the walker's half of this rule), so the vehicle that comes for him stops short of him.
        /// 📐 ir-incident-medics: the called-in ambulance drove over the walking wounded man at 160 s. One who walks gives way as ever.</summary>
        private static bool WaitsForHelp(EntityRepository world, Entity man)
            => world.IsComponentTypeRegistered<Fdp.Toolkit.Civilians.CivilianState>() && world.HasComponent<Fdp.Toolkit.Civilians.CivilianState>(man) && Standing(world, man);

        /// <summary>⭐ <c>CE-18118</c> — the room two waiting vehicles leave between them (m, bumper to bumper).</summary>
        public const float QueueGapM = 2.5f;

        /// <summary>
        /// ⭐ <c>CE-18118</c> — one of OUR vehicles stands right in front of <paramref name="vehicle"/>, on its line: the one it queues behind at the rendezvous. ⛔ Never a car of the traffic: that
        /// queue is SUMO's. 📐 Every vehicle of an incident is sent to the same point, and two ambulances waited 0.9 m apart, one inside the other.
        /// </summary>
        public static bool QueueAhead(EntityRepository world, Entity vehicle)
        {
            if (!world.IsComponentTypeRegistered<CarKinem.Core.VehicleParams>() || !world.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>()
                || !world.HasComponent<CarKinem.Core.VehicleParams>(vehicle)) return false;
            var t = world.GetComponentRO<SimTransform>(vehicle);
            var f = Vector3.Transform(Vector3.UnitX, t.Rotation);
            var way = Vector2.Normalize(new Vector2(f.X, f.Y));
            var here = new Vector2(t.Position.X, t.Position.Y);
            float half = 0.5f * world.GetComponentRO<CarKinem.Core.VehicleParams>(vehicle).Length;
            foreach (var e in Wrecks(world))
            {
                if (e == vehicle || world.HasComponentByTypeId(e, GlobalComponentIds.TrafficCar) || !Standing(world, e)) continue;
                if (world.GetComponentRO<CarKinem.Core.VehicleParams>(e).Class is CarKinem.Core.VehicleClass.Pedestrian or CarKinem.Core.VehicleClass.Quadruped) continue;
                var at = world.GetComponentRO<SimTransform>(e).Position;
                var d = new Vector2(at.X, at.Y) - here;
                float along = Vector2.Dot(d, way);
                if (along > 0f && along <= half + 0.5f * world.GetComponentRO<CarKinem.Core.VehicleParams>(e).Length + QueueGapM && MathF.Abs(d.X * way.Y - d.Y * way.X) <= WreckBesideM) return true;
            }
            return false;
        }

        internal static bool Standing(EntityRepository world, Entity e)
            => !world.IsComponentTypeRegistered<SimVelocity>() || !world.HasComponent<SimVelocity>(e) || world.GetComponentRO<SimVelocity>(e).Linear is var v && v.X * v.X + v.Y * v.Y < 0.25f;   // ⭐ over the ground: 📐 a blown-up car kept a vertical 0.51 m/s and was "driving"

        /// <summary>The police car this near its stand (m), queue or no queue in front of it, closes the lane: the queue passes and frees the stand.</summary>
        public const float LaneClosureNearM = 40f;

        /// <summary>
        /// ⭐⭐ <c>CE-13364</c> — the accident's <see cref="OrderCordon"/>: the police lead's group closes the wrecks' lane (<see cref="BehaviorNames.CloseLane"/>), ONCE, from before
        /// its own car's stand to past the ambulance's.
        /// </summary>
        public static void OrderLaneClosure(ref IncidentBook book, int slot, Entity self, EntityRepository world)
        {
            ref var picture = ref book.Slots[slot];
            if (!world.HasComponent<UnitRoster>(self)) return;
            if (picture.Kind != IncidentKind.TrafficAccident || picture.PoliceLeadNetId == 0 || picture.LaneWay == Vector2.Zero) return;
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            for (int i = 0; i < roster.Count; i++)
            {
                var g = roster.SubordinateEntities[i];
                if (g.IsNull || !world.IsAlive(g) || CommandPictureOps.NetIdOf(world, g) != picture.PoliceLeadNetId) continue;
                var v = SupportCommandBehavior.CarOf(world, g);
                if (v.IsNull || !world.HasComponent<SimTransform>(v)) return;
                int unit = CommandPictureOps.NetIdOf(world, v);
                var at = world.GetComponentRO<SimTransform>(v).Position;
                if (Vector2.Distance(new Vector2(at.X, at.Y), StandOf(world, v, EmergencyService.Police, in picture) is var stand ? new Vector2(stand.X, stand.Y) : default) > LaneClosureNearM) return;
                if (picture.Ordered(unit, IncidentOrders.GaveLaneClosure) && CommandOrders.LastOrder(world, self, g, out var behaviour, out _) && behaviour == BehaviorNames.CloseLane) return;   // once per incident
                picture.Give(unit, IncidentOrders.GaveLaneClosure);
                picture.LastOrderAt = CommandPictureOps.Now(world);
                var way = new Vector3(picture.LaneWay.X, picture.LaneWay.Y, 0f);
                CommandOrders.Assign(world, self, g, BehaviorNames.CloseLane, JsonSerializer.Serialize(new CloseLaneParamsJsonDto
                {
                    From = picture.PoliceStand - way * LaneClosedBeyondM, To = picture.AmbulanceStand + way * LaneClosedBeyondM,
                }, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed), newOrder: true);
                return;
            }
        }

        /// <summary>The query's best answer, when it has one.</summary>
        private static void Best(EntityRepository world, Entity child, ref Vector3 place)
        {
            if (!world.HasComponent<EqsCognitiveBuffer>(child)) return;
            var buffer = world.GetComponentRO<EqsCognitiveBuffer>(child);
            if (!buffer.IsReady || buffer.Count <= 0) return;
            var r = buffer.GetSpanRO()[0];
            place = new Vector3(r.PositionX, r.PositionY, r.PositionZ);
        }

        /// <summary>The answer nearest <paramref name="to"/>, keeping clear of <paramref name="taken"/>; unchanged when there is none.</summary>
        private static void Nearest(EntityRepository world, Entity child, Vector3 to, Vector3? taken, ref Vector3 place)
        {
            if (!world.HasComponent<EqsCognitiveBuffer>(child)) return;
            var buffer = world.GetComponentRO<EqsCognitiveBuffer>(child);
            if (!buffer.IsReady) return;
            var answers = buffer.GetSpanRO();
            float best = float.MaxValue;
            for (int i = 0; i < buffer.Count && i < answers.Length; i++)
            {
                var at = new Vector3(answers[i].PositionX, answers[i].PositionY, answers[i].PositionZ);
                if (taken is { } t && Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(t.X, t.Y)) < StandSeparationMetres) continue;
                float d = Vector2.DistanceSquared(new Vector2(at.X, at.Y), new Vector2(to.X, to.Y));
                if (d < best) { best = d; place = at; }
            }
        }

        /// <summary>The roster's station nearest <paramref name="to"/>, of <paramref name="service"/> (null = any), or Null.</summary>
        public static Entity StationNear(EntityRepository world, Entity self, EmergencyService? service, Vector3 to)
        {
            var found = Entity.Null;
            if (!world.HasComponent<UnitRoster>(self)) return found;
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            float best = float.MaxValue;
            for (int i = 0; i < roster.Count; i++)
            {
                var a = roster.SubordinateEntities[i];
                if (a.IsNull || !world.IsAlive(a) || !world.HasComponent<SimTransform>(a) || !CombatTkb.TryGetTemplate(world, a, out var t)) continue;
                var station = t.GetDescriptor<StationDto>();
                if (station == null || (service != null && station.Service != service)) continue;
                var at = world.GetComponentRO<SimTransform>(a).Position;
                float d = Vector2.DistanceSquared(new Vector2(at.X, at.Y), new Vector2(to.X, to.Y));
                if (d < best) { best = d; found = a; }
            }
            return found;
        }

        /// <summary>Where the vehicle goes afterwards: the nearest station of its service in the roster, else where it stands now.</summary>
        public static Vector3 HomeOf(EntityRepository world, Entity self, Entity vehicle)
        {
            Vector3 at = world.HasComponent<SimTransform>(vehicle) ? world.GetComponentRO<SimTransform>(vehicle).Position : default;
            var station = StationNear(world, self, SupportCommandBehavior.ServiceOf(world, vehicle)?.Service, at);
            return station.IsNull ? at : world.GetComponentRO<SimTransform>(station).Position;
        }

        /// <summary>A stand farther than this from every road is off the road (m): a park, a yard.</summary>
        public const float OffRoadM = 25f;

        /// <summary>
        /// ⭐⭐ <c>CE-13425</c> — where a small incident's vehicle drives in the traffic: to its stand, and when that is OFF the road, to the scene's place on the road, from where it drives in by itself.
        /// 📐 <c>lc-showcase-buffalo</c>: the stand 90 m inside a park; the traffic led the police car round the block for four minutes, for it can only ever end on a lane.
        /// </summary>
        public static Vector3 FirstStop(EntityRepository world, in IncidentPicture picture, Vector3 stand)
        {
            var holder = Fdp.Toolkit.Spatial.Eqs.RoadWalk.HolderOf(world);
            if (holder == null || picture.HasRvp == 0) return stand;
            using var lease = holder.Borrow();
            var roads = lease.Value;
            if (!roads.Segments.IsCreated || roads.Segments.Length == 0 || !roads.GridHead.IsCreated) return stand;
            var (segment, _, off) = global::CarKinem.Road.RoadGraphNavigator.FindClosestRoadPoint(new Vector2(stand.X, stand.Y), roads);
            return segment < 0 || off > OffRoadM ? picture.Rvp : stand;
        }

        /// <summary>Orders <paramref name="vehicle"/> its run to the incident: police called in at once, anyone else once the incident is Working.</summary>
        public static void Run(EntityRepository world, Entity self, Entity vehicle, EmergencyService service, ref IncidentPicture picture)
        {
            // ⭐⭐ CE-13370 — each vehicle its OWN place, kept for the whole incident (a call-in orders the same one again); none free ⇒ the shared point, where it queues behind the others
            ref var places = ref picture;
            int id = CommandPictureOps.NetIdOf(world, vehicle);
            picture.Give(id);   // ⭐ CE-13432 (D-3) — the incident's unit from now
            picture.LastOrderAt = CommandPictureOps.Now(world);
            bool armed = service == EmergencyService.ArmedResponse;   // ⭐ CE-13391 — it stands where the police do, and leaves once its team is back
            if (armed) service = EmergencyService.Police;
            bool off = StandsOff(service, in picture);   // ⭐ CE-13391
            if (off && !armed) places.Stands.Release(id);   // the patrols wait out of it and ring the place on foot; the stand near it is the armed team's
            int own = off ? armed ? places.Stands.TakeThisSide(id, picture.Point, StandOffM, HomeOf(world, self, vehicle)) : -1 : places.Stands.Take(id, service), waits = places.Waiting.Take(id, service);
            var stand = own >= 0 ? places.Stands.At[own] : service == EmergencyService.Police ? picture.PoliceStand : picture.AmbulanceStand;
            // ⭐ CE-13391 · ⭐⭐ CE-13434 — and so does one for whom no stand is left. ⛔ Never another's: 📐 the user's run of lc-showcase-square: (710, 400) was given to two ambulances and (720, 400) to two police cars, and they jammed
            bool noStand = own < 0 && (off || places.Stands.Count > 0);
            if (noStand) stand = waits >= 0 ? places.Waiting.At[waits] : picture.Rvp;
            bool waitsForStand = noStand && !off && service == EmergencyService.Ambulance;   // it is called in when one is free (CallIn)
            if (waitsForStand) { places.AmbulancesCalledIn = 0; places.AmbulancesWaiting = 0; }   // CallIn looks once, then again whenever a stand is free
            var rvp = IncidentPictureOps.IsSmall(picture.Kind) ? FirstStop(world, in picture, stand) : waits >= 0 ? places.Waiting.At[waits] : picture.Rvp;   // ⭐ CE-13364 — straight to its stand
            var order = new EmergencyRunOrder
            {
                Rvp = rvp,
                Stand = stand,
                ExitRoad = rvp,
                Home = HomeOf(world, self, vehicle),
                CalledIn = !waitsForStand && (service == EmergencyService.Police || picture.State >= IncidentState.Working || IncidentPictureOps.IsSmall(picture.Kind)) ? 1 : 0,   // ⭐ CE-13364 — nobody waits outside an accident
                // ⭐ CE-13355 (§21.8) — an ambulance holds its stand until a casualty is aboard (CE-13330): 📐 the HQ's run left it unset, so it drove off empty
                WaitsForCasualty = service == EmergencyService.Ambulance ? (byte)1 : (byte)0,
                // ⭐ the police car STAYS (CE-13364 at an accident, CE-15046 at every incident): 📐 without it the car reached its stand and drove home the next tick, its officers aboard
                //   (ir-incident-medics: the casualty 20 m from it bled out)
                HoldsStand = service == EmergencyService.Police && !armed && !IncidentPictureOps.OfficersJob(picture.Kind) ? (byte)1 : (byte)0,
                // ⭐ CE-13375 (D4) — at an arrest it leaves once its officer got out and is back, the prisoner seated
                WaitsForCrew = service == EmergencyService.Police && (armed || IncidentPictureOps.OfficersJob(picture.Kind)) ? (byte)1 : (byte)0,
            };
            if (picture.Kind == IncidentKind.TrafficAccident && picture.LaneWay != Vector2.Zero)
            {
                order.RoundFrom = picture.WreckRear; order.RoundTo = picture.WreckFront;
                order.RoundStep = new Vector3(-picture.LaneWay.Y, picture.LaneWay.X, 0f) * CloseLaneBehavior.DefaultShiftM;   // the oncoming lane
            }
            CommandOrders.Assign(world, self, vehicle, BehaviorNames.EmergencyRun,
                JsonSerializer.Serialize(order, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed), newOrder: true);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13361</c> (IR-14; the handoff's SCOPE) — the incident PUBLISHES its CCS: once the scene plan has answered it, a Point marker named
        /// <c>CCS &lt;incident&gt;</c> is created there through the ONE creation path (transient, its id derived from the HQ's), ONCE — so the walking wounded's
        /// own walk to a collection point (<c>FindCollectionPoint</c>, CE-13313) finds it. ⛔ No incident ⇒ no marker ⇒ every other scenario as today.
        /// </summary>
        public static void PublishCcs(ref IncidentPicture picture, Entity self, EntityRepository world)
        {
            if (!world.Bus.IsRegisteredManaged<Fdp.Toolkit.NetworkSpawning.Events.EntityCreationRequest>()) return;
            if (picture.HasCcs == 0 || picture.CcsPublished != 0) return;
            if (picture.Kind == IncidentKind.ManDown) return;   // ⭐ CE-16046 — one man where he lies: nobody is collected (and if it turns out to be a blast, the CCS is planned again round it)
            picture.CcsPublished = 1;
            var at = picture.Ccs;
            string name = "CCS " + picture.Id.ToString(System.Globalization.CultureInfo.InvariantCulture);
            System.Guid asker = world.IsComponentTypeRegistered<Fdp.Toolkit.Scenario.EntityGuid>() && world.HasComponent<Fdp.Toolkit.Scenario.EntityGuid>(self)
                ? world.GetComponentRO<Fdp.Toolkit.Scenario.EntityGuid>(self).Value : System.Guid.Empty;
            var guid = Fdp.Toolkit.Scenario.EntityGuidDerivation.Derive(asker, "ccs:" + name);
            var components = new System.Collections.Generic.List<object>
            {
                new Fdp.Toolkit.Scenario.EntityGuid(guid), new EntityInfo { Name = name, ForceId = ForceId.Neutral },
                new SimTransform { Position = at, Rotation = Quaternion.Identity },
            };
            Objectives.RuleAfterPhase.Run(world, self, w => w.Bus.PublishManaged(new Fdp.Toolkit.NetworkSpawning.Events.EntityCreationRequest
            {
                RequestId = System.Guid.NewGuid(),
                OwnerAppInstanceId = Hrot.Core.Network.EntityCreationRouting.DefaultEntityCreationRequestProcessor,
                TkbType = (TkbTypeId)Hrot.Map.Common.TkbEntityTypes.Point,
                InitType = Fdp.Toolkit.Replication.ReliableInitType.None,
                IsTransient = true,   // SR-171: the incident is saved, never what it raised
                InitialComponents = components,
            }));
        }

        /// <summary>A police vehicle within this (m) of its police stand is on it: its crew is ordered to ring the scene.</summary>
        public const float CordonStandM = 10f;

        /// <summary>
        /// ⭐⭐ <c>CE-3928</c> ① (📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §3: <i>HQ -&gt;&gt; Pol: SecureScene</i> … <i>Pol -&gt;&gt; HQ: scene secure</i>) — once
        /// the incident is Securing and the police LEAD's vehicle stands at its police stand, the HQ orders that police GROUP <see cref="BehaviorNames.SecureScene"/> round the
        /// incident's point, ONCE (its last order already a cordon ⇒ nothing sent). The group's scene-secure report (<c>SecureSceneBehavior</c>, a progress report) is what moves the
        /// incident to Working (<c>IncidentMachine</c>) — and the staged ambulances are called in. 📐 Before: nothing in production ordered a cordon, so Securing ended only by the
        /// 120 s standoff (<c>ir-dispatch</c>: the ambulance stood at its RVP to the end).
        /// </summary>
        public static void OrderCordon(ref IncidentBook book, int slot, Entity self, EntityRepository world, SimInstant now)
        {
            ref var picture = ref book.Slots[slot];
            if (picture.State != IncidentState.Securing || picture.PoliceLeadNetId == 0 || picture.HasPoliceStand == 0 || !world.HasComponent<UnitRoster>(self)) return;
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            for (int i = 0; i < roster.Count; i++)
            {
                var g = roster.SubordinateEntities[i];
                if (g.IsNull || !world.IsAlive(g) || CommandPictureOps.NetIdOf(world, g) != picture.PoliceLeadNetId) continue;
                var v = SupportCommandBehavior.CarOf(world, g);
                if (v.IsNull || !world.HasComponent<SimTransform>(v)) return;
                var at = world.GetComponentRO<SimTransform>(v).Position;
                // ⭐ CE-13387 — the police CALL comes first: a free car cordoned before it is answered is busy by then, and the HQ launches a second one (ir-patrol-finds)
                if (SupportCommandBehavior.PoliceCallPending(world, self, slot) && !CommandOrders.Busy(world, self, v)) return;
                if (!AtItsStand(world, v, at, EmergencyService.Police, CordonStandM, ref picture, now)) return;
                int unit = CommandPictureOps.NetIdOf(world, v);
                if (picture.Ordered(unit, IncidentOrders.GaveCordon) && CommandOrders.LastOrder(world, self, g, out var behaviour, out _) && behaviour == BehaviorNames.SecureScene) return;   // once per incident
                picture.Give(unit, IncidentOrders.GaveCordon);
                picture.LastOrderAt = now;
                for (int seat = 0; VehicleRiders.Next(world, v, ref seat, out var rider);)   // ⭐ S3 — who the cordon takes out of the car
                    if (!Fdp.Toolkit.Civilians.CustodyRules.InCustody(world, rider)) picture.Sent(rider, unit);
                var scene = picture.Point;
                // ⭐ CE-13360 (R-4466) — the INCIDENT cordon carries the first-aid step and the CCS (the rendezvous until the plan answers one)
                var ccs = picture.HasCcs != 0 ? picture.Ccs : picture.Rvp;
                string json = string.Create(System.Globalization.CultureInfo.InvariantCulture,
                    $"{{\"scene\":[{scene.X:R},{scene.Y:R},{scene.Z:R}],\"firstAid\":true{(picture.ShotsFired != 0 && picture.Secure == 0 ? ",\"inner\":80" : "")},\"ccs\":[{ccs.X:R},{ccs.Y:R},{ccs.Z:R}]}}");
                CommandOrders.Assign(world, self, g, BehaviorNames.SecureScene, json, newOrder: true);
                return;
            }
        }

        /// <summary>An ambulance within this (m) of its stand is on it: its crew get out and work the scene.</summary>
        public const float MedicStandM = 10f;

        /// <summary>
        /// ⭐⭐ <c>CE-13375</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md § CE-13375, D7) — at an ARREST incident, once a police car stands on its stand, every
        /// rider but the driver (and but a man in custody) is ordered <see cref="BehaviorNames.Arrest"/> at the incident, with that car, ONCE.
        /// </summary>
        public static void OrderArrest(ref IncidentBook book, int slot, Entity self, EntityRepository world, SimInstant now)
        {
            ref var picture = ref book.Slots[slot];
            if (!world.HasComponent<UnitRoster>(self)) return;
            // ⭐⭐ CE-16046 (R-4466, police first aid) — a man down: the patrol that is with him does not sit and watch, its officer gets out and TREATS him till the ambulance comes (the medic's own
            //   behaviour without a vehicle: he only treats). 📐 lc-showcase-patrol-notices: the car stood 5 m from the man from 20 s on and he bled to death at 117 s
            bool aid = picture.Kind == IncidentKind.ManDown;
            if (!(aid || IncidentPictureOps.OfficersJob(picture.Kind)) || picture.State < IncidentState.Working || picture.HasPoliceStand == 0) return;
            string job = aid ? BehaviorNames.MedicalResponse : picture.Kind == IncidentKind.Disturbance ? BehaviorNames.BreakUpFight : picture.Kind == IncidentKind.DangerousAnimal ? BehaviorNames.AnimalControl /* CE-13379 */ : BehaviorNames.Arrest;   // ⭐ CE-13378
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            for (int i = 0; i < roster.Count; i++)
            {
                var g = roster.SubordinateEntities[i];
                if (g.IsNull || !world.IsAlive(g) || SupportCommandBehavior.KindOf(world, g) != SupportAsset.Police) continue;
                var v = SupportCommandBehavior.CarOf(world, g);
                if (v.IsNull || !CombatLife.IsAlive(world, v) || !world.HasComponent<SimTransform>(v)) continue;
                int unit = CommandPictureOps.NetIdOf(world, v);
                if (book.HeldElsewhere(slot, unit)) continue;   // ⭐ CE-13432 — another incident's
                // ⭐⭐ CE-13465 (Everyday Calls §17.3c) — its officer reported a LARGE animal: his car follows it, he stays aboard
                if (picture.LargeAnimal != 0 && picture.Ordered(unit, IncidentOrders.GaveArrest))
                {
                    if (picture.Ordered(unit, IncidentOrders.GaveFollow)) continue;
                    CommandOrders.Assign(world, self, v, BehaviorNames.FollowAnimal, string.Create(System.Globalization.CultureInfo.InvariantCulture,
                        $"{{\"scene\":[{picture.Point.X:R},{picture.Point.Y:R},{picture.Point.Z:R}]}}"), newOrder: true);
                    picture.Give(unit, IncidentOrders.GaveFollow);
                    picture.LastOrderAt = now;
                    continue;
                }
                var at = world.GetComponentRO<SimTransform>(v).Position;
                if (!AtItsStand(world, v, at, EmergencyService.Police, PoliceStandM, ref picture, now) || !Standing(world, v)) continue;
                var scene = picture.Point;
                string json = string.Create(System.Globalization.CultureInfo.InvariantCulture,
                    $"{{\"scene\":[{scene.X:R},{scene.Y:R},{scene.Z:R}]{(aid ? "" : ",\"vehicle\":" + CommandPictureOps.NetIdOf(world, v).ToString(System.Globalization.CultureInfo.InvariantCulture))}{(picture.Kind is IncidentKind.ArmedMan or IncidentKind.Theft ? $",\"hunt\":true,\"look\":{LookOf(world, picture.SuspectNetId)}{(BagOf(world, picture.SuspectNetId) ? ",\"bag\":true" : "")}{(picture.StolenCarNetId != 0 ? ",\"car\":" + picture.StolenCarNetId.ToString(System.Globalization.CultureInfo.InvariantCulture) : "") /* CE-13491 */}" : "")}}}");
                bool given = picture.Ordered(unit, IncidentOrders.GaveArrest);
                for (int seat = 0; VehicleRiders.Next(world, v, ref seat, out var man);)
                {
                    if (IsDriver(world, v, man) || Fdp.Toolkit.Civilians.CustodyRules.InCustody(world, man)) continue;
                    if (given && CommandOrders.LastOrder(world, self, man, out var last, out _) && last == job) continue;   // once per incident
                    CommandOrders.Assign(world, self, man, job, json, newOrder: true);
                    picture.Sent(man, unit);
                    picture.LastOrderAt = now;
                }
                picture.Give(unit, IncidentOrders.GaveArrest);   // ⭐ S3 — its officer's step is reached, whoever could take it
            }
        }

        /// <summary>⭐⭐ <c>CE-13396</c> — what the caller told of the man he saw: a DESCRIPTION goes to the officer, ⛔ never the man himself.</summary>
        /// <summary>⭐ <c>CE-3945</c> — the man the callers described holds somebody's bag: a robbery, whose proof is the bag.</summary>
        private static bool BagOf(EntityRepository world, int netId)
            => netId != 0 && world.HasSingletonManaged<Fdp.Toolkit.Replication.Services.NetworkEntityMap>()
               && world.GetSingletonManaged<Fdp.Toolkit.Replication.Services.NetworkEntityMap>()!.TryGetEntity(netId, out var man) && ArrestBehavior.HasSomebodysBag(world, man);

        private static uint LookOf(EntityRepository world, int netId)
            => netId != 0 && world.HasSingletonManaged<Fdp.Toolkit.Replication.Services.NetworkEntityMap>()
               && world.GetSingletonManaged<Fdp.Toolkit.Replication.Services.NetworkEntityMap>()!.TryGetEntity(netId, out var man) ? SuspectLook.Of(world, man) : 0u;

        /// <summary>⭐ <c>CE-13391</c> — a car of the emergency services standing in a unit's roster (its transport): ⛔ not a person, which is asked first (a play asks this of every man, every tick).</summary>
        internal static bool IsServiceVehicle(EntityRepository world, Entity e)
            => world.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.CarrierSeats>() && world.HasComponent<Fdp.Toolkit.Behavior.Components.CarrierSeats>(e)
               && !Fdp.Toolkit.Behavior.Embarkation.IsPersonCarrier(world, e) && SupportCommandBehavior.ServiceOf(world, e) != null;

        /// <summary>
        /// ⭐⭐ <c>CE-13391</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §15) — once the armed response vehicle stands at its stand, its GROUP is ordered <see cref="BehaviorNames.ArmedResponse"/>
        /// at the incident, once.
        /// </summary>
        public static void OrderArmedResponse(ref IncidentBook book, int slot, Entity self, EntityRepository world, SimInstant now)
        {
            ref var picture = ref book.Slots[slot];
            if (!world.HasComponent<UnitRoster>(self) || picture.ShotsFired == 0) return;
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            if (picture.PulledBack == 0 && Ready(in picture))   // ⭐ the cars that came before the first shot was called in: away from it
            {
                picture.PulledBack = 1;
                RunAgain(world, self, in roster, SupportAsset.Police, EmergencyService.Police, ref picture);
            }
            for (int i = 0; i < roster.Count; i++)
            {
                var g = roster.SubordinateEntities[i];
                if (g.IsNull || !world.IsAlive(g) || SupportCommandBehavior.KindOf(world, g) != SupportAsset.ArmedResponse) continue;
                var v = SupportCommandBehavior.VehicleOf(world, g);
                if (v.IsNull || !world.HasComponent<SimTransform>(v)) continue;
                int unit = CommandPictureOps.NetIdOf(world, v);
                if (book.HeldElsewhere(slot, unit)) continue;   // ⭐ CE-13432 — another incident's
                if (picture.Ordered(unit, IncidentOrders.GaveArmedResponse) && CommandOrders.LastOrder(world, self, g, out var last, out _) && last == BehaviorNames.ArmedResponse) continue;   // once per incident
                var at = world.GetComponentRO<SimTransform>(v).Position;
                if (!AtItsStand(world, v, at, EmergencyService.Police, PoliceStandM, ref picture, now) || !Standing(world, v)) continue;
                CommandOrders.Assign(world, self, g, BehaviorNames.ArmedResponse, JsonSerializer.Serialize(new ArmedResponseParamsJsonDto
                {
                    Scene = new Fdp.Toolkit.Replication.PointLink(new Fdp.Core.WorldPoint(picture.Point.X, picture.Point.Y, picture.Point.Z)),
                }, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed), newOrder: true);
                picture.Give(unit, IncidentOrders.GaveArmedResponse);
                picture.LastOrderAt = now;
            }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-16046</c> — the incident was RAISED and its scene is planned again: every police car and ambulance already sent is sent again, to its new place. ⛔ Not an ambulance with a casualty
        /// aboard: it drives on to the hospital. Once.
        /// </summary>
        public static void SendAgain(ref IncidentBook book, int slot, Entity self, EntityRepository world)
        {
            ref var picture = ref book.Slots[slot];
            if (!world.HasComponent<UnitRoster>(self) || picture.Raised != 1 || !Ready(in picture)) return;
            picture.Raised = 2;
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            RunAgain(world, self, in roster, SupportAsset.Police, EmergencyService.Police, ref picture);
            RunAgain(world, self, in roster, SupportAsset.Ambulance, EmergencyService.Ambulance, ref picture);
        }

        /// <summary>Every vehicle of <paramref name="kind"/> whose last order is a run is given its run anew, to the picture's places as they are now.</summary>
        private static void RunAgain(EntityRepository world, Entity self, in UnitRoster roster, SupportAsset kind, EmergencyService service, ref IncidentPicture picture)
        {
            for (int i = 0; i < roster.Count; i++)
            {
                var g = roster.SubordinateEntities[i];
                if (g.IsNull || !world.IsAlive(g) || SupportCommandBehavior.KindOf(world, g) != kind) continue;
                var car = SupportCommandBehavior.CarOf(world, g);
                if (car.IsNull || !CombatLife.IsAlive(world, car) || !picture.Holds(CommandPictureOps.NetIdOf(world, car)) || !CommandOrders.LastOrder(world, self, car, out var run, out _) || run != BehaviorNames.EmergencyRun) continue;
                if (service == EmergencyService.Ambulance && EmergencyRunBehavior.CarriesCasualty(world, car)) continue;
                Run(world, self, car, service, ref picture);
            }
        }

        public static bool IsDriver(EntityRepository world, Entity vehicle, Entity man)
        {
            if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.CarrierSeats>() || !world.HasComponent<Fdp.Toolkit.Behavior.Components.CarrierSeats>(vehicle)
                || !world.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>() || !world.HasComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(man)) return false;
            int seat = world.GetComponentRO<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(man).Seat;
            return world.GetComponentRO<Fdp.Toolkit.Behavior.Components.CarrierSeats>(vehicle).Roles[seat] == Fdp.Toolkit.Behavior.Components.SeatRole.Driver;
        }

        /// <summary>⭐ <c>CE-13375</c> — a police car this near its stand (m) lets its officer out.</summary>
        public const float PoliceStandM = 10f;

        /// <summary>⭐ <c>CE-13364</c> — a standing ambulance this near a traffic accident lets its crew out, on its stand or not (m).</summary>
        public const float AccidentCrewOutM = 18f;

        /// <summary>
        /// ⭐⭐ <c>CE-13355</c> (📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §3: <i>HQ -&gt;&gt; Amb: MedicalResponse</i>; §21.8) — once an
        /// ambulance the HQ called in stands at its ambulance stand, its CREW (every live rider) are ordered out (<see cref="BehaviorNames.Disembark"/>), then,
        /// once out, <see cref="BehaviorNames.MedicalResponse"/> round the incident point with THEIR OWN ambulance as the vehicle: the first man a medic
        /// treats while it is still empty he stretchers aboard, and the run (<c>WaitsForCasualty</c>) takes them to the hospital. Each order ONCE (the
        /// HQ's last order to him). 📐 Before: nothing outside the scenarios ordered a medic — every scenario authored its own.
        /// </summary>
        public static void OrderMedics(ref IncidentBook book, int slot, Entity self, EntityRepository world, SimInstant now)
        {
            ref var picture = ref book.Slots[slot];
            if (!world.HasComponent<UnitRoster>(self)) return;
            if (picture.State < IncidentState.Working || picture.HasAmbulanceStand == 0) return;
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            for (int i = 0; i < roster.Count; i++)
            {
                var g = roster.SubordinateEntities[i];
                if (g.IsNull || !world.IsAlive(g) || SupportCommandBehavior.KindOf(world, g) != SupportAsset.Ambulance) continue;
                var v = SupportCommandBehavior.CarOf(world, g);
                if (v.IsNull || !CombatLife.IsAlive(world, v) || !world.HasComponent<SimTransform>(v)) continue;
                int unit = CommandPictureOps.NetIdOf(world, v);
                if (book.HeldElsewhere(slot, unit)) continue;   // ⭐ CE-13432 — another incident's
                var at = world.GetComponentRO<SimTransform>(v).Position;
                // ⭐ CE-13364 — at an accident they get out where it first stands beside the wrecks: 📐 it stood 11 m from the hurt man and drove on to its stand past the wrecks for 10 s,
                //   its crew aboard, and he bled out 2 s short
                bool beside = picture.Kind == IncidentKind.TrafficAccident && Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(picture.Point.X, picture.Point.Y)) <= AccidentCrewOutM;
                if (!beside && !AtItsStand(world, v, at, EmergencyService.Ambulance, MedicStandM, ref picture, now)) continue;
                if (!Standing(world, v)) continue;   // ⭐ CE-13364 — driving past its stand is not being on it
                var scene = picture.Point;
                var ccs = picture.HasCcs != 0 ? picture.Ccs : scene;   // ⭐ CE-13362 — the men waiting at the CCS are loaded first
                string json = string.Create(System.Globalization.CultureInfo.InvariantCulture,
                    $"{{\"scene\":[{scene.X:R},{scene.Y:R},{scene.Z:R}],\"vehicle\":{CommandPictureOps.NetIdOf(world, v)},\"ccs\":[{ccs.X:R},{ccs.Y:R},{ccs.Z:R}]}}");   // ⭐ a bare network id (EntityLinkJsonConverter)
                bool given = picture.Ordered(unit, IncidentOrders.GaveMedics);
                for (int seat = 0; VehicleRiders.Next(world, v, ref seat, out var man);)
                {
                    // a casualty aboard is no medic
                    if (Fdp.Toolkit.Combat.Injury.StateOf(world, man) is Fdp.Toolkit.Combat.InjuryState.Incapacitated or Fdp.Toolkit.Combat.InjuryState.Wounded) continue;
                    if (given && CommandOrders.LastOrder(world, self, man, out var last, out _) && last == BehaviorNames.MedicalResponse) continue;   // once per incident
                    CommandOrders.Assign(world, self, man, BehaviorNames.MedicalResponse, json, newOrder: true);   // ⭐ he gets out himself (MedicalResponse's first step)
                    picture.Sent(man, unit);
                    picture.LastOrderAt = now;
                }
                picture.Give(unit, IncidentOrders.GaveMedics);   // ⭐ S3 — its medics' step is reached
            }
        }

        /// <summary>How far a responder on scene sees a fire from its vehicle, and how near the incident point the fire is (m).</summary>
        public const float FireSightM = 60f;

        /// <summary>
        /// ⭐⭐ <c>CE-13356</c> (SD-12, closing Water_Jets F-5's first cut) — a responder of the HQ standing on scene (its vehicle within
        /// <see cref="FireSightM"/> of the incident point) that SEES a burning room near the point REPORTS it: a <c>FireService</c> request from that
        /// responder's group to the HQ, through the one report path (<c>ReportInjection</c>, as <c>RaiseRequest</c> does), ONCE per incident.
        /// ⛔ Never an HQ that knows every fire (F-5): nobody of its own on scene ⇒ no report.
        /// </summary>
        public static void ReportFire(ref IncidentBook book, int slot, Entity self, EntityRepository world, SimInstant now)
        {
            ref var picture = ref book.Slots[slot];
            if (!world.HasComponent<UnitRoster>(self)
                || !world.Bus.IsRegisteredManaged<SquadReportNotification>()) return;
            if (picture.FireReported != 0 || picture.State < IncidentState.Assessing) return;
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            for (int i = 0; i < roster.Count; i++)
            {
                var g = roster.SubordinateEntities[i];
                if (g.IsNull || !world.IsAlive(g)) continue;
                var v = SupportCommandBehavior.CarOf(world, g);
                if (v.IsNull || !CombatLife.IsAlive(world, v) || !world.HasComponent<SimTransform>(v) || book.HeldElsewhere(slot, CommandPictureOps.NetIdOf(world, v))) continue;
                var at = (Vector3)world.GetComponentRO<SimTransform>(v).Position;
                if (Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(picture.Point.X, picture.Point.Y)) > FireSightM) continue;   // not on scene
                if (!ExtinguishBehavior.PriorityFire(world, now, picture.Point, FireSightM, at, out var fire)) continue;
                if (IncidentPictureOps.NearestOpen(in book, fire) != slot) continue;   // ⭐ CE-13432 — a fire is reported for the incident it is nearest
                picture.FireReported = 1;   // ⭐ a self-write; the report itself goes out after the phase
                var report = new CommandReport { Kind = ReportKind.Request, Subtype = (byte)RequestKind.FireService, At = fire };
                var from = g;
                Objectives.RuleAfterPhase.Run(world, self, w =>
                {
                    if (ReportInjection.InjectTo(w, from, self, report) is { } why) Fdp.Toolkit.ScenarioRules.Actions.ActionFailure.Set(w, self, "the fire report was refused: " + why);
                });
                return;
            }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13499</c> (📄 docs/designs/city-life/DESIGN_Dispatch_Radio.md §5 <c>dr-escalation</c>) — the first of the HQ's crews at a traffic accident nobody was reported hurt in finds somebody hurt there
        /// and asks for an ambulance: a <c>Casevac</c> from that crew's group, through the one report path, ONCE. As <see cref="ReportFire"/>: what nobody of its own sees, the HQ does not know.
        /// </summary>
        public static void ReportHurt(ref IncidentBook book, int slot, Entity self, EntityRepository world, SimInstant now)
        {
            ref var picture = ref book.Slots[slot];
            if (picture.Kind != IncidentKind.TrafficAccident || picture.State < IncidentState.Assessing || picture.Wia != 0 || picture.Casualties > 1 || (picture.HelpAsked & RadioHelp.AskedAmbulance) != 0
                || !world.HasComponent<UnitRoster>(self) || !world.Bus.IsRegisteredManaged<SquadReportNotification>()) return;
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            for (int i = 0; i < roster.Count; i++)
            {
                var g = roster.SubordinateEntities[i];
                if (g.IsNull || !world.IsAlive(g)) continue;
                var v = SupportCommandBehavior.CarOf(world, g);
                if (v.IsNull || !CombatLife.IsAlive(world, v) || !picture.Holds(CommandPictureOps.NetIdOf(world, v)) || !Standing(world, v)) continue;
                var at = (Vector3)world.GetComponentRO<SimTransform>(v).Position;
                if (Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(picture.Point.X, picture.Point.Y)) > FireSightM) continue;   // not on scene
                byte hurt = EmergencyDispatch.HurtHeNoticed(world, v, picture.Point, HurtSightM);
                if (hurt == 0) return;
                DispatchRadio.Asked(ref picture, RadioHelp.AskedAmbulance, CommandPictureOps.NetIdOf(world, g));   // ⭐ a self-write, and the "once"; the report itself goes out after the phase
                picture.LastOrderAt = now;   // it takes a moment to land: the incident does not close under it (it opened a new, major one)
                var report = new CommandReport { Kind = ReportKind.Request, Subtype = (byte)RequestKind.Casevac, At = picture.Point, Count = hurt, Wia = hurt };
                Objectives.RuleAfterPhase.Run(world, self, w =>
                {
                    if (ReportInjection.InjectTo(w, g, self, report) is { } why) Fdp.Toolkit.ScenarioRules.Actions.ActionFailure.Set(w, self, "the report of hurt people was refused: " + why);
                });
                return;
            }
        }

        /// <summary>A crew at an accident sees who is hurt within this of it (m).</summary>
        public const float HurtSightM = 30f;

        /// <summary>
        /// ⭐⭐ <c>CE-13434</c> — a place is free again once its holder is no longer one of the HQ's living vehicles, and a stand once its ambulance has left the scene with a casualty. ⛔ Was: kept for good, so every vehicle that
        /// went home left one stand fewer. Reads the vehicles; writes only the slot of the HQ's own book (R-4212, CE-13432). 0 B.
        /// </summary>
        public static void FreePlaces(ref IncidentPicture picture, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<UnitRoster>(self)) return;
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            for (int k = 0; k < picture.Stands.Count; k++)
                if (picture.Stands.Holder[k] != 0 && !StillNeedsIt(world, in roster, picture.Stands.Holder[k], picture.Stands.At[k])) { picture.Stands.Holder[k] = 0; picture.StoppedSince[k] = SimInstant.Zero; }
            for (int k = 0; k < picture.Waiting.Count; k++)
                if (picture.Waiting.Holder[k] != 0 && !StillNeedsIt(world, in roster, picture.Waiting.Holder[k], null)) picture.Waiting.Holder[k] = 0;
        }

        private static bool StillNeedsIt(EntityRepository world, in UnitRoster roster, int holder, Vector3? stand)
        {
            for (int i = 0; i < roster.Count; i++)
            {
                var g = roster.SubordinateEntities[i];
                if (g.IsNull || !world.IsAlive(g)) continue;
                var v = SupportCommandBehavior.CarOf(world, g);
                if (v.IsNull || CommandPictureOps.NetIdOf(world, v) != holder) continue;
                if (!CombatLife.IsAlive(world, v)) return false;
                if (stand is not { } at || !world.HasComponent<SimTransform>(v)) return true;
                var here = world.GetComponentRO<SimTransform>(v).Position;
                return Vector2.Distance(new Vector2(here.X, here.Y), new Vector2(at.X, at.Y)) <= EmergencyRunBehavior.HeldOnSceneM || !EmergencyRunBehavior.CarriesCasualty(world, v);
            }
            return false;
        }

        private static readonly int SecureSceneHash = BehaviorHash.FromName(BehaviorNames.SecureScene), WatchOrbitHash = BehaviorHash.FromName(BehaviorNames.WatchOrbit),
            RunHash = BehaviorHash.FromName(BehaviorNames.EmergencyRun), EmbarkHash = BehaviorHash.FromName(BehaviorNames.Embark);

        /// <summary>
        /// ⭐⭐ <c>CE-13432</c> S3 (§21.5a D-5) — a closing incident sends home what only holds a place: a cordon is lifted and its men get back in, each parked car goes
        /// home through its <c>EmergencyRun</c>, a helicopter flies to its station. True while something is still to send. ⛔ Not a lane closure: its police stay to keep
        /// the traffic past wrecks nobody can tow yet.
        /// </summary>
        public static bool StandDown(ref IncidentBook book, int slot, Entity self, EntityRepository world, SimInstant now)
        {
            ref var picture = ref book.Slots[slot];
            if (!world.HasComponent<UnitRoster>(self)) return false;
            bool pending = IncidentMachine.Landing(in picture, now);
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            for (int i = 0; i < roster.Count; i++)
            {
                var g = roster.SubordinateEntities[i];
                if (g.IsNull || !world.IsAlive(g)) continue;
                var v = SupportCommandBehavior.CarOf(world, g);
                if (v.IsNull || !CombatLife.IsAlive(world, v)) continue;
                int unit = CommandPictureOps.NetIdOf(world, v);
                if (!picture.Holds(unit) || picture.Ordered(unit, IncidentOrders.GaveLaneClosure)) continue;
                if (IncidentMachine.Runs(world, self, g, BehaviorNames.SecureScene, SecureSceneHash))
                {
                    CommandOrders.Clear(world, self, g, BehaviorNames.SecureScene);
                    picture.LastOrderAt = now;
                    pending = true;
                    continue;   // the men are brought in once the cordon is lifted
                }
                if (SupportCommandBehavior.IsAircraft(world, v))
                {
                    if (!picture.Ordered(unit, IncidentOrders.GaveHome) && IncidentMachine.Runs(world, self, v, BehaviorNames.WatchOrbit, WatchOrbitHash)) { FlyHome(ref picture, self, world, v, unit, now); pending = true; }
                    continue;
                }
                if (BringIn(ref picture, self, world, v, unit, now)) { pending = true; continue; }
                if (picture.Ordered(unit, IncidentOrders.GaveHome)) continue;
                // ⭐ CE-13465 — it followed the animal, so it stands at no stand of the scene: home from where it is. 📐 s6-buffalo: taken for one that "left by itself", it stood there for good
                if (picture.Ordered(unit, IncidentOrders.GaveFollow)) { DriveHome(ref picture, self, world, v, unit, now); pending = true; continue; }
                bool idle = !CommandOrders.Busy(world, self, v);
                if (!idle && !IncidentMachine.Runs(world, self, v, BehaviorNames.EmergencyRun, RunHash)) continue;                       // on another job of its own
                if (!IncidentMachine.OnScene(in picture, world, v, SupportCommandBehavior.KindOf(world, g))) continue;   // it left by itself
                if (IncidentMachine.Transports(world, v)) continue;
                DriveHome(ref picture, self, world, v, unit, now);
                pending = true;
            }
            return pending;
        }

        /// <summary>The men the incident sent out of <paramref name="vehicle"/> are told to get back in; true while one is still on his way.</summary>
        private static bool BringIn(ref IncidentPicture picture, Entity self, EntityRepository world, Entity vehicle, int unit, SimInstant now)
        {
            bool waiting = false;
            for (int i = 0; i < picture.CrewCount; i++)
            {
                if (picture.CrewUnit[i] != unit) continue;
                var man = picture.Crew[i];
                if (!world.IsAlive(man) || !CombatLife.IsAlive(world, man)
                    || Fdp.Toolkit.Combat.Injury.StateOf(world, man) is Fdp.Toolkit.Combat.InjuryState.Incapacitated or Fdp.Toolkit.Combat.InjuryState.Wounded) continue;
                if (world.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>() && world.HasComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(man)) continue;   // he is aboard something
                if (IncidentMachine.Runs(world, self, man, BehaviorNames.Embark, EmbarkHash)) { waiting = true; continue; }
                if (CommandOrders.LastOrder(world, self, man, out var last, out _) && last == BehaviorNames.Embark) continue;   // he was told and did not get in: nobody waits for good
                SquadManeuverRunner.Board(world, self, man, vehicle, 0f);
                picture.LastOrderAt = now;
                waiting = true;
            }
            return waiting;
        }

        /// <summary>A parked car is sent home by the run it is on, from where it stands.</summary>
        private static void DriveHome(ref IncidentPicture picture, Entity self, EntityRepository world, Entity vehicle, int unit, SimInstant now)
        {
            var here = (Vector3)world.GetComponentRO<SimTransform>(vehicle).Position;
            CommandOrders.Assign(world, self, vehicle, BehaviorNames.EmergencyRun, JsonSerializer.Serialize(new EmergencyRunOrder
            {
                Rvp = here, Stand = here, ExitRoad = here, Home = HomeOf(world, self, vehicle), CalledIn = 1,
            }, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed), newOrder: true);
            picture.Give(unit, IncidentOrders.GaveHome);
            picture.LastOrderAt = now;
        }

        /// <summary>A watching helicopter is released to its station.</summary>
        private static void FlyHome(ref IncidentPicture picture, Entity self, EntityRepository world, Entity heli, int unit, SimInstant now)
        {
            var home = HomeOf(world, self, heli);
            home.Z = (float)world.GetComponentRO<SimTransform>(heli).Position.AsVector3.Z;
            CommandOrders.Assign(world, self, heli, BehaviorNames.WatchOrbit, JsonSerializer.Serialize(new WatchOrbitOrder
            {
                Scene = picture.Point, GoHome = 1, Home = home,
            }, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed), newOrder: true);
            picture.Give(unit, IncidentOrders.GaveHome);
            picture.LastOrderAt = now;
        }

        /// <summary>⭐ <c>CE-13432</c> S3 — the slot is freed: a scene-plan ask of its incident still out is dropped.</summary>
        public static void DropSensors(int slot, Entity self, EntityRepository world)
        {
            if (!world.IsComponentTypeRegistered<EqsSensor>()) return;
            foreach (int site in (System.ReadOnlySpan<int>)[RendezvousSite, PoliceStandSite, AmbulanceStandSite, CcsSite])
                if (EqsChildSensor.Find(world, self, site, slot) is { IsNull: false } old) EqsChildSensor.Destroy(world, old);
        }

        /// <summary>⭐ Once the incident is Working, every ambulance the HQ sent to wait at the rendezvous is called in (its order again, CalledIn 1), once. ⭐ <c>CE-13434</c> — one for whom no stand was left
        /// as soon as one is free.</summary>
        public static void CallIn(ref IncidentBook book, int slot, Entity self, EntityRepository world)
        {
            ref var picture = ref book.Slots[slot];
            if (picture.State < IncidentState.Working || picture.AmbulancesCalledIn != 0) return;
            if (picture.AmbulancesWaiting != 0 && !picture.Stands.HasFree(EmergencyService.Ambulance)) return;   // ⭐ CE-13434 — nobody to call in before a stand is free
            picture.AmbulancesCalledIn = 1;
            picture.AmbulancesWaiting = 0;
            if (!world.HasComponent<UnitRoster>(self)) return;
            var json = Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed;
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            for (int i = 0; i < roster.Count; i++)
            {
                var g = roster.SubordinateEntities[i];
                if (g.IsNull || !world.IsAlive(g) || SupportCommandBehavior.KindOf(world, g) != SupportAsset.Ambulance) continue;
                var v = SupportCommandBehavior.CarOf(world, g);
                if (v.IsNull || !CombatLife.IsAlive(world, v) || !picture.Holds(CommandPictureOps.NetIdOf(world, v))
                    || !CommandOrders.LastOrder(world, self, v, out var behaviour, out var sent) || behaviour != BehaviorNames.EmergencyRun) continue;
                var order = JsonSerializer.Deserialize<EmergencyRunOrder>(sent, json);
                if (order.CalledIn != 0) continue;
                if (picture.Stands.Count > 0)   // ⭐ CE-13434
                {
                    int own = picture.Stands.Take(CommandPictureOps.NetIdOf(world, v), EmergencyService.Ambulance);
                    if (own < 0) { picture.AmbulancesCalledIn = 0; picture.AmbulancesWaiting = 1; continue; }
                    order.Stand = picture.Stands.At[own];
                }
                order.CalledIn = 1;
                DispatchRadio.Asked(ref picture, RadioHelp.AskedAmbulance, picture.PoliceLeadNetId);   // ⭐ CE-13499 — on the radio the one who has the scene asks for them
                CommandOrders.Assign(world, self, v, BehaviorNames.EmergencyRun, JsonSerializer.Serialize(order, json), newOrder: true);
                picture.LastOrderAt = CommandPictureOps.Now(world);
            }
        }
    }
}
