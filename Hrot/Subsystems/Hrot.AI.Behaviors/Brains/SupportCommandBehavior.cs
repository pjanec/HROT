using System;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text.Json;
using Fbt;
using Fbt.Compiler;
using Fdp.Core;
using Fdp.Core.CommandHierarchy;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Tkb.Domain;
using Fdp.Toolkit.Squad.Command;
using Hrot.AI.Behaviors.Orders;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>⭐ <c>CE-2312</c> (HQ-6) — what an HQ's asset is, for the answers.</summary>
    public enum SupportAsset : byte { None = 0, AttackHelicopter = 1, StrikePlane = 2, Battery = 3, GroundUnit = 4, /** ⭐ CE-2442 D-2 — a unit with a TKB 116 clearer */ Engineers = 5,
        /** ⭐ CE-13023 (Drone_War §7 / §14 DW-26) — a DRONE HQ: a drone team (a unit whose roster holds a drone) or a drone post (Gen.DroneHq and not Gen.Station) */ DroneHq = 6,
        /** ⭐ CE-13120 (Small Boat Raids §7a, SR-7) — a boat with a gun: its own mount, or a weapon on one of its stations (the Swift's crewed guns) */ Gunboat = 7,
        /** ⭐ CE-2615 (Water_Jets §6.2 F-4) — a fire engine: a ground vehicle whose first mount throws water (the roof monitor) */ FireService = 8,
        /** ⭐ CE-13315 (Urban Incident §21.4) — a unit whose vehicle serves the ambulance service: the asset ordered is the VEHICLE */ Ambulance = 9,
        /** ⭐ CE-13315 — the same for the police */ Police = 10,
        /** ⭐ CE-13315 — a STATION post (<c>StationDto</c>): it sends vehicles out of its stock when ordered <c>StationLaunch</c> */ EmergencyStation = 11,
        /** ⭐ CE-13391 — a police station's armed response team in its vehicle */ ArmedResponse = 12 }

    /// <summary>⭐ <c>CE-2312</c> (HQ-6) — the HQ's task: how near an air defence counts, and how long a reported one stays a threat.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct SupportCommandParams
    {
        public float AirDefenceMetres;
        public SimDuration AirDefenceFreshSeconds;
        /// <summary>⭐ <c>CE-4589</c> (HQ-11) — the roster slots held as the RESERVE (bit k = slot k): set ⇒ a Reinforce is answered only from them; 0 ⇒ any free ground unit.</summary>
        public int Reserve;
        /// <summary>⭐ <c>CE-13023</c> (D-5) — the kill chain's delay: a FireSupport a drone HQ answers is struck this long after the HQ accepted it.</summary>
        public SimDuration DroneStrikeDelaySeconds;
        /// <summary>⭐ <c>CE-13315</c> — the radius (m) within which the HQ takes its force's unsubordinated station posts under itself.</summary>
        public float ServiceAreaM;
        /// <summary>⭐ <c>CE-13315</c> (§21.5) — the incident SOP: how near the point a vehicle is on scene (m); how long the police secure it before work starts,
        /// and how long work waits for police that do not come (s); how far a request may be and still move the point (m).</summary>
        public float OnSceneM;
        public SimDuration StandoffSeconds, NoPoliceSeconds;
        public float IncidentMergeM;
        /// <summary>⭐ <c>CE-13315</c> slice C (§21.6) — the outer ring of the scene (m) and how long the scene plan's answers are waited for (s).</summary>
        public float OuterRingM;
        public SimDuration SceneWaitSeconds;
    }

    /// <summary>⭐ <c>CE-2312</c> — what the HQ keeps: the answers it gave, the air-defence strikes it ordered (a test / diagnostics probe).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct SupportCommandState
    {
        public int Answered;
        public int AirDefenceStrikes;
        /// <summary>⭐ <c>CE-4617</c> — when the last SEAD strike was ordered (one per <c>SeadIntervalSeconds</c>: an order reaches the asset's
        /// brain a frame or more later, and a unit is not "busy" until then).</summary>
        public SimInstant LastSeadAt;
        /// <summary>⭐ <c>CE-2442</c> D-2 (Minefields §13) — the ONE engineer job: 0 none · 1 the man's recon · 2 the unit's breach.</summary>
        public byte EngPhase;
        public int EngFieldNetId;
        public long EngUnitPacked, EngManPacked;
        public Vector3 EngNear, EngFar;
        public SimInstant EngSince;
        /// <summary>Engineer jobs started (a test / diagnostics probe).</summary>
        public int EngineerJobs;
        /// <summary>⭐ <c>CE-13023</c> — ONE drone strike accepted and waiting out the kill chain's delay: 1 while pending; the point as reported; when it is due.</summary>
        public byte DronePending;
        public Vector3 DronePoint;
        public SimInstant DroneDue;
        /// <summary>Drone strikes ordered (a test / diagnostics probe).</summary>
        public int DroneStrikes;
        /// <summary>⭐ <c>CE-2615</c> — fire engines sent (a test / diagnostics probe).</summary>
        public int FireJobs;
        /// <summary>⭐ <c>CE-13315</c> — 1 once the HQ has taken its stations (the first tick).</summary>
        public byte Adopted;
        /// <summary>⭐ <c>CE-13315</c> — vehicles sent to a call, and stations ordered to launch (test / diagnostics probes).</summary>
        public int EmergencyJobs, StationLaunches;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-2312</c> (HQ-6…HQ-8, Urban Battle §4 ①, §1 beats 6 and 8; 📄 docs/designs/group-maneuvers/DESIGN_Command_Chain_Example.md §8d)
    /// — <c>SupportCommand</c>, the headquarters' task: its roster holds the platoons and the support ASSETS; it answers the requests in its
    /// picture with what is FREE (an asset still running the order this run gave it is busy — <see cref="CommandOrders.Busy"/>, or ordered within <see cref="OrderGraceSeconds"/>).
    /// <b>FireSupport</b>: an air defence reported near the point ⇒ a strike plane on it first and the request waits; else an attack
    /// helicopter searches the point (<c>AirArmedSearch</c>), else a DRONE HQ strikes it after the kill chain's delay (<c>CE-13023</c>), else a battery fires for effect on it, else a strike plane bombs it (<c>CE-13143</c>). <b>Reinforce</b>: a free ground unit
    /// (not the requester) defends at the requester's point. Running for good. Nothing here reads another brain but the asset's busy state.
    /// </summary>
    public static class SupportCommandBehavior
    {
        public const float DefaultAirDefenceMetres = 2000f, DefaultAirDefenceFreshSeconds = 120f;
        /// <summary>⭐ <c>CE-13023</c> (D-5) — the default kill-chain delay (s): the research's networked 2026 front (≤ 1 min); 🔒 user <c>2026-12-21</c>: <i>"shorten
        /// the delay to under one minute max"</i>. A 2023 scenario states 180–300 (RESEARCH_Modern_Battlefield: 3–5 min).</summary>
        public const float DefaultDroneStrikeDelaySeconds = 45f;
        /// <summary>⭐ <c>CE-13315</c> — the default service area (m).</summary>
        public const float DefaultServiceAreaMetres = 3000f;
        /// <summary>⭐ <c>CE-13315</c> (§21.5) — the incident SOP's defaults.</summary>
        public const float DefaultOnSceneMetres = 60f, DefaultStandoffSeconds = 120f, DefaultNoPoliceSeconds = 300f;
        /// <summary>⭐ <c>CE-13315</c> slice C — the outer ring and the wait for the scene plan.</summary>
        public const float DefaultOuterRingMetres = 60f,   // ⭐ measured: backend's ir-scene-queries asks living-town at 60; 150 answered nothing on a town
             DefaultSceneWaitSeconds = 10f;
        /// <summary>⭐ <c>CE-13315</c> — a station of the same service is not ordered again before this (s).</summary>
        /// <summary>⭐ <c>CE-13316</c> (SD-13) — a car already out answers only if it could reach the scene within this (s); ⭐ reach is judged at
        /// <see cref="AnswerSpeedMps"/> m/s, a town car's average through traffic (⚠ straight-line, so it is generous — the road way is longer).</summary>
        public const float PatrolAnswerSeconds = 240f, AnswerSpeedMps = 8f;

        public const float LaunchRetrySeconds = 30f;
        /// <summary>⭐ <c>CE-13315</c> — the drive to a call: m/s and how near counts as there (m).</summary>
        public const float CallSpeed = 12f, CallArrivalRadius = 15f;
        /// <summary>The reinforcement's search radius at the point: a platoon, a squad (m).</summary>
        public const float PlatoonDefendMetres = 60f, SquadDefendMetres = 40f;

        [StructLayout(LayoutKind.Sequential)]
        public struct SupportCommandBlackboard
        {
            public SupportCommandParams Params;
            public SupportCommandState State;
        }

        [BehaviorResolver(BehaviorNames.SupportCommand)]
        public static void Resolve(in SupportCommandParamsJsonDto authored, ref SupportCommandBlackboard block, EntityRepository world, Entity self)
        {
            block.Params = new SupportCommandParams
            {
                AirDefenceMetres = authored.AirDefenceMetres > 0f ? authored.AirDefenceMetres : DefaultAirDefenceMetres,
                AirDefenceFreshSeconds = authored.AirDefenceFreshSeconds > 0f ? authored.AirDefenceFreshSeconds : DefaultAirDefenceFreshSeconds,
                Reserve = authored.Reserve,
                DroneStrikeDelaySeconds = authored.DroneStrikeDelaySeconds > 0f ? authored.DroneStrikeDelaySeconds : DefaultDroneStrikeDelaySeconds,
                ServiceAreaM = authored.ServiceAreaM > 0f ? authored.ServiceAreaM : DefaultServiceAreaMetres,
                OnSceneM = authored.OnSceneM > 0f ? authored.OnSceneM : DefaultOnSceneMetres,
                StandoffSeconds = authored.StandoffSeconds > 0f ? authored.StandoffSeconds : DefaultStandoffSeconds,
                NoPoliceSeconds = authored.NoPoliceSeconds > 0f ? authored.NoPoliceSeconds : DefaultNoPoliceSeconds,
                IncidentMergeM = authored.IncidentMergeM > 0f ? authored.IncidentMergeM : IncidentPictureOps.DefaultMergeMetres,
                OuterRingM = authored.OuterRingM > 0f ? authored.OuterRingM : DefaultOuterRingMetres,
                SceneWaitSeconds = authored.SceneWaitSeconds > 0f ? authored.SceneWaitSeconds : DefaultSceneWaitSeconds,
            };
            block.State = default;
        }

        [Behavior(BehaviorNames.SupportCommand, Classes = new[] { "Unit", "Control" } /* CE-6558, CE-13449 */, Params = typeof(SupportCommandParamsJsonDto), Categories = BehaviorCategory.Commander)]
        [BTreeDefinition(BehaviorNames.SupportCommand, Curated = true, Group = "Library/Combat", ParamsType = typeof(SupportCommandBlackboard))]
        public static BTreeBuilder<SupportCommandBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<SupportCommandBlackboard, BTreeContext>()
                .StatefulAction(bb => bb.Params, bb => bb.State, Command);

        /// <summary>One tick: answer the oldest FireSupport, then the oldest Reinforce, with what is free.</summary>
        public static NodeStatus Command(ref SupportCommandParams p, ref SupportCommandState ws, Entity self, EntityRepository world)
        {
            // ⭐ CE-13315 — before the picture test: an HQ nobody has reported to yet has no picture, and it takes its stations at once
            if (ws.Adopted == 0) { AdoptStations(in p, self, world); ws.Adopted = 1; }
            if (!world.HasComponent<CommandPicture>(self)) return NodeStatus.Running;
            var json = Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed;
            SimInstant now = CommandPictureOps.Now(world);

            Sead(in p, ref ws, self, world, now);

            int fire = CommandPictureOps.FirstRequest(world, self, RequestKind.FireSupport);
            if (fire >= 0)
            {
                var point = world.GetComponentRO<CommandPicture>(self).Requests.Items[fire].At;
                bool smoke = world.GetComponentRO<CommandPicture>(self).Requests.Items[fire].Round == FireSupportRound.Smoke;   // ⭐ CE-7025
                int rounds = world.GetComponentRO<CommandPicture>(self).Requests.Items[fire].Rounds;   // ⭐ CE-2436 AU-3 (A-5) — sustained: rounds per gun
                if (AirDefenceNear(world, self, point, p.AirDefenceMetres, p.AirDefenceFreshSeconds, now, out var aa))
                {
                    // HQ-7 — the air defence first; the request waits while it stays reported
                    var plane = Free(world, self, SupportAsset.StrikePlane, Entity.Null);
                    if (!plane.IsNull)
                    {
                        CommandOrders.Order(world, self, plane, nameof(OrderKind.Strike),
                            JsonSerializer.Serialize(new StrikeOrder { Location = aa }, json), newOrder: true);
                        ws.AirDefenceStrikes++;
                    }
                }
                else
                {
                    var heli = smoke ? Entity.Null : Free(world, self, SupportAsset.AttackHelicopter, Entity.Null);   // ⭐ CE-7025 — smoke is the guns' only
                    // ⭐ CE-13120 (SR-7) — a free gunboat next: direct fire from the water, on call offshore
                    var gunboat = heli.IsNull && !smoke ? Free(world, self, SupportAsset.Gunboat, Entity.Null) : Entity.Null;
                    // ⭐ CE-13023 (DW-26) — a drone HQ next, before the battery: ACCEPTED now, struck after the kill chain's delay (one pending at a time)
                    bool drone = heli.IsNull && gunboat.IsNull && !smoke && ws.DronePending == 0 && !Free(world, self, SupportAsset.DroneHq, Entity.Null).IsNull;
                    if (drone)
                    {
                        ws.DronePending = 1;
                        ws.DronePoint = point;
                        ws.DroneDue = now + p.DroneStrikeDelaySeconds;
                        CommandPictureOps.Answered(world, self, fire);
                        ws.Answered++;
                    }
                    var battery = heli.IsNull && gunboat.IsNull && !drone ? Free(world, self, SupportAsset.Battery, Entity.Null) : Entity.Null;
                    // ⭐ CE-13143 (Airfields §12b R-4, S8) — with nothing nearer free, a strike plane bombs the point (never for smoke)
                    var plane = heli.IsNull && gunboat.IsNull && !drone && battery.IsNull && !smoke ? Free(world, self, SupportAsset.StrikePlane, Entity.Null) : Entity.Null;
                    if (!gunboat.IsNull)
                        CommandOrders.Assign(world, self, gunboat, BehaviorNames.BoatSupportByFire,
                            JsonSerializer.Serialize(new BoatSupportByFireParamsJsonDto { Target = point }, json), newOrder: true);
                    else if (!heli.IsNull)
                        CommandOrders.Assign(world, self, heli, BehaviorNames.AirArmedSearch,
                            JsonSerializer.Serialize(new AirArmedSearchOrder { Location = point }, json), newOrder: true);
                    else if (!battery.IsNull)
                        CommandOrders.Order(world, self, battery, nameof(OrderKind.Strike),
                            JsonSerializer.Serialize(new StrikeOrder { Location = point, Method = FireMissionMethod.FireForEffect, Smoke = smoke,
                                                                     Rounds = rounds > 1 ? rounds : 0,
                                                                     // ⭐ CE-4615 (R-2099) — a REQUESTED mission is declared danger close: the requester called
                                                                     //   for fire on its own fight (81 mm's 600 m always holds a company's own men), as a
                                                                     //   doctrinal call does; an undeclared strike (an operator's) keeps the battery's refusal
                                                                     DangerClose = true }, json),
                            newOrder: true);
                    else if (!plane.IsNull)
                        CommandOrders.Order(world, self, plane, nameof(OrderKind.Strike), JsonSerializer.Serialize(new StrikeOrder { Location = point }, json), newOrder: true);
                    if (!heli.IsNull || !gunboat.IsNull || !battery.IsNull || !plane.IsNull)
                    {
                        CommandPictureOps.Answered(world, self, fire);
                        ws.Answered++;
                    }
                }
            }

            int help = CommandPictureOps.FirstRequest(world, self, RequestKind.Reinforce);
            if (help >= 0)
            {
                var request = world.GetComponentRO<CommandPicture>(self).Requests.Items[help];
                var from = Fdp.Toolkit.Replication.Services.NetworkIdResolver.ResolveNetworkId(world, request.FromNetId);
                if (from.IsNull) from = SubordinateByNetId(world, self, request.FromNetId);
                var unit = Free(world, self, SupportAsset.GroundUnit, from, p.Reserve);   // ⭐ CE-4589 HQ-11 — only the reserve when one is designated
                if (!unit.IsNull)
                {
                    var (behaviour, order) = ReinforceOrder(world, self, unit, request.At, now);   // ⭐ CE-4589 HQ-12 — the play matches the echelon
                    CommandOrders.Route(world, self, unit, OrderKind.Defend, behaviour, order, newOrder: true);   // ⭐ agg-behaviors R-8305 — every echelon's play is a Defend
                    CommandPictureOps.Answered(world, self, help);
                    ws.Answered++;
                }
            }
            Engineers(ref ws, self, world, now);   // ⭐ CE-2442 D-2
            DroneStrike(ref ws, self, world, now);   // ⭐ CE-13023
            // ⭐ CE-13432 (§21.5a) — the per-incident steps run once per OPEN slot of the HQ's book
            if (HasBook(world, self))
            {
                ref var book = ref world.GetComponentRW<IncidentBook>(self);
                for (int i = 0; i < IncidentBook.Capacity; i++)
                {
                    if (!IncidentPictureOps.IsLive(book.Slots[i].State)) continue;
                    IncidentScene.ReportHurt(ref book, i, self, world, now);   // ⭐ CE-13499
                    IncidentScene.ReportFire(ref book, i, self, world, now);   // ⭐ CE-13356 (SD-12) — a responder on scene who sees the fire reports it
                }
            }
            FireService(ref ws, self, world, now);   // ⭐ CE-2615
            if (HasBook(world, self))
            {
                ref var book = ref world.GetComponentRW<IncidentBook>(self);
                for (int i = 0; i < IncidentBook.Capacity; i++)
                {
                    if (!IncidentPictureOps.IsLive(book.Slots[i].State)) continue;
                    IncidentScene.Ask(in p, ref book.Slots[i], i, self, world, now);   // ⭐ CE-13315 slice C — the scene plan's places, once per incident
                    IncidentScene.SendAgain(ref book, i, self, world);   // ⭐ CE-16046 — before the answers: who is already on the way keeps the first places
                }
            }
            Emergency(ref ws, self, world, RequestKind.Casevac, EmergencyService.Ambulance, SupportAsset.Ambulance, now);   // ⭐ CE-13315
            // ⭐ CE-13316 (SD-13) — the POLICE answer carries the patrol reach bound; ⛔ an ambulance or an engine has no such rule, so it is not given one
            Emergency(ref ws, self, world, RequestKind.Police, EmergencyService.Police, SupportAsset.Police, now, PatrolAnswerSeconds);
            Emergency(ref ws, self, world, RequestKind.ArmedResponse, EmergencyService.ArmedResponse, SupportAsset.ArmedResponse, now);   // ⭐ CE-13391
            if (HasBook(world, self))
            {
                ref var book = ref world.GetComponentRW<IncidentBook>(self);
                for (int i = 0; i < IncidentBook.Capacity; i++)
                {
                    var state = book.Slots[i].State;
                    if (state == IncidentState.None) continue;
                    if (state == IncidentState.Closed) { IncidentMachine.Reuse(ref book, i, self, world, now); continue; }   // ⭐ CE-13432 S3 — only the reuse clock
                    if (state == IncidentState.Closing)
                    {
                        IncidentScene.FreePlaces(ref book.Slots[i], self, world);
                        IncidentMachine.Close(ref book, i, self, world, now);
                        continue;
                    }
                    Helicopters(ref ws, ref book.Slots[i], i, self, world, now);   // ⭐ CE-13357 — the police and the news machines watch the incident
                    IncidentMachine.Advance(in p, ref book, i, self, world, now);   // ⭐ CE-13315 §21.5 — after the answers: what was ordered this tick counts
                    IncidentScene.OrderCordon(ref book, i, self, world, now);   // ⭐ CE-3928 ① — the police lead at its stand rings the scene (Urban Incident §3)
                    IncidentScene.OrderLaneClosure(ref book, i, self, world);   // ⭐ CE-13364 — an accident: one lane instead of the cordon
                    IncidentScene.OrderMedics(ref book, i, self, world, now);   // ⭐ CE-13355 — the crew of an ambulance at its stand work the scene
                    IncidentScene.OrderArmedResponse(ref book, i, self, world, now);   // ⭐ CE-13391
                    IncidentScene.OrderArrest(ref book, i, self, world, now);   // ⭐ CE-13375 — the officer of a police car standing at an arrest
                    IncidentScene.PublishCcs(ref book.Slots[i], self, world);   // ⭐ CE-13361 — the scene plan's CCS stands on the map for the walking wounded
                    IncidentScene.FreePlaces(ref book.Slots[i], self, world);   // ⭐ CE-13434
                    IncidentScene.CallIn(ref book, i, self, world);   // ⭐ CE-13315 slice C — after the machine: the ambulances go in when it turns Working
                    IncidentMachine.Close(ref book, i, self, world, now);   // ⭐ CE-13432 S3 — after the orders of the tick: nothing left to do ⇒ it closes
                }
                IncidentRadio.Tick(ref book, self, world, now, p.OnSceneM);   // ⭐ CE-13499 — last: the radio says what has happened
            }
            return NodeStatus.Running;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2615</c> (📄 docs/designs/weapons/DESIGN_Water_Jets_And_Firefighting.md §6.2 F-4, §6.7) — a <c>FireService</c> request: the first FREE fire engine
        /// (<see cref="SupportAsset.FireService"/>) is ordered <c>Firefight</c> at the request's point — it drives up, puts its crew out and fights the fire. None free ⇒ the
        /// request waits in the picture. A busy engine (still on its <c>Firefight</c>) is not taken off it (<see cref="Free"/>).
        /// </summary>
        private static void FireService(ref SupportCommandState ws, Entity self, EntityRepository world, SimInstant now)
        {
            if (!world.HasComponent<CommandPicture>(self)) return;
            int stuck = 0;   // ⭐ CE-13432 (D-6) — the incidents whose request cannot be served now: the next incident's is tried
            for (int pass = 0; pass < 2; pass++)
                for (int req = 0; req < world.GetComponentRO<CommandPicture>(self).Requests.Count; req++)
                {
                    var request = world.GetComponentRO<CommandPicture>(self).Requests.Items[req];
                    if (request.Kind != RequestKind.FireService) continue;
                    int slot = SlotOf(world, self, request.At, request.Kind);
                    if (IsMajor(world, self, slot) != (pass == 0) || (stuck & (1 << (slot + 1))) != 0) continue;   // majors first
                    if (ServeFire(ref ws, self, world, now, req, request.At, slot)) return;
                    stuck |= 1 << (slot + 1);
                }
        }

        private static bool ServeFire(ref SupportCommandState ws, Entity self, EntityRepository world, SimInstant now, int req, Vector3 at, int slot)
        {
            var json = Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed;
            var engine = Free(world, self, SupportAsset.FireService, Entity.Null, incident: slot);
            if (engine.IsNull)
            {
                // ⭐⭐ CE-13356 (§21.4 "then a Fire station") — none free ⇒ the nearest fire station with an engine in stock launches one, as for the ambulance
                //   and the police (⛔ the HQ never takes from the stock itself, IR-25); the request waits for the group to join
                if (slot >= 0 && world.GetComponentRO<IncidentBook>(self).Slots[slot].FireLaunchedAt is var lastFire && lastFire > 0d && now - lastFire < LaunchRetrySeconds) return false;
                var station = NearestStation(world, self, EmergencyService.Fire, at, out long type);
                if (!Launch(world, self, station, type)) return false;
                if (slot >= 0)
                {
                    ref var launched = ref world.GetComponentRW<IncidentBook>(self).Slots[slot];
                    launched.FireLaunchedAt = now;
                    launched.Dispatches++;
                }
                ws.StationLaunches++;
                return true;
            }
            var vehicle = VehicleOf(world, engine);
            if (!vehicle.IsNull)
            {
                // ⭐⭐ CE-13356 (§16b, FR-1…FR-5) — a station's engine comes as a GROUP: its commander runs the fire commander's play, FireResponse
                //   (rescue first, then the engine set to work 15 m off — R-4459 / R-4460), ⛔ never Firefight straight at the engine
                var ccs = IncidentAt(world, self, at, RequestKind.FireService, out var picture, out _) && picture.HasRvp != 0 ? picture.Rvp : at;
                CommandOrders.Assign(world, self, engine, BehaviorNames.FireResponse, JsonSerializer.Serialize(new FireResponseOrder
                {
                    Scene = at, Ccs = ccs, Engine = new Fdp.Toolkit.Replication.EntityLink(new Fdp.Toolkit.Replication.EntityRef(CommandPictureOps.NetIdOf(world, vehicle))),   // its network id (the picture's key)
                }, json), newOrder: true);
            }
            else   // ⚠ a bare engine placed in the roster has no commander to run a play: it is ordered Firefight itself, as before
                CommandOrders.Assign(world, self, engine, BehaviorNames.Firefight,
                    JsonSerializer.Serialize(new FirefightParamsJsonDto { Target = at }, json), newOrder: true);
            CommandPictureOps.Answered(world, self, req);
            ws.Answered++;
            ws.FireJobs++;
            if (slot >= 0)
            {
                ref var its = ref world.GetComponentRW<IncidentBook>(self).Slots[slot];
                its.Give(UnitId(world, engine));
                its.LastOrderAt = now;
            }
            CountDispatch(world, self, slot);
            return true;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13315</c> (📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §21.4) — a call (<c>Casevac</c> ⇒ ambulance, <c>Police</c>): the first
        /// free VEHICLE of the service (of a roster group) drives to the point in traffic with right of way (beacon and siren) and the request is answered. None
        /// free ⇒ the nearest station of the service with such a vehicle in stock is ordered to launch one, at most once per <see cref="LaunchRetrySeconds"/>;
        /// the request waits for the group to join the HQ. ⛔ The HQ never launches or reads a station's stock to take from it (IR-25).
        /// </summary>
        private static void Emergency(ref SupportCommandState ws, Entity self, EntityRepository world, RequestKind kind, EmergencyService service,
            SupportAsset asset, SimInstant now, float answerWithinSeconds = 0f)
        {
            if (!world.HasComponent<CommandPicture>(self)) return;
            // ⭐ CE-13432 (D-6) — the major incidents' requests first, then the rest, each in call order; one that cannot be served now (its scene plan not ready, its
            //   station not ready) keeps waiting and the next INCIDENT's is tried; one is served a tick
            int stuck = 0;
            for (int pass = 0; pass < 2; pass++)
                for (int req = 0; req < world.GetComponentRO<CommandPicture>(self).Requests.Count; req++)
                {
                    var request = world.GetComponentRO<CommandPicture>(self).Requests.Items[req];
                    if (request.Kind != kind) continue;
                    int slot = SlotOf(world, self, request.At, kind);
                    if (IsMajor(world, self, slot) != (pass == 0) || (stuck & (1 << (slot + 1))) != 0) continue;
                    if (Serve(ref ws, self, world, req, request.At, slot, kind, service, asset, now, answerWithinSeconds)) return;
                    stuck |= 1 << (slot + 1);
                }
        }

        /// <summary>One call's answer; false ⇒ nothing could be done for it now.</summary>
        private static bool Serve(ref SupportCommandState ws, Entity self, EntityRepository world, int req, Vector3 at, int slot, RequestKind kind,
            EmergencyService service, SupportAsset asset, SimInstant now, float answerWithinSeconds)
        {
            if (service == EmergencyService.Ambulance && IncidentAt(world, self, at, kind, out var known, out _) && EnoughAmbulances(world, self, slot, in known))
            {
                CommandPictureOps.Answered(world, self, req);   // ⭐⭐ CE-16044 (IR-2) — another call about the same hurt people: those on the way are enough
                return true;
            }
            if (service == EmergencyService.Police && IncidentAt(world, self, at, kind, out _, out _) && PoliceOnTheWay(world, self, slot))
            {
                CommandPictureOps.Answered(world, self, req);   // ⭐⭐ CE-13451 — another witness of the same small incident: the car sent is enough
                return true;
            }
            // ⭐ CE-13316 (SD-13) — the NEAREST free car that could reach the scene in PatrolAnswerSeconds; else the station launches one
            var vehicle = FreeVehicle(world, self, asset, at, answerWithinSeconds, slot);
            var json = Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed;
            if (!vehicle.IsNull)
            {
                // ⭐ CE-13315 slice C (§21.6) — a call that is this incident's is an EmergencyRun to the scene plan's places; it waits for them
                if (IncidentAt(world, self, at, kind, out var picture, out _))
                {
                    if (!IncidentScene.Ready(in picture)) return false;
                    IncidentScene.Run(world, self, vehicle, service, ref world.GetComponentRW<IncidentBook>(self).Slots[slot]);
                }
                else
                {
                    CommandOrders.Assign(world, self, vehicle, BehaviorNames.MoveToLocation, JsonSerializer.Serialize(new MoveToLocationParamsJsonDto
                    {
                        Location = at, Speed = CallSpeed, ArrivalRadius = CallArrivalRadius, RoadUse = Fdp.Toolkit.Navigation.RoadUse.InTrafficPriority,
                    }, json), newOrder: true);
                    if (slot >= 0) world.GetComponentRW<IncidentBook>(self).Slots[slot].Give(CommandPictureOps.NetIdOf(world, vehicle));
                    if (slot >= 0) world.GetComponentRW<IncidentBook>(self).Slots[slot].LastOrderAt = now;
                }
                CommandPictureOps.Answered(world, self, req);
                ws.Answered++;
                ws.EmergencyJobs++;
                CountDispatch(world, self, slot);
                return true;
            }
            if (service == EmergencyService.Police && IncidentAt(world, self, at, kind, out var small, out _) && small.Kind == IncidentKind.ManDown)
            {
                CommandPictureOps.Answered(world, self, req);   // ⭐ CE-16046 — a man down: a patrol near by goes to him, no car leaves its station for it
                return true;
            }
            if (slot >= 0)
            {
                var held = world.GetComponentRO<IncidentBook>(self).Slots[slot];
                SimInstant last = service == EmergencyService.Ambulance ? held.AmbulanceLaunchedAt : service == EmergencyService.ArmedResponse ? held.ArmedLaunchedAt : held.PoliceLaunchedAt;
                if (last > 0d && now - last < LaunchRetrySeconds) return false;
            }
            var station = NearestStation(world, self, service, at, out long type);
            if (!Launch(world, self, station, type)) return false;
            if (slot >= 0)
            {
                ref var launched = ref world.GetComponentRW<IncidentBook>(self).Slots[slot];
                if (service == EmergencyService.Ambulance) launched.AmbulanceLaunchedAt = now;
                else if (service == EmergencyService.ArmedResponse) launched.ArmedLaunchedAt = now;
                else launched.PoliceLaunchedAt = now;
                launched.Dispatches++;
            }
            ws.StationLaunches++;
            return true;
        }

        /// <summary>
        /// ⭐ <c>CE-13357</c> — orders <paramref name="station"/> to launch one <paramref name="type"/>; false (asked again next tick) while the station is still on
        /// its last launch order. ⛔ A second order in the same breath REPLACES the first: 📐 the police station's helicopter launch overwrote its car's,
        /// the car came 25 s late and stood in the jam (ir-incident-helicopters). ⭐ The one entry for every launch (road call, fire, helicopter).
        /// </summary>
        private static bool Launch(EntityRepository world, Entity self, Entity station, long type)
        {
            if (station.IsNull || CommandOrders.Busy(world, self, station) || JustOrdered(world, self, station)) return false;
            CommandOrders.Assign(world, self, station, BehaviorNames.StationLaunch,
                JsonSerializer.Serialize(new StationLaunchParams { Type = type, Count = 1 }, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed), newOrder: true);
            return true;
        }

        /// <summary>⭐ <c>CE-15042</c> — a police or ambulance CAR that is not in a unit (a patrol car on its beat): ⛔ not a unit, not an aircraft, not a station.</summary>
        public static bool BareCar(EntityRepository world, Entity e)
            => !SquadManeuverRunner.IsUnit(world, e) && ServiceOf(world, e)?.Service is EmergencyService.Police or EmergencyService.Ambulance
               && !DroneStrikeGroups.IsStation(world, e) && !IsAircraft(world, e);

        /// <summary>⭐ <c>CE-13387</c> — the roster a responder commands: a group's own, or for an adopted patrol car one holding the car (so its riders are its men).</summary>
        public static bool TryResponderRoster(EntityRepository world, Entity responder, out UnitRoster roster)
        {
            roster = default;
            if (world.HasComponent<UnitRoster>(responder)) { roster = world.GetComponentRO<UnitRoster>(responder); return true; }
            if (!BareCar(world, responder)) return false;
            roster.SubordinateEntities[0] = responder;
            roster.Count = 1;
            return true;
        }

        /// <summary>⭐ <c>CE-13357</c> — an aircraft (a rotorcraft): never a road run's vehicle.</summary>
        public static bool IsAircraft(EntityRepository world, Entity v)
            => Fdp.Toolkit.Motion.Locomotions.Of(world, v) == LocomotionClass.Rotorcraft;

        /// <summary>⭐ PD-1 — the news machine's ring: wider and higher than the police's (400 m, 150 m — <c>WatchOrbitBehavior</c>'s defaults), its centre stood off.</summary>
        public const float NewsOrbitRadiusM = 600f, NewsOrbitHeightAgl = 300f, NewsOrbitStandoffM = 300f;

        /// <summary>
        /// ⭐⭐ <c>CE-13357</c> (📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §23.3; PD-1 / PD-2, IR-21 / IR-27) — once the HQ has an incident
        /// (from the call on), its POLICE helicopter watches it (<c>WatchOrbit</c>, PD-1's police ring) and a NEWS station's helicopter does too, on its own
        /// wider, higher ring stood off from the police's. A free one in the roster is ordered; else the nearest station of the service holding one launches it
        /// (once per <see cref="LaunchRetrySeconds"/>), and it is ordered when its group joins. Each ONCE per incident. ⛔ It never lands (row 2's).
        /// </summary>
        private static void Helicopters(ref SupportCommandState ws, ref IncidentPicture picture, int slot, Entity self, EntityRepository world, SimInstant now)
        {
            // ⭐⭐ CE-13465 (Everyday Calls §17.3c) — its officer reported a LARGE dangerous animal: the marksman's helicopter is sent for it, the same way
            if (picture.LargeAnimal != 0 && IncidentPictureOps.IsLive(picture.State) && picture.MarksmanSent == 0)
                Send(ref picture.MarksmanSent, ref picture.MarksmanLaunchedAt, ref picture, slot, ref ws, self, world, now, EmergencyService.Marksman, picture.Point, BehaviorNames.AnimalHuntFromAir,
                     JsonSerializer.Serialize(new AnimalHuntFromAirParamsJsonDto { Scene = picture.Point }, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed));
            if (IncidentPictureOps.IsSmall(picture.Kind)) return;   // ⭐ CE-13364 — a small incident: nobody watches it from the air
            if (picture.State < IncidentState.Called) return;   // ⭐ PD-2 — "when the incident opens"
            var scene = picture.Point;
            Watch(ref picture.PoliceHeliSent, ref picture.PoliceHeliLaunchedAt, ref picture, slot, ref ws, self, world, now, EmergencyService.Police, scene, 0f, 0f, 0f);
            Watch(ref picture.NewsHeliSent, ref picture.NewsHeliLaunchedAt, ref picture, slot, ref ws, self, world, now, EmergencyService.News, scene, NewsOrbitRadiusM, NewsOrbitHeightAgl, NewsOrbitStandoffM);
        }

        private static void Watch(ref byte sent, ref SimInstant launchedAt, ref IncidentPicture picture, int slot, ref SupportCommandState ws, Entity self, EntityRepository world, SimInstant now,
            EmergencyService service, Vector3 scene, float radius, float height, float standoff)
        {
            if (sent != 0) return;
            Send(ref sent, ref launchedAt, ref picture, slot, ref ws, self, world, now, service, scene, BehaviorNames.WatchOrbit, JsonSerializer.Serialize(new WatchOrbitOrder
            {
                Scene = scene, RadiusM = radius, HeightAgl = height, StandoffM = standoff,
            }, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed));
        }

        /// <summary>⭐ A helicopter of <paramref name="service"/> is given <paramref name="behaviour"/> for the incident, once: a free one in the roster, else one the nearest station launches (asked again each
        /// <see cref="LaunchRetrySeconds"/>).</summary>
        private static void Send(ref byte sent, ref SimInstant launchedAt, ref IncidentPicture picture, int slot, ref SupportCommandState ws, Entity self, EntityRepository world, SimInstant now,
            EmergencyService service, Vector3 scene, string behaviour, string json)
        {
            var heli = FreeHelicopter(world, self, service, slot);
            if (!heli.IsNull)
            {
                CommandOrders.Assign(world, self, heli, behaviour, json, newOrder: true);
                picture.Give(CommandPictureOps.NetIdOf(world, heli));
                picture.LastOrderAt = now;
                sent = 1;
                return;
            }
            if (launchedAt > 0d && now - launchedAt < LaunchRetrySeconds) return;
            var station = NearestStation(world, self, service, scene, out long type, air: true);
            if (!Launch(world, self, station, type)) return;
            launchedAt = now;
            ws.StationLaunches++;
            picture.Dispatches++;
        }

        /// <summary>⭐ <c>CE-13357</c> — a free helicopter of <paramref name="service"/> in the roster (a group's vehicle), or Null.</summary>
        private static Entity FreeHelicopter(EntityRepository world, Entity self, EmergencyService service, int slot)
        {
            if (!world.HasComponent<UnitRoster>(self)) return Entity.Null;
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            for (int i = 0; i < roster.Count; i++)
            {
                var g = roster.SubordinateEntities[i];
                if (g.IsNull || !world.IsAlive(g)) continue;
                var v = CarOf(world, g);
                if (v.IsNull || !CombatLife.IsAlive(world, v) || !IsAircraft(world, v) || ServiceOf(world, v)?.Service != service) continue;
                int unit = CommandPictureOps.NetIdOf(world, v);
                if ((CommandOrders.Busy(world, self, v) && !GoingHome(world, self, unit)) || JustOrdered(world, self, v) || HeldElsewhere(world, self, slot, unit)) continue;
                return v;
            }
            return Entity.Null;
        }

        /// <summary>⭐ CE-16044 — the hurt people one ambulance is reckoned for when deciding whether another is needed (a design value).</summary>
        public const int HurtPerAmbulance = 2;

        /// <summary>
        /// ⭐⭐ <c>CE-16044</c> (📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md IR-2: one request for the scene with a COUNT, not one ambulance each) — the HQ's ambulances out on an order
        /// can take everyone reported hurt. ⛔ Before, every caller brought his own: 📐 lc-showcase-patrol-notices, one man down, a patrol and two shoppers calling ⇒ a second ambulance.
        /// ⛔ Only at a SMALL incident, where a caller sees everyone who is hurt. At a blast nobody who calls can count them, so every call about hurt people brings one: 📐 lc-showcase-square, two ambulances instead of four.
        /// </summary>
        private static bool EnoughAmbulances(EntityRepository world, Entity self, int slot, in IncidentPicture picture)
        {
            if (!IncidentPictureOps.IsSmall(picture.Kind) || picture.Wia == 0 || !world.HasComponent<UnitRoster>(self)) return false;
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            int places = 0;
            for (int i = 0; i < roster.Count; i++)
            {
                var g = roster.SubordinateEntities[i];
                if (g.IsNull || !world.IsAlive(g) || KindOf(world, g) != SupportAsset.Ambulance) continue;
                var v = CarOf(world, g);
                if (v.IsNull || !CombatLife.IsAlive(world, v) || IsAircraft(world, v) || HeldElsewhere(world, self, slot, CommandPictureOps.NetIdOf(world, v))) continue;
                if (CommandOrders.Busy(world, self, v) || JustOrdered(world, self, v)) places += HurtPerAmbulance;
            }
            return places >= picture.Wia;
        }

        /// <summary>The HQ has its <see cref="IncidentBook"/>.</summary>
        private static bool HasBook(EntityRepository world, Entity self)
            => world.IsComponentTypeRegistered<IncidentBook>() && world.HasComponent<IncidentBook>(self);

        /// <summary>⭐ <c>CE-13432</c> (§21.5a D-2) — the incident a request at <paramref name="at"/> belongs to (<see cref="IncidentPictureOps.SlotFor"/>, the one rule the fold uses;
        /// a request of no incident there goes to the nearest), or −1 when there is none.</summary>
        internal static int SlotOf(EntityRepository world, Entity self, Vector3 at, RequestKind kind)
        {
            if (!HasBook(world, self)) return -1;
            ref readonly var book = ref world.GetComponentRO<IncidentBook>(self);
            int slot = IncidentPictureOps.SlotFor(in book, at, kind);
            return slot >= 0 && IncidentPictureOps.IsLive(book.Slots[slot].State) ? slot : IncidentPictureOps.NearestOpen(in book, at);
        }

        private static bool IsMajor(EntityRepository world, Entity self, int slot)
            => slot >= 0 && world.GetComponentRO<IncidentBook>(self).Slots[slot].Kind == IncidentKind.Major;

        /// <summary>⭐ <c>CE-13432</c> (D-3) — <paramref name="unit"/> belongs to another incident than <paramref name="slot"/>.</summary>
        private static bool HeldElsewhere(EntityRepository world, Entity self, int slot, int unit)
            => HasBook(world, self) && world.GetComponentRO<IncidentBook>(self).HeldElsewhere(slot, unit);

        private static bool GoingHome(EntityRepository world, Entity self, int unit)
            => HasBook(world, self) && world.GetComponentRO<IncidentBook>(self).GoingHome(unit);

        /// <summary>The id an incident holds <paramref name="unit"/> by: its vehicle's, else its own.</summary>
        private static int UnitId(EntityRepository world, Entity unit)
        {
            var v = CarOf(world, unit);
            return CommandPictureOps.NetIdOf(world, v.IsNull ? unit : v);
        }

        /// <summary>⭐ <c>CE-13432</c> S3 — a call of the incident in <paramref name="slot"/> is still unanswered.</summary>
        internal static bool RequestPending(EntityRepository world, Entity self, int slot)
        {
            if (!world.HasComponent<CommandPicture>(self)) return false;
            for (int i = 0; i < world.GetComponentRO<CommandPicture>(self).Requests.Count; i++)
            {
                var request = world.GetComponentRO<CommandPicture>(self).Requests.Items[i];
                if (request.Kind is RequestKind.Casevac or RequestKind.Police or RequestKind.FireService or RequestKind.ArmedResponse
                    && SlotOf(world, self, request.At, request.Kind) == slot) return true;
            }
            return false;
        }

        /// <summary>A police call of the incident in <paramref name="slot"/> is still unanswered.</summary>
        internal static bool PoliceCallPending(EntityRepository world, Entity self, int slot)
        {
            if (!world.HasComponent<CommandPicture>(self)) return false;
            for (int i = 0; i < world.GetComponentRO<CommandPicture>(self).Requests.Count; i++)
            {
                var request = world.GetComponentRO<CommandPicture>(self).Requests.Items[i];
                if (request.Kind == RequestKind.Police && SlotOf(world, self, request.At, request.Kind) == slot) return true;
            }
            return false;
        }

        /// <summary>⭐ <c>CE-13432</c> (D-4) — an order went out for the incident in <paramref name="slot"/>.</summary>
        private static void CountDispatch(EntityRepository world, Entity self, int slot)
        {
            if (slot >= 0) world.GetComponentRW<IncidentBook>(self).Slots[slot].Dispatches++;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13451</c> — a police car was already ordered to the SMALL incident in <paramref name="slot"/>: every caller of it brings no car of his own (the police's
        /// half of <see cref="EnoughAmbulances"/>). A major incident keeps a car per call.
        /// </summary>
        private static bool PoliceOnTheWay(EntityRepository world, Entity self, int slot)
        {
            if (slot < 0 || !world.HasComponent<UnitRoster>(self)) return false;
            ref readonly var book = ref world.GetComponentRO<IncidentBook>(self);
            if (!IncidentPictureOps.IsSmall(book.Slots[slot].Kind)) return false;
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            for (int i = 0; i < roster.Count; i++)
            {
                var g = roster.SubordinateEntities[i];
                if (g.IsNull || !world.IsAlive(g) || KindOf(world, g) != SupportAsset.Police) continue;
                var v = CarOf(world, g);
                if (!v.IsNull && CombatLife.IsAlive(world, v) && !IsAircraft(world, v) && book.Slots[slot].Holds(CommandPictureOps.NetIdOf(world, v))) return true;
            }
            return false;
        }

        /// <summary>⭐ <c>CE-13315</c> slice C — a request at <paramref name="at"/> belongs to the HQ's incident (within its merge distance).</summary>
        private static bool IncidentAt(EntityRepository world, Entity self, Vector3 at, RequestKind kind, out IncidentPicture picture, out int slot)
        {
            picture = default;
            slot = SlotOf(world, self, at, kind);
            if (slot < 0) return false;
            picture = world.GetComponentRO<IncidentBook>(self).Slots[slot];
            float merge = picture.MergeMetres > 0f ? picture.MergeMetres : IncidentPictureOps.DefaultMergeMetres;
            return Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(picture.Point.X, picture.Point.Y)) <= merge;
        }

        /// <summary>⭐ <c>CE-13315</c> — the first live vehicle of <paramref name="kind"/>'s groups in the roster that is not busy with an order (the order goes to
        /// the VEHICLE, so it is the vehicle that is busy), or Null.</summary>
        /// <summary>
        /// ⭐ <c>CE-13315</c> — a free vehicle of this kind on the HQ's roster. ⭐⭐ <c>CE-13316</c> (IR-26 / SD-13): the NEAREST one to the scene, and — when
        /// <paramref name="withinSeconds"/> is given — only one that could actually get there in that time, so a patrol car two districts away is not sent
        /// while a station could launch one. 📐 Reach is judged at <see cref="AnswerSpeedMps"/>, a town car's average through traffic.
        /// </summary>
        private static Entity FreeVehicle(EntityRepository world, Entity self, SupportAsset kind, Vector3 at, float withinSeconds, int slot)
        {
            if (!world.HasComponent<UnitRoster>(self)) return Entity.Null;
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            var best = Entity.Null;
            float bestM = float.MaxValue;
            float reachM = withinSeconds > 0f ? withinSeconds * AnswerSpeedMps : float.MaxValue;
            for (int i = 0; i < roster.Count; i++)
            {
                var g = roster.SubordinateEntities[i];
                if (g.IsNull || !world.IsAlive(g) || KindOf(world, g) != kind) continue;
                var v = CarOf(world, g);   // ⭐ CE-15042 — an adopted patrol car is its own vehicle
                if (v.IsNull || !CombatLife.IsAlive(world, v) || JustOrdered(world, self, v)) continue;
                // ⭐ CE-13432 S3 — one a closed incident sent home is free on its way there
                if ((CommandOrders.Busy(world, self, v) || OnFireMission(world, v)) && !GoingHome(world, self, CommandPictureOps.NetIdOf(world, v))) continue;
                if (IsAircraft(world, v)) continue;   // ⭐ CE-13357 — a road run is a CAR's: the police helicopter is the police too, but it watches (Helicopters)
                if (HeldElsewhere(world, self, slot, CommandPictureOps.NetIdOf(world, v))) continue;   // ⭐ CE-13432 — another incident's
                if (!world.HasComponent<SimTransform>(v)) { if (best.IsNull) best = v; continue; }
                var p = (Vector3)world.GetComponentRO<SimTransform>(v).Position;
                float m = new Vector2(p.X - at.X, p.Y - at.Y).Length();
                if (m > reachM || m >= bestM) continue;
                bestM = m; best = v;
            }
            return best;
        }

        /// <summary>⭐ <c>CE-13315</c> — the roster's station of <paramref name="service"/> nearest to <paramref name="to"/> that holds a vehicle of the service in
        /// stock (<paramref name="type"/>), or Null.</summary>
        private static Entity NearestStation(EntityRepository world, Entity self, EmergencyService service, Vector3 to, out long type, bool air = false)
        {
            type = 0;
            var found = Entity.Null;
            if (!world.HasComponent<UnitRoster>(self) || !world.IsComponentTypeRegistered<DroneStock>()
                || !world.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>()) return found;
            var db = world.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>()!;
            float best = float.MaxValue;
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            for (int i = 0; i < roster.Count; i++)
            {
                var a = roster.SubordinateEntities[i];
                if (a.IsNull || !world.IsAlive(a) || !CombatLife.IsAlive(world, a) || KindOf(world, a) != SupportAsset.EmergencyStation) continue;
                if (!CombatTkb.TryGetTemplate(world, a, out var t) || t.GetDescriptor<StationDto>()?.Service != (service is EmergencyService.ArmedResponse or EmergencyService.Marksman ? EmergencyService.Police : service)) continue;   // ⭐ CE-13391 — a police station keeps it
                if (!world.HasComponent<DroneStock>(a) || !world.HasComponent<SimTransform>(a)) continue;
                var p = world.GetComponentRO<SimTransform>(a).Position;
                float d = Vector2.Distance(new Vector2(p.X, p.Y), new Vector2(to.X, to.Y));
                if (d >= best) continue;
                ref readonly var stock = ref world.GetComponentRO<DroneStock>(a);
                for (int s = 0; s < DroneStock.Slots; s++)
                {
                    long held = stock.TypeAt(s);
                    if (held == 0 || stock.CountAt(s) == 0) continue;
                    if (!db.TryGetByType((TkbTypeId)held, out var v) || v?.GetDescriptor<EmergencyServiceDto>()?.Service != service) continue;
                    if ((v.GetDescriptor<LocomotionDto>()?.Class == LocomotionClass.Rotorcraft) != air) continue;   // ⭐ CE-13357 — a car for a road call, a helicopter to watch
                    found = a; type = held; best = d;
                    break;
                }
            }
            return found;
        }

        /// <summary>⭐ <c>CE-13315</c> — the group's vehicle of the emergency services: its first roster member when that is a vehicle whose type has
        /// <c>EmergencyServiceDto</c>, else Null.</summary>
        public static Entity VehicleOf(EntityRepository w, Entity group)
        {
            if (!w.HasComponent<UnitRoster>(group)) return Entity.Null;
            ref readonly var roster = ref w.GetComponentRO<UnitRoster>(group);
            if (roster.Count == 0) return Entity.Null;
            var first = roster.SubordinateEntities[0];
            return !first.IsNull && w.IsAlive(first) && ServiceOf(w, first) != null ? first : Entity.Null;
        }

        /// <summary>⭐⭐ <c>CE-15042</c> / <c>CE-13378</c> / <c>CE-13387</c> — THE responder's vehicle: a patrol car standing alone is its own, a group's is its <see cref="VehicleOf"/>.
        /// ⛔ Asking <see cref="VehicleOf"/> alone left an adopted car without a lead, a cordon or an arrest, its officers aboard.</summary>
        public static Entity CarOf(EntityRepository w, Entity g) => BareCar(w, g) ? g : VehicleOf(w, g);

        internal static EmergencyServiceDto? ServiceOf(EntityRepository w, Entity a)
            => CombatTkb.TryGetTemplate(w, a, out var t) ? t.GetDescriptor<EmergencyServiceDto>() : null;

        /// <summary>⭐ <c>CE-13315</c> — the HQ takes under it every live station post of its force within <c>ServiceAreaM</c> that has no commander yet
        /// (<c>CmdAssignSubordinate</c>, Support). Once, on its first tick; in the brains' parallel phase the publish is a follow-up.</summary>
        private static void AdoptStations(in SupportCommandParams p, Entity self, EntityRepository world)
        {
            if (!world.IsComponentTypeRegistered<EntityInfo>() || !world.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.TkbIdentity>()
                || !world.HasComponent<EntityInfo>(self) || !world.HasComponent<SimTransform>(self)) return;
            var force = world.GetComponentRO<EntityInfo>(self).ForceId;
            var here = world.GetComponentRO<SimTransform>(self).Position;
            foreach (var e in world.Query().With<Fdp.Toolkit.Replication.Components.TkbIdentity>().With<EntityInfo>().With<SimTransform>().Build())
            {
                // ⭐ CE-15042 — its stations AND its own emergency CARS on the street (a patrol car on its beat, no commander): 📐 the HQ never had them, so a call
                //   near a patrolling car was answered from a station's stock (ir-patrol)
                if (e.Equals(self) || world.GetComponentRO<EntityInfo>(e).ForceId != force || !CombatLife.IsAlive(world, e)
                    || !(DroneStrikeGroups.IsStation(world, e) || BareCar(world, e))) continue;
                if (world.IsComponentTypeRegistered<UnitSubordinate>() && world.HasComponent<UnitSubordinate>(e)
                    && !world.GetComponentRO<UnitSubordinate>(e).Commander.IsNull) continue;
                var at = world.GetComponentRO<SimTransform>(e).Position;
                if (Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(here.X, here.Y)) > p.ServiceAreaM) continue;
                if (ParallelReadCheck.Defers(world)) ParallelReadCheck.CurrentBatch!.Later(AdoptAfterPhase.Instance, self, 0, (long)e.PackedValue);
                else Adopt(world, self, e);
            }
        }

        private static void Adopt(EntityRepository world, Entity hq, Entity station)
        {
            if (world.Bus.IsRegistered<CmdAssignSubordinate>())
                world.Bus.Publish(new CmdAssignSubordinate { Subordinate = station, Commander = hq, Designation = TacticalDesignation.Support });
        }

        private sealed class AdoptAfterPhase : Fdp.Core.Jobs.IPhaseFollowUp
        {
            public static readonly AdoptAfterPhase Instance = new();
            public void Apply(EntityRepository repo, Entity e, int code, long arg) => Adopt(repo, e, new Entity((ulong)arg));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13023</c> (📄 docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md §7, §14.10a) — the accepted drone strike, once its kill-chain delay
        /// (D-5) has passed: the first free drone HQ is tasked on the point AS REPORTED (a target that moved or hid in the meantime is really lost). The
        /// delay is the HQ's — the command post's authorisation — so no executor keeps a timer. A drone TEAM (a unit) is given its <c>DroneTeam</c> play
        /// on the point (watch and strike there); any other drone HQ (the post) the neutral <c>Order.Strike</c> (<see cref="StrikeOrder"/>), which its
        /// strike play (CE-13085) fulfils. None free when due ⇒ it waits.
        /// </summary>
        private static void DroneStrike(ref SupportCommandState ws, Entity self, EntityRepository world, SimInstant now)
        {
            if (ws.DronePending == 0 || now < ws.DroneDue) return;
            var hq = Free(world, self, SupportAsset.DroneHq, Entity.Null);
            if (hq.IsNull) return;
            var json = Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed;
            if (SquadManeuverRunner.IsUnit(world, hq))
                CommandOrders.Assign(world, self, hq, BehaviorNames.DroneTeam,
                    JsonSerializer.Serialize(new DroneTeamParamsJsonDto { Watch = ws.DronePoint, Strike = ws.DronePoint }, json), newOrder: true);
            else
                CommandOrders.Order(world, self, hq, nameof(OrderKind.Strike), JsonSerializer.Serialize(new StrikeOrder { Location = ws.DronePoint }, json), newOrder: true);
            ws.DronePending = 0;
            ws.DroneStrikes++;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2442</c> D-2 (📄 docs/designs/minefields/DESIGN_Minefields.md §13) — an <c>Engineers</c> request: a free engineer unit breaches the
        /// field at the request's point along the requester's line; when the HQ's side does not know the field in full, the unit's man first
        /// recons it (<c>ReconMinefield</c>, Mark) and the breach follows when it is marked or his walk ends. One job at a time.
        /// </summary>
        private static void Engineers(ref SupportCommandState ws, Entity self, EntityRepository world, SimInstant now)
        {
            if (ws.EngPhase != 0) { AdvanceEngineers(ref ws, self, world, now); return; }
            int req = CommandPictureOps.FirstRequest(world, self, RequestKind.Engineers);
            if (req < 0) return;
            var request = world.GetComponentRO<CommandPicture>(self).Requests.Items[req];
            var unit = Free(world, self, SupportAsset.Engineers, Entity.Null);
            if (unit.IsNull || !EngineersAnswer.FieldAt(world, request.At, out var field, out int fieldNetId)) return;   // waits in the picture
            var from = Fdp.Toolkit.Replication.Services.NetworkIdResolver.ResolveNetworkId(world, request.FromNetId);
            if (from.IsNull) from = SubordinateByNetId(world, self, request.FromNetId);
            var fromAt = !from.IsNull && world.HasComponent<SimTransform>(from) ? world.GetComponentRO<SimTransform>(from).Position
                       : world.HasComponent<SimTransform>(self) ? world.GetComponentRO<SimTransform>(self).Position : request.At;
            ws.EngFieldNetId = fieldNetId;
            ws.EngUnitPacked = (long)unit.PackedValue;
            ws.EngNear = request.At;
            ws.EngFar = EngineersAnswer.FarSide(world, field, fromAt, request.At);
            ws.EngSince = now;
            ws.EngineerJobs++;
            var man = EngineersAnswer.KnowsInFull(world, self, field) ? Entity.Null : EngineersAnswer.ManOf(world, unit);
            if (man.IsNull) OrderBreach(ref ws, self, world, unit, now);
            else
            {
                var json = Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed;
                CommandOrders.Assign(world, self, man, BehaviorNames.ReconMinefield, JsonSerializer.Serialize(new ReconMinefieldParamsJsonDto
                {
                    Field = new Fdp.Toolkit.Replication.EntityLink(new Fdp.Toolkit.Replication.EntityRef(fieldNetId)), At = request.At, Mark = true,
                }, json), newOrder: true);
                ws.EngManPacked = (long)man.PackedValue;
                ws.EngPhase = 1;
            }
            CommandPictureOps.Answered(world, self, req);
            ws.Answered++;
        }

        private static void AdvanceEngineers(ref SupportCommandState ws, Entity self, EntityRepository world, SimInstant now)
        {
            var unit = new Entity((ulong)ws.EngUnitPacked);
            if (!world.IsAlive(unit)) { ws.EngPhase = 0; return; }
            if (now - ws.EngSince < OrderGraceSeconds) return;   // an order lands a tick later
            if (ws.EngPhase == 1)
            {
                var man = new Entity((ulong)ws.EngManPacked);
                var field = Fdp.Toolkit.Replication.Services.NetworkIdResolver.ResolveNetworkId(world, ws.EngFieldNetId);
                bool marked = !field.IsNull && EngineersAnswer.KnowsInFull(world, self, field);
                bool walking = world.IsAlive(man) && CurrentOrders.Of(world, man) is { Exists: true, Paused: false };
                if (marked || !walking) OrderBreach(ref ws, self, world, unit, now);
                return;
            }
            if (CurrentOrders.Of(world, unit) is { Exists: true, Paused: false }) return;   // the breach still runs
            ws.EngPhase = 0;
        }

        private static void OrderBreach(ref SupportCommandState ws, Entity self, EntityRepository world, Entity unit, SimInstant now)
        {
            var json = Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed;
            CommandOrders.Assign(world, self, unit, BehaviorNames.Breach, JsonSerializer.Serialize(new BreachParamsJsonDto
            {
                Field = new Fdp.Toolkit.Replication.EntityLink(new Fdp.Toolkit.Replication.EntityRef(ws.EngFieldNetId)), Start = new Fdp.Toolkit.Replication.PointLink(ws.EngNear), End = new Fdp.Toolkit.Replication.PointLink(ws.EngFar),
            }, json), newOrder: true);
            ws.EngPhase = 2;
            ws.EngSince = now;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4617</c> (B-5, RS-7; DESIGN_Radar_SAM.md) — SEAD FIRST: a FRESH air-defence element in the picture (a SPOT — the side's direction
        /// finding locates a radiating radar, CE-4617's <c>EmitterLocatingSystem</c>) is struck by the first free of a strike plane, a battery
        /// (fire for effect), an armed drone — whether or not a fire support asked for it (before, an air defence was struck only while
        /// answering a request near it, HQ-7 below). One strike per tick; an asset still on its strike is busy, so a still-fresh element is
        /// struck again once one is free.
        /// </summary>
        private static void Sead(in SupportCommandParams p, ref SupportCommandState ws, Entity self, EntityRepository world, SimInstant now)
        {
            ref readonly var picture = ref world.GetComponentRO<CommandPicture>(self);
            int pick = -1;
            for (int i = 0; i < picture.Elements.Count; i++)
            {
                ref readonly var e = ref picture.Elements.Items[i];
                if (e.Count == 0 || (e.Equipment & ElementEquipment.AirDefence) == 0 || now - e.ObservedAt > p.AirDefenceFreshSeconds) continue;
                if (pick < 0 || e.ObservedAt > picture.Elements.Items[pick].ObservedAt) pick = i;
            }
            if (pick < 0 || (ws.LastSeadAt > 0d && now - ws.LastSeadAt < SeadIntervalSeconds)) return;
            var at = picture.Elements.Items[pick].At;
            var json = Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed;
            var plane = Free(world, self, SupportAsset.StrikePlane, Entity.Null);
            if (!plane.IsNull)
            {
                CommandOrders.Order(world, self, plane, nameof(OrderKind.Strike), JsonSerializer.Serialize(new StrikeOrder { Location = at }, json), newOrder: true);
                ws.AirDefenceStrikes++;
                ws.LastSeadAt = now;
                return;
            }
            var battery = Free(world, self, SupportAsset.Battery, Entity.Null);
            if (!battery.IsNull)
            {
                CommandOrders.Order(world, self, battery, nameof(OrderKind.Strike),
                    JsonSerializer.Serialize(new StrikeOrder { Location = at, Method = FireMissionMethod.FireForEffect }, json), newOrder: true);
                ws.AirDefenceStrikes++;
                ws.LastSeadAt = now;
                return;
            }
            var drone = FreeDrone(world, self);
            if (!drone.IsNull)
            {
                CommandOrders.Order(world, self, drone, nameof(OrderKind.Strike), JsonSerializer.Serialize(new StrikeOrder { Location = at }, json), newOrder: true);
                ws.AirDefenceStrikes++;
                ws.LastSeadAt = now;
            }
        }

        /// <summary>⭐ <c>CE-4617</c> — at most one SEAD order this often (s).</summary>
        public const float SeadIntervalSeconds = 5f;

        /// <summary>⭐ <c>CE-4617</c> — the first live, free ARMED DRONE (an unmanned aircraft, SISO air category 50) in the roster.</summary>
        private static Entity FreeDrone(EntityRepository world, Entity self)
        {
            if (!world.HasComponent<UnitRoster>(self)) return Entity.Null;
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            for (int i = 0; i < roster.Count; i++)
            {
                var a = roster.SubordinateEntities[i];
                if (a.IsNull || !world.IsAlive(a) || !CombatLife.IsAlive(world, a)) continue;
                if (KindOf(world, a) != SupportAsset.AttackHelicopter || !RadarSamNodes.Unmanned(world, a)) continue;
                if (CommandOrders.Busy(world, self, a) || OnFireMission(world, a) || JustOrdered(world, self, a)) continue;
                return a;
            }
            return Entity.Null;
        }

        private static readonly int SupportCommandHash = BehaviorHash.FromName(BehaviorNames.SupportCommand);

        /// <summary>⭐ <c>CE-2314</c> (as AT-13 / DA-55) — the unit's task is NOT the headquarters play. <c>BasicPlatoonSop</c>'s hold row asks it:
        /// an HQ answers reports — holding it on a SPOT ordered its helicopter, its jet and its reserve to hold (measured live, the flagship
        /// <c>uc-urban-battle</c>: a SPOT from the reserve paused <c>SupportCommand</c> and every asset went <c>PlatformHold</c>).</summary>
        [Fbt.Kernel.SharedAiCondition]
        public static bool NotCommandingSupport(Entity self, EntityRepository world)
            => !world.HasComponent<BehaviorState>(self) || world.GetComponentRO<BehaviorState>(self).ActiveBehaviorHash != SupportCommandHash;

        /// <summary>HQ-7 — a fresh AirDefence element within <paramref name="metres"/> of <paramref name="point"/>, the nearest.</summary>
        private static bool AirDefenceNear(EntityRepository world, Entity self, Vector3 point, float metres, float freshSeconds, SimInstant now, out Vector3 at)
        {
            at = default;
            ref readonly var picture = ref world.GetComponentRO<CommandPicture>(self);
            float best = float.MaxValue;
            for (int i = 0; i < picture.Elements.Count; i++)
            {
                ref readonly var e = ref picture.Elements.Items[i];
                if (e.Count == 0 || (e.Equipment & ElementEquipment.AirDefence) == 0 || now - e.ObservedAt > freshSeconds) continue;
                float d = Vector2.Distance(new Vector2(e.At.X, e.At.Y), new Vector2(point.X, point.Y));
                if (d <= metres && d < best) { best = d; at = e.At; }
            }
            return best < float.MaxValue;
        }

        /// <summary><see cref="Free"/> asked for no incident: one's units are not kept from it.</summary>
        public const int NoIncidentFilter = int.MinValue;

        /// <summary>The first live, free asset of <paramref name="kind"/> in the HQ's roster (never <paramref name="not"/>), or Null. ⭐ CE-4589 —
        /// <paramref name="slots"/> ≠ 0 ⇒ only roster slots whose bit is set (the designated reserve, HQ-11).</summary>
        public static Entity Free(EntityRepository world, Entity self, SupportAsset kind, Entity not, int slots = 0, int incident = NoIncidentFilter)
        {
            if (!world.HasComponent<UnitRoster>(self)) return Entity.Null;
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            for (int i = 0; i < roster.Count; i++)
            {
                if (slots != 0 && (i >= 32 || (slots & (1 << i)) == 0)) continue;
                var a = roster.SubordinateEntities[i];
                if (a.IsNull || a.Equals(not) || !world.IsAlive(a) || !CombatLife.IsAlive(world, a)) continue;
                if (KindOf(world, a) != kind || CommandOrders.Busy(world, self, a) || OnFireMission(world, a) || JustOrdered(world, self, a)) continue;
                if (kind == SupportAsset.StrikePlane && !PlaneReady(world, a)) continue;   // ⭐ CE-13143
                if (incident != NoIncidentFilter && HeldElsewhere(world, self, incident, UnitId(world, a))) continue;   // ⭐ CE-13432
                return a;
            }
            return Entity.Null;
        }

        /// <summary>⭐ <c>CE-13143</c> (Airfields §12b R-4) — a plane can be sent: not going home or being turned round (<see cref="ReturnToBaseBehavior.Runs"/>: refuelled and rearmed at its end), not taxiing, taking off or landing, and with something
        /// left to drop or fire.</summary>
        public static bool PlaneReady(EntityRepository world, Entity plane)
        {
            if (ReturnToBaseBehavior.Runs(world, plane) || ReturnToBaseBehavior.OrdnanceSpent(world, plane)) return false;
            return !world.HasComponent<Fdp.Toolkit.Navigation.NavigationStatus>(plane)
                   || world.GetComponentRO<Fdp.Toolkit.Navigation.NavigationStatus>(plane).Phase is not (Fdp.Toolkit.Navigation.NavigationPhase.Taxiing or Fdp.Toolkit.Navigation.NavigationPhase.AwaitingClearance
                       or Fdp.Toolkit.Navigation.NavigationPhase.TakingOff or Fdp.Toolkit.Navigation.NavigationPhase.Landing);
        }

        private static readonly int[] MoveHashes =
        {
            BehaviorHash.FromName(BehaviorNames.MoveToLocation), BehaviorHash.FromName(BehaviorNames.FollowRoute),
            BehaviorHash.FromName(BehaviorNames.AdvanceTo), BehaviorHash.FromName(BehaviorNames.SquadMarch),
            BehaviorHash.FromName(BehaviorNames.InfantrySquadMove), BehaviorHash.FromName(BehaviorNames.PersonMove),
            BehaviorHash.FromName(BehaviorNames.PlatformMove), BehaviorHash.FromName(BehaviorNames.AirPlatformMove),
            BehaviorHash.FromName(BehaviorNames.PlatoonConvoy), BehaviorHash.FromName(BehaviorNames.PlatformConvoy),
            BehaviorHash.FromName(BehaviorNames.CityPatrol),   // ⭐ CE-15042 — a beat is a move: the HQ re-tasks a patrolling car (IR-26, the CE-5047 ruling's "a patrol")
        };

        /// <summary>
        /// ⭐ <c>CE-5047</c> (Command Chain §8d, the <c>Free</c>/<c>Busy</c> gap; user-approved lean 2026-11-23: "busy = any running Superior order") — the
        /// asset runs a task from a superior — whoever gave it (a scenario's author, another commander) — that is more than a MOVE: an attack, a
        /// strike, a defence, a search. The HQ does not take it off that. ⭐ A move (a patrol, a transit, a march, a convoy) stays the HQ's to
        /// re-task: 📐 <c>uc-a10-zu23-dry</c> and <c>uc-urban-battle</c> author their A-10 on a <c>FollowRoute</c> and the HQ's SEAD strike pulls it
        /// off that route. An idle asset is free as before. 📐 Found on the Stechovice showcase: the HQ took the Apache off its authored attack,
        /// and (96 s) ordered the village platoon off its authored <c>PlatoonAttack</c> to reinforce the riverbank.
        /// </summary>
        private static bool OnFireMission(EntityRepository world, Entity asset)
        {
            if (!world.HasComponent<BehaviorState>(asset)) return false;
            ref readonly var bs = ref world.GetComponentRO<BehaviorState>(asset);
            if (bs.Origin != BehaviorOrigin.Superior || bs.ActiveBehaviorHash == BehaviorIds.None) return false;
            for (int i = 0; i < MoveHashes.Length; i++) if (bs.ActiveBehaviorHash == MoveHashes[i]) return false;
            return true;
        }

        /// <summary>An order given this recently has not reached the asset's brain yet (it runs from the next frame): still busy (s).</summary>
        public const float OrderGraceSeconds = 2f;

        private static bool JustOrdered(EntityRepository world, Entity self, Entity a)
        {
            if (!world.HasComponent<CommandPicture>(self)) return false;
            ref readonly var picture = ref world.GetComponentRO<CommandPicture>(self);
            int row = CommandPictureOps.RowOf(picture, CommandPictureOps.NetIdOf(world, a));
            return row >= 0 && picture.Subordinates.Items[row].OrderedAt > 0f
                   && CommandPictureOps.Now(world) - picture.Subordinates.Items[row].OrderedAt < OrderGraceSeconds;
        }

        /// <summary>HQ-6 — an asset's kind: an armed rotorcraft · an armed fixed-wing · an artillery battery unit · another unit.</summary>
        public static SupportAsset KindOf(EntityRepository world, Entity a)
        {
            if (SquadManeuverRunner.IsUnit(world, a) && EngineersAnswer.HasClearer(world, a)) return SupportAsset.Engineers;   // ⭐ CE-2442 D-2 — before GroundUnit
            if (SquadManeuverRunner.IsUnit(world, a) && DroneTeamBehavior.IsDroneTeam(world, a)) return SupportAsset.DroneHq;   // ⭐ CE-13023 — before GroundUnit
            if (DroneStrikeGroups.IsStation(world, a)) return SupportAsset.EmergencyStation;   // ⭐ CE-13315 — before the drone post
            if (CombatTkb.TryGetTemplate(world, a, out var hqType) && Fdp.Toolkit.Motion.DroneHqs.IsDronePost(hqType)) return SupportAsset.DroneHq;   // the post (⛔ not an emergency station, CE-13294)
            if (BareCar(world, a))   // ⭐ CE-15042 — a car of the service standing alone in the roster (a patrol car the HQ adopted)
                return ServiceOf(world, a)!.Service == EmergencyService.Ambulance ? SupportAsset.Ambulance : SupportAsset.Police;
            if (SquadManeuverRunner.IsUnit(world, a) && VehicleOf(world, a) is var vehicle && !vehicle.IsNull
                && ServiceOf(world, vehicle)!.Service is EmergencyService.Ambulance or EmergencyService.Police or EmergencyService.Fire or EmergencyService.News or EmergencyService.ArmedResponse or EmergencyService.Marksman)   // ⭐ CE-13315 — before GroundUnit
                return ServiceOf(world, vehicle)!.Service switch
                {
                    EmergencyService.Ambulance => SupportAsset.Ambulance,
                    EmergencyService.Police => SupportAsset.Police,
                    EmergencyService.ArmedResponse => SupportAsset.ArmedResponse,   // ⭐ CE-13391
                    EmergencyService.Marksman => SupportAsset.None,   // ⭐ CE-13465 — sent for its animal only (Helicopters)
                    EmergencyService.News => SupportAsset.None,   // ⭐ CE-13357 — a news crew is nobody's support: never a reinforcement (it watches, Helicopters)
                    _ => SupportAsset.FireService,   // ⭐ CE-13356 — a station's engine joins as a group: it is the fire service, not a ground unit
                };
            if (SquadManeuverRunner.IsUnit(world, a))
                return world.HasComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>(a)
                       && world.GetComponentRO<Fdp.Toolkit.Replication.Components.TkbIdentity>(a).TkbType == Hrot.Map.Common.TkbEntityTypes.Unit_ArtilleryBattery
                    ? SupportAsset.Battery : SupportAsset.GroundUnit;
            if (IsFireEngine(world, a)) return SupportAsset.FireService;   // ⭐ CE-2615 — before the mount test: its water mount is no strike weapon
            if (IsGunboat(world, a)) return SupportAsset.Gunboat;   // ⭐ CE-13120 — before the mount test: a Swift's guns are on its stations, not its own
            if (CombatTkb.MountOf(world, a, 0) == null) return SupportAsset.None;
            var loco = Fdp.Toolkit.Motion.Locomotions.Of(world, a);
            return loco == Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft ? SupportAsset.AttackHelicopter
                 : loco == Fdp.Toolkit.Tkb.Domain.LocomotionClass.FixedWing ? SupportAsset.StrikePlane : SupportAsset.None;
        }

        /// <summary>⭐ <c>CE-2615</c> — a fire engine: a wheeled or tracked vehicle whose first mount throws water (the roof monitor). ⛔ A man with a hose is not one.</summary>
        public static bool IsFireEngine(EntityRepository world, Entity a)
        {
            var loco = Fdp.Toolkit.Motion.Locomotions.Of(world, a);
            if (loco != Fdp.Toolkit.Tkb.Domain.LocomotionClass.Wheeled && loco != Fdp.Toolkit.Tkb.Domain.LocomotionClass.Tracked) return false;
            return CombatTkb.MountOf(world, a, 0) is { } m && m.Category == Fdp.Toolkit.Tkb.Domain.WeaponCategory.WaterCannon;
        }

        /// <summary>⭐ <c>CE-13120</c> (SR-7) — a boat (<see cref="Fdp.Toolkit.Motion.MotionDomain.Naval"/>) with a gun of its own, or a weapon standing in one of its STATIONS.</summary>
        public static bool IsGunboat(EntityRepository world, Entity a)
        {
            if (Fdp.Toolkit.Motion.Locomotions.DomainOf(Fdp.Toolkit.Motion.Locomotions.Of(world, a)) != Fdp.Toolkit.Motion.MotionDomain.Naval) return false;
            if (CombatTkb.MountOf(world, a, 0) != null) return true;
            if (!world.IsComponentTypeRegistered<CarrierStations>() || !world.HasComponent<CarrierStations>(a) || !world.HasComponent<PassengerBuffer>(a)) return false;
            ref readonly var stations = ref world.GetComponentRO<CarrierStations>(a);
            ref readonly var held = ref world.GetComponentRO<PassengerBuffer>(a);
            for (int i = 0; i < PassengerBuffer.Capacity; i++)
                if (stations.IsStation(i) && (stations.StowedMask & (1 << i)) == 0 && !held.Passengers[i].IsNull) return true;   // a stowed station is carried, not fired from
            return false;
        }

        /// <summary>A fresh enemy element counts as the threat for a company's line this long after it was seen (s).</summary>
        public const float ThreatFreshSeconds = 120f;

        /// <summary>⭐ <c>CE-4589</c> (HQ-12) — the reinforcement's play by its ECHELON (<see cref="Fdp.Toolkit.Squad.Echelon"/>): a company holds a line
        /// at the point facing the HQ picture's nearest fresh element (none ⇒ north), a platoon <c>PlatoonDefend</c> 60 m, a squad <c>SquadDefend</c> 40 m.</summary>
        public static (string Behaviour, string Json) ReinforceOrder(EntityRepository world, Entity self, Entity unit, Vector3 at, SimInstant now)
        {
            var json = Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed;
            int depth = Fdp.Toolkit.Squad.Echelon.DepthOf(world, unit);
            if (depth >= Fdp.Toolkit.Squad.Echelon.Company)
            {
                var dto = new DefendOrder { Position = at };   // ⭐ R-8300 — the neutral Defend order (every echelon's play reads it)
                if (NearestThreat(world, self, at, now, out var t)) dto.Threat = t;   // none ⇒ zero = north of the line
                return (BehaviorNames.CompanyDefend, JsonSerializer.Serialize(dto, json));
            }
            return depth == Fdp.Toolkit.Squad.Echelon.Platoon
                ? (BehaviorNames.PlatoonDefend, JsonSerializer.Serialize(new DefendOrder { Position = at, SearchRadius = PlatoonDefendMetres }, json))
                : (BehaviorNames.SquadDefend, JsonSerializer.Serialize(new DefendOrder { Position = at, SearchRadius = SquadDefendMetres }, json));
        }

        /// <summary>The HQ picture's nearest fresh (≤ <see cref="ThreatFreshSeconds"/>) enemy element to <paramref name="point"/>.</summary>
        private static bool NearestThreat(EntityRepository world, Entity self, Vector3 point, SimInstant now, out Vector3 at)
        {
            at = default;
            if (!world.HasComponent<CommandPicture>(self)) return false;
            ref readonly var picture = ref world.GetComponentRO<CommandPicture>(self);
            float best = float.MaxValue;
            for (int i = 0; i < picture.Elements.Count; i++)
            {
                ref readonly var e = ref picture.Elements.Items[i];
                if (e.Count == 0 || now - e.ObservedAt > ThreatFreshSeconds) continue;
                float d = Vector2.Distance(new Vector2(e.At.X, e.At.Y), new Vector2(point.X, point.Y));
                if (d < best) { best = d; at = e.At; }
            }
            return best < float.MaxValue;
        }

        /// <summary>A roster member whose picture id is <paramref name="netId"/> (a world with no network: its handle).</summary>
        private static Entity SubordinateByNetId(EntityRepository world, Entity self, int netId)
        {
            if (!world.HasComponent<UnitRoster>(self)) return Entity.Null;
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            for (int i = 0; i < roster.Count; i++)
                if (CommandPictureOps.NetIdOf(world, roster.SubordinateEntities[i]) == netId) return roster.SubordinateEntities[i];
            return Entity.Null;
        }
    }
}

namespace Hrot.AI.Behaviors.Orders
{
    /// <summary>⭐ <c>CE-2312</c> (HQ-6) — the authored contract of the HQ's <c>SupportCommand</c>. A zero field keeps its default.</summary>
    [Fdp.Core.ParamsDto]
    [StructLayout(LayoutKind.Sequential)]
    public struct SupportCommandParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.SupportCommand;

        /// <summary>An air defence reported within this of the fire support's point is struck first (m); 0 = 2000.</summary>
        [System.Text.Json.Serialization.JsonPropertyName("AirDefenceMetres")]
        public float AirDefenceMetres;

        /// <summary>A reported air defence is a threat this long after it was observed (s); 0 = 120.</summary>
        [System.Text.Json.Serialization.JsonPropertyName("AirDefenceFreshSeconds")]
        public float AirDefenceFreshSeconds;

        /// <summary>⭐ <c>CE-4589</c> (HQ-11) — the roster slots held as the battalion's RESERVE (bit k = slot k); a Reinforce is answered only from
        /// them. 0 = any free ground unit (as before).</summary>
        [System.Text.Json.Serialization.JsonPropertyName("Reserve")]
        public int Reserve;

        /// <summary>⭐ <c>CE-13023</c> (D-5) — the kill chain's delay: a FireSupport a drone HQ answers is struck this long after the HQ accepted it (s).
        /// 0 = 45 (a networked front); a 2023 front 180–300.</summary>
        [System.Text.Json.Serialization.JsonPropertyName("DroneStrikeDelaySeconds")]
        public float DroneStrikeDelaySeconds;
        /// <summary>⭐ <c>CE-13315</c> — the radius (m) within which the HQ takes its force's unsubordinated station posts (0 ⇒ 3000).</summary>
        [System.Text.Json.Serialization.JsonPropertyName("serviceAreaM")]
        public float ServiceAreaM;

        /// <summary>⭐ <c>CE-13315</c> (§21.5) — a responder's vehicle this near the incident's point is on scene (m; 0 ⇒ 60).</summary>
        [System.Text.Json.Serialization.JsonPropertyName("onSceneM")]
        public float OnSceneM;

        /// <summary>⭐ <c>CE-13315</c> — how long the police secure the scene before work starts without their report (s; 0 ⇒ 120).</summary>
        [System.Text.Json.Serialization.JsonPropertyName("standoffSeconds")]
        public float StandoffSeconds;

        /// <summary>⭐ <c>CE-13315</c> — how long work waits for police that do not come (s; 0 ⇒ 300).</summary>
        [System.Text.Json.Serialization.JsonPropertyName("noPoliceSeconds")]
        public float NoPoliceSeconds;

        /// <summary>⭐ <c>CE-13315</c> — a request farther than this from the incident's point does not move it (m; 0 ⇒ 300).</summary>
        [System.Text.Json.Serialization.JsonPropertyName("incidentMergeM")]
        public float IncidentMergeM;

        /// <summary>⭐ <c>CE-13315</c> slice C — the outer ring of the scene (m; 0 ⇒ 150): the rendezvous lies beyond it.</summary>
        [System.Text.Json.Serialization.JsonPropertyName("outerRingM")]
        public float OuterRingM;

        /// <summary>⭐ <c>CE-13315</c> slice C — how long the scene plan's answers are waited for (s; 0 ⇒ 10).</summary>
        [System.Text.Json.Serialization.JsonPropertyName("sceneWaitSeconds")]
        public float SceneWaitSeconds;
    }
}
