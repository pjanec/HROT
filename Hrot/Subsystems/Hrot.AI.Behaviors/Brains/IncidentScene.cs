using System.Numerics;
using System.Text.Json;
using Fdp.Core;
using Fdp.Core.CommandHierarchy;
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
    /// of the scene plan's EQS once per incident on the HQ's own child sensors and kept in the <see cref="IncidentPicture"/>: the rendezvous (outside the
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
        public static void Ask(in SupportCommandParams p, Entity self, EntityRepository world, SimInstant now)
        {
            if (!world.IsComponentTypeRegistered<IncidentPicture>() || !world.HasComponent<IncidentPicture>(self)
                || !world.IsComponentTypeRegistered<EqsSensor>() || !world.IsComponentTypeRegistered<EqsCognitiveBuffer>()) return;
            ref var picture = ref world.GetComponentRW<IncidentPicture>(self);
            if (Ready(in picture)) return;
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
                if (!late && picture.RvpTries < MaxRvpTries && ring > MinRingM && EmptyAnswer(world, self, RendezvousSite))
                {
                    EqsChildSensor.Destroy(world, EqsChildSensor.Find(world, self, RendezvousSite));
                    picture.RvpTries++;
                    return;
                }
                if (Answer(world, self, RendezvousSite, in config, late, out var child))
                {
                    picture.Rvp = picture.Point;
                    if (!child.IsNull) Best(world, child, ref picture.Rvp);
                    picture.HasRvp = 1;
                    EqsChildSensor.Destroy(world, child);
                }
            }
            // ⭐ the stand ring is OnSceneM, not the outer ring: the query's "role's place" is slot 2, which only an ENTITY can fill, so the HQ picks the
            //   candidate nearest the point itself — and a stand is on scene by construction
            if (picture.HasPoliceStand == 0)
            {
                var config = Sensor(FindVehicleStand.BlueprintId, self, picture.Point, p.OnSceneM, Entity.Null);
                if (Answer(world, self, PoliceStandSite, in config, late, out var child))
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
                if (Answer(world, self, AmbulanceStandSite, in config, late, out var child))
                {
                    picture.AmbulanceStand = picture.Point;
                    if (!child.IsNull) Nearest(world, child, picture.Point, picture.PoliceStand, ref picture.AmbulanceStand);
                    picture.HasAmbulanceStand = 1;
                    EqsChildSensor.Destroy(world, child);
                }
            }
            // ⭐ CE-13360 (§3.1) — the CASUALTY CLEARING STATION, asked beside the stands (⛔ not part of Ready: the runs never wait for it); no answer in time ⇒
            //   the rendezvous stands in (outside the ring, so never at the blast)
            if (picture.HasCcs == 0 && picture.HasRvp != 0)
            {
                var config = Sensor(FindCasualtyClearingStation.BlueprintId, self, picture.Point, p.OnSceneM, Entity.Null);
                if (Answer(world, self, CcsSite, in config, late, out var child))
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

        /// <summary>⭐ The rendezvous's re-asks: each try shrinks the ring by <see cref="RingShrink"/>, never below <see cref="MinRingM"/> (the hazard).</summary>
        public const float RingShrink = 0.6f, MinRingM = 25f;
        public const byte MaxRvpTries = 3;

        /// <summary>The site answered, with no place in it.</summary>
        private static bool EmptyAnswer(EntityRepository world, Entity self, int site)
        {
            var child = EqsChildSensor.Find(world, self, site);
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
        private static bool Answer(EntityRepository world, Entity self, int site, in EqsSensor config, bool late, out Entity child)
        {
            child = EqsChildSensor.Find(world, self, site);
            if (!child.IsNull && world.HasComponent<EqsCognitiveBuffer>(child) && world.GetComponentRO<EqsCognitiveBuffer>(child).IsReady) return true;
            if (late) return true;
            if (child.IsNull) EqsChildSensor.Ensure(world, self, site, in config);
            return false;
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

        /// <summary>Orders <paramref name="vehicle"/> its run to the incident: police called in at once, anyone else once the incident is Working.</summary>
        public static void Run(EntityRepository world, Entity self, Entity vehicle, EmergencyService service, in IncidentPicture picture)
        {
            var order = new EmergencyRunOrder
            {
                Rvp = picture.Rvp,
                Stand = service == EmergencyService.Police ? picture.PoliceStand : picture.AmbulanceStand,
                ExitRoad = picture.Rvp,
                Home = HomeOf(world, self, vehicle),
                CalledIn = service == EmergencyService.Police || picture.State >= IncidentState.Working ? 1 : 0,
                // ⭐ CE-13355 (§21.8) — an ambulance holds its stand until a casualty is aboard (CE-13330): 📐 the HQ's run left it unset, so it drove off empty
                WaitsForCasualty = service == EmergencyService.Ambulance ? (byte)1 : (byte)0,
            };
            CommandOrders.Assign(world, self, vehicle, BehaviorNames.EmergencyRun,
                JsonSerializer.Serialize(order, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed), newOrder: true);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13361</c> (IR-14; the handoff's SCOPE) — the incident PUBLISHES its CCS: once the scene plan has answered it, a Point marker named
        /// <c>CCS &lt;incident&gt;</c> is created there through the ONE creation path (transient, its id derived from the HQ's), ONCE — so the walking wounded's
        /// own walk to a collection point (<c>FindCollectionPoint</c>, CE-13313) finds it. ⛔ No incident ⇒ no marker ⇒ every other scenario as today.
        /// </summary>
        public static void PublishCcs(Entity self, EntityRepository world)
        {
            if (!world.IsComponentTypeRegistered<IncidentPicture>() || !world.HasComponent<IncidentPicture>(self)
                || !world.Bus.IsRegisteredManaged<Fdp.Toolkit.NetworkSpawning.Events.EntityCreationRequest>()) return;
            ref var picture = ref world.GetComponentRW<IncidentPicture>(self);
            if (picture.HasCcs == 0 || picture.CcsPublished != 0) return;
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
        public static void OrderCordon(Entity self, EntityRepository world)
        {
            if (!world.IsComponentTypeRegistered<IncidentPicture>() || !world.HasComponent<IncidentPicture>(self)) return;
            ref readonly var picture = ref world.GetComponentRO<IncidentPicture>(self);
            if (picture.State != IncidentState.Securing || picture.PoliceLeadNetId == 0 || picture.HasPoliceStand == 0 || !world.HasComponent<UnitRoster>(self)) return;
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            for (int i = 0; i < roster.Count; i++)
            {
                var g = roster.SubordinateEntities[i];
                if (g.IsNull || !world.IsAlive(g) || CommandPictureOps.NetIdOf(world, g) != picture.PoliceLeadNetId) continue;
                var v = SupportCommandBehavior.VehicleOf(world, g);
                if (v.IsNull || !world.HasComponent<SimTransform>(v)) return;
                var at = world.GetComponentRO<SimTransform>(v).Position;
                if (Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(picture.PoliceStand.X, picture.PoliceStand.Y)) > CordonStandM) return;
                if (CommandOrders.LastOrder(world, self, g, out var behaviour, out _) && behaviour == BehaviorNames.SecureScene) return;   // once
                var scene = picture.Point;
                // ⭐ CE-13360 (R-4466) — the INCIDENT cordon carries the first-aid step and the CCS (the rendezvous until the plan answers one)
                var ccs = picture.HasCcs != 0 ? picture.Ccs : picture.Rvp;
                string json = string.Create(System.Globalization.CultureInfo.InvariantCulture,
                    $"{{\"scene\":[{scene.X:R},{scene.Y:R},{scene.Z:R}],\"firstAid\":true,\"ccs\":[{ccs.X:R},{ccs.Y:R},{ccs.Z:R}]}}");
                CommandOrders.Assign(world, self, g, BehaviorNames.SecureScene, json, newOrder: true);
                return;
            }
        }

        /// <summary>An ambulance within this (m) of its stand is on it: its crew get out and work the scene.</summary>
        public const float MedicStandM = 10f;

        /// <summary>
        /// ⭐⭐ <c>CE-13355</c> (📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §3: <i>HQ -&gt;&gt; Amb: MedicalResponse</i>; §21.8) — once an
        /// ambulance the HQ called in stands at its ambulance stand, its CREW (every live rider) are ordered out (<see cref="BehaviorNames.Disembark"/>), then,
        /// once out, <see cref="BehaviorNames.MedicalResponse"/> round the incident point with THEIR OWN ambulance as the vehicle: the first man a medic
        /// treats while it is still empty he stretchers aboard, and the run (<c>WaitsForCasualty</c>) takes them to the hospital. Each order ONCE (the
        /// HQ's last order to him). 📐 Before: nothing outside the scenarios ordered a medic — every scenario authored its own.
        /// </summary>
        public static void OrderMedics(Entity self, EntityRepository world)
        {
            if (!world.IsComponentTypeRegistered<IncidentPicture>() || !world.HasComponent<IncidentPicture>(self) || !world.HasComponent<UnitRoster>(self)) return;
            ref readonly var picture = ref world.GetComponentRO<IncidentPicture>(self);
            if (picture.State < IncidentState.Working || picture.HasAmbulanceStand == 0) return;
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            for (int i = 0; i < roster.Count; i++)
            {
                var g = roster.SubordinateEntities[i];
                if (g.IsNull || !world.IsAlive(g) || SupportCommandBehavior.KindOf(world, g) != SupportAsset.Ambulance) continue;
                var v = SupportCommandBehavior.VehicleOf(world, g);
                if (v.IsNull || !CombatLife.IsAlive(world, v) || !world.HasComponent<SimTransform>(v)) continue;
                var at = world.GetComponentRO<SimTransform>(v).Position;
                if (Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(picture.AmbulanceStand.X, picture.AmbulanceStand.Y)) > MedicStandM) continue;
                var scene = picture.Point;
                var ccs = picture.HasCcs != 0 ? picture.Ccs : scene;   // ⭐ CE-13362 — the men waiting at the CCS are loaded first
                string json = string.Create(System.Globalization.CultureInfo.InvariantCulture,
                    $"{{\"scene\":[{scene.X:R},{scene.Y:R},{scene.Z:R}],\"vehicle\":{CommandPictureOps.NetIdOf(world, v)},\"ccs\":[{ccs.X:R},{ccs.Y:R},{ccs.Z:R}]}}");   // ⭐ a bare network id (EntityLinkJsonConverter)
                for (int seat = 0; VehicleRiders.Next(world, v, ref seat, out var man);)
                {
                    // a casualty aboard is no medic
                    if (Fdp.Toolkit.Combat.Injury.StateOf(world, man) is Fdp.Toolkit.Combat.InjuryState.Incapacitated or Fdp.Toolkit.Combat.InjuryState.Wounded) continue;
                    if (CommandOrders.LastOrder(world, self, man, out var last, out _) && last == BehaviorNames.MedicalResponse) continue;   // once
                    CommandOrders.Assign(world, self, man, BehaviorNames.MedicalResponse, json, newOrder: true);   // ⭐ he gets out himself (MedicalResponse's first step)
                }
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
        public static void ReportFire(Entity self, EntityRepository world, SimInstant now)
        {
            if (!world.IsComponentTypeRegistered<IncidentPicture>() || !world.HasComponent<IncidentPicture>(self) || !world.HasComponent<UnitRoster>(self)
                || !world.Bus.IsRegisteredManaged<SquadReportNotification>()) return;
            ref var picture = ref world.GetComponentRW<IncidentPicture>(self);
            if (picture.FireReported != 0 || picture.State < IncidentState.Assessing) return;
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            for (int i = 0; i < roster.Count; i++)
            {
                var g = roster.SubordinateEntities[i];
                if (g.IsNull || !world.IsAlive(g)) continue;
                var v = SupportCommandBehavior.VehicleOf(world, g);
                if (v.IsNull || !CombatLife.IsAlive(world, v) || !world.HasComponent<SimTransform>(v)) continue;
                var at = (Vector3)world.GetComponentRO<SimTransform>(v).Position;
                if (Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(picture.Point.X, picture.Point.Y)) > FireSightM) continue;   // not on scene
                if (!ExtinguishBehavior.PriorityFire(world, now, picture.Point, FireSightM, at, out var fire)) continue;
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

        /// <summary>⭐ Once the incident is Working, every ambulance the HQ sent to wait at the rendezvous is called in (its order again, CalledIn 1), once.</summary>
        public static void CallIn(Entity self, EntityRepository world)
        {
            if (!world.IsComponentTypeRegistered<IncidentPicture>() || !world.HasComponent<IncidentPicture>(self)) return;
            ref var picture = ref world.GetComponentRW<IncidentPicture>(self);
            if (picture.State < IncidentState.Working || picture.AmbulancesCalledIn != 0) return;
            picture.AmbulancesCalledIn = 1;
            if (!world.HasComponent<UnitRoster>(self)) return;
            var json = Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed;
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            for (int i = 0; i < roster.Count; i++)
            {
                var g = roster.SubordinateEntities[i];
                if (g.IsNull || !world.IsAlive(g) || SupportCommandBehavior.KindOf(world, g) != SupportAsset.Ambulance) continue;
                var v = SupportCommandBehavior.VehicleOf(world, g);
                if (v.IsNull || !CombatLife.IsAlive(world, v)
                    || !CommandOrders.LastOrder(world, self, v, out var behaviour, out var sent) || behaviour != BehaviorNames.EmergencyRun) continue;
                var order = JsonSerializer.Deserialize<EmergencyRunOrder>(sent, json);
                if (order.CalledIn != 0) continue;
                order.CalledIn = 1;
                CommandOrders.Assign(world, self, v, BehaviorNames.EmergencyRun, JsonSerializer.Serialize(order, json), newOrder: true);
            }
        }
    }
}
