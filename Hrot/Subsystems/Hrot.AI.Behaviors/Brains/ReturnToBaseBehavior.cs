using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Spatial.Eqs;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.Map.Definitions.Behavior;
using static Hrot.AI.Behaviors.Brains.TreeNodeIds;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>⭐ <c>CE-13142</c> — where a plane's return stands. Runtime only: it takes no authored parameter.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct ReturnToBaseState
    {
        /// <summary>0 choosing a spot · 1 landing · 2 parked, turned round.</summary>
        public byte Stage;
        /// <summary>1 = it asks for another runway (the divert).</summary>
        public byte Diverting;
        /// <summary>A helicopter: 0 on its way over the spot, 1 coming down on it.</summary>
        public byte Down;
        /// <summary>The runway it lands on: its home, or the one it diverted to.</summary>
        public Vector3 RunwayA, RunwayB;
        /// <summary>When this stage began · when it first came near the gate (0 = not yet).</summary>
        public SimInstant Since, GateSince;
        /// <summary>⭐ <c>CE-14032</c> (§77) — a helicopter's spot on a SHIP: her network id (0 = ashore) and the place in her frame. She sails; a world point would not.</summary>
        public int SpotShip;
        public Vector3 SpotOnShip;
        /// <summary>Diverts made (a test / diagnostics probe).</summary>
        public int Diverts;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13142</c> (📄 docs/designs/air-attack/DESIGN_Airfields_And_Runways.md §19; §12a B1, §12b R-5) — a plane GOES HOME: a free parking spot at its <see cref="HomeRunway"/> (EQS, less those another plane's claim holds), one
    /// landing move there (the end, the claim and the release are <see cref="AirfieldUse"/>'s; the flying is the motion node's), and once parked its TURNAROUND — rearmed at the end of it (refuelled meanwhile,
    /// <see cref="DroneBatterySystem"/>). Near the gate for <see cref="DivertSeconds"/> and still not down ⇒ the nearest OTHER runway; none ⇒ it keeps trying. Writes only itself; its weapons after the phase.
    /// </summary>
    public static class ReturnToBaseBehavior
    {
        public const float DivertSeconds = 300f;
        /// <summary>It turns for home with this share of its fuel left (the drones' reserve, <c>DroneReconBehavior.ReserveShare</c>).</summary>
        public const float ReserveShare = 0.2f;
        /// <summary>An unanswered question is given up after this long (s); a spot another claims this near is taken (m); other runways are looked for this far (m); below this over the runway it lands, whatever the time (m).</summary>
        public const float AskSeconds = 10f, SpotTakenM = 12f, DivertRadiusM = 200_000f, CommittedM = 60f;
        /// <summary>A helicopter is over its spot within this (m).</summary>
        public const float SpotRadiusM = 1.5f;
        /// <summary>It flies to this height over its spot (m), then comes straight down.</summary>
        public const float OverSpotM = 30f;
        private const int SpotSite = 0x13142001, RunwaySite = 0x13142002;
        private static readonly int Hash = BehaviorHash.FromName(BehaviorNames.ReturnToBase);

        [StructLayout(LayoutKind.Sequential)]
        public struct Blackboard { public ReturnToBaseState State; }

        [BehaviorResolver(BehaviorNames.ReturnToBase)]
        public static void Resolve(in NoParams none, ref Blackboard block, EntityRepository world, Entity self) => block.State = default;

        [Behavior(BehaviorNames.ReturnToBase, Classes = new[] { "Fighter", "AttackAircraft", "Bomber", "CargoPlane", "Helicopter" }, Params = typeof(NoParams), Description = "A plane lands at its home runway, diverts when it cannot get down, and is refuelled and rearmed.")]
        [BTreeDefinition(BehaviorNames.ReturnToBase, Curated = true, Group = "Library/Orders", ParamsType = typeof(Blackboard))]
        public static BTreeBuilder<Blackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<Blackboard, BTreeContext>().Action(bb => bb.State, Return);

        /// <summary>Is <paramref name="plane"/> going home or being turned round? (The HQ does not task it then, §12b R-4.)</summary>
        public static bool Runs(EntityRepository world, Entity plane)
            => world.HasComponent<BehaviorState>(plane) && world.GetComponentRO<BehaviorState>(plane).ActiveBehaviorHash == Hash;

        [SharedAiAction]
        public static NodeStatus Return(ref ReturnToBaseState ws, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<SimTransform>(self) || !world.HasComponent<NavigationIntent>(self)) return NodeStatus.Failure;   // ⚠ a type with no flight model (UH-60 400, a static one) cannot be moved: the executor throws
            double now = HitModel.Now(world);
            Vector3 at = world.GetComponentRO<SimTransform>(self).Position;
            if (ws.Since == SimInstant.Zero)
            {
                if (!Home(world, self, out ws.RunwayA, out ws.RunwayB)) return NodeStatus.Failure;
                ws.Since = (SimInstant)Math.Max(now, 1e-3);
            }
            // ⭐⭐ CE-14024 slice 2 (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §30) — this pair is set ONCE per sortie and then held for the
            //   whole flight, so on a carrier it is stale within a second. ⇒ refresh it EVERY TICK through the ONE funnel, which gives the exact
            //   posed ends of a framed CLAIM (slice 1) and re-anchors a SAVED HomeRunway. ⛔ No second handle convention in the blackboard.
            if (AirfieldUse.RunwayOf(world, self, at, out var liveA, out var liveB)) { ws.RunwayA = liveA; ws.RunwayB = liveB; }
            else Airfields.ReAnchor(world, ref ws.RunwayA, ref ws.RunwayB);   // nothing claimed yet: the saved pair, onto today's pose
            switch (ws.Stage)
            {
                case 0: return Choose(ref ws, self, world, now);
                case 1: return Land(ref ws, self, world, at, now);
                default:
                    if (now - (double)ws.Since < Turnaround(world, self)) return NodeStatus.Running;
                    Rearm(world, self);
                    return NodeStatus.Success;
            }
        }

        /// <summary>⭐ <c>CE-14032</c> — is the spot sensor still aimed at the runway we are going to? (A deck moves; a field never does.)</summary>
        private static bool PointsAt(EntityRepository world, Entity child, in Vector3 runwayA)
            => world.HasComponent<EqsSensor>(child)
               && Vector3.DistanceSquared(world.GetComponentRO<EqsSensor>(child).ContextPoint1, runwayA) <= RepointM * RepointM;

        /// <summary>⭐ <c>CE-14032</c> — how far the runway may drift before the spot sensor is re-aimed. Her own length is ~310 m; a tenth of it is well
        /// inside the 500 m search and far above any jitter.</summary>
        private const float RepointM = 30f;

        /// <summary>A free spot at the runway, then the landing move to it. No answer in time ⇒ it lands with no spot chosen: the motion node parks it on the first free one.</summary>
        private static NodeStatus Choose(ref ReturnToBaseState ws, Entity self, EntityRepository world, double now)
        {
            var spot = Vector3.Zero;
            var child = EqsChildSensor.Find(world, self, SpotSite, ws.Diverts);
            var config = new EqsSensor
            {
                BlueprintId = FindParkingSpots.BlueprintId, Epoch = 1, SearchRadius = 500f, PublishPolicy = (byte)EqsPublishPolicy.AlwaysPush, ContextSlot0 = self,
                ContextPoint1 = ws.RunwayA, ContextPointMask = EqsSensor.Point1Bit,
            };
            if (child.IsNull) EqsChildSensor.Ensure(world, self, SpotSite, in config, ws.Diverts);
            // ⭐⭐⭐ CE-14032 (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §64/§65) — RE-POINT IT WHEN THE RUNWAY HAS MOVED.
            //   🔒 A DECK sails. The sensor used to be pointed ONCE, at ws.RunwayA as it stood when the child was created, and never again — so a
            //   carrier that got under way left it searching where she WAS, it found no free spot, claimed nothing, and hovered for ever
            //   (ui's tut-19 walk; measured: the aircraft DOES follow her, yet holds no claim after 400 s).
            //   ⭐ Measured by CE14032_AParkingAskAnchoredWhereSheWas_VersusWhereSheIs: at her ORIGINAL threshold after a 350 m sail her declared
            //   spots are OUT OF REACH (0), and re-pointed at her current one she offers them.
            //   ⭐ This is the SIBLING's pattern, not a second mechanism — EqsTacticsNodes re-points the same way (CLAUDE.md: one implementation).
            else if (!PointsAt(world, child, ws.RunwayA))
            {
                EqsChildSensor.Refresh(world, child, in config);
                ws.Since = (SimInstant)now;            // its old answer named a place she has left: wait for the new one
            }
            bool answered = !child.IsNull && world.HasComponent<EqsCognitiveBuffer>(child) && world.GetComponentRO<EqsCognitiveBuffer>(child).IsReady;
            if (!answered && now - (double)ws.Since < AskSeconds) return NodeStatus.Running;
            if (answered)
            {
                var answer = world.GetComponentRO<EqsCognitiveBuffer>(child);
                var spots = answer.GetSpanRO()[..Math.Clamp(answer.Count, 0, 16)];
                for (int i = 0; i < spots.Length && spot == Vector3.Zero; i++)
                {
                    if (spots[i].EntityId == -1L) continue;
                    var p = new Vector3(spots[i].PositionX, spots[i].PositionY, spots[i].PositionZ);
                    if (!Taken(world, self, p, now)) spot = p;
                }
            }
            if (!child.IsNull) EqsChildSensor.Destroy(world, child);
            bool plane = AirfieldUse.IsPlane(world, self);
            if (!plane)
            {
                // ⭐ CE-13150 (§20) — a helicopter comes straight down on its spot, so it needs one: none free ⇒ it stays where it is and asks again
                if (spot == Vector3.Zero) { ws.Since = (SimInstant)now; return NodeStatus.Running; }
                HoldSpot(world, self, spot, now);
            }
            // a helicopter's point move goes to the point's HEIGHT at once: sent to the ground from 2 km it skims into it at full speed ⇒ first over the spot, then down (Land)
            ws.Down = 0; ws.SpotShip = 0;
            if (!plane && Airfields.SpotOnDeck(world, ws.RunwayA, ws.RunwayB, spot, out var ship, out var local) && world.HasComponent<NetworkIdentity>(ship))
            {
                ws.SpotShip = (int)world.GetComponentRO<NetworkIdentity>(ship).Value; ws.SpotOnShip = local;   // ⭐ CE-14032 — over and onto a place on HER (Land flies it)
            }
            else if (!LocomotionMoveTo.Issue(world, self, plane ? spot : spot + new Vector3(0f, 0f, OverSpotM), 0f, plane ? 5f : SpotRadiusM, landing: plane)) return NodeStatus.Failure;
            ws.Stage = 1; ws.Since = (SimInstant)now; ws.GateSince = SimInstant.Zero;
            return NodeStatus.Running;
        }

        /// <summary>Does another plane going home, or parked by a claim, hold the spot? (A body standing on it is already out of the answer.)</summary>
        private static bool Taken(EntityRepository world, Entity self, Vector3 spot, double now)
        {
            if (!world.IsComponentTypeRegistered<CoverClaim>()) return false;
            foreach (var other in world.Query().With<CoverClaim>().Build())
            {
                if (other == self) continue;
                ref readonly var c = ref world.GetComponentRO<CoverClaim>(other);
                if (Holds(in c, now) && Flat(c.Hide, spot) < SpotTakenM) return true;
            }
            return false;
        }

        /// <summary>A plane's landing claim names its spot from the order on; a helicopter's <c>Parked</c> claim holds while it is refreshed.</summary>
        private static bool Holds(in CoverClaim c, double now) => c.Use == ClaimUse.Landing || c.Use == ClaimUse.Parked && c.Until > (SimInstant)now;

        /// <summary>⭐ <c>CE-13150</c> — a helicopter's spot: claimed, or the claim refreshed. No runway is named: it takes no part in the runway's queue.</summary>
        private static void HoldSpot(EntityRepository world, Entity self, Vector3 spot, double now)
        {
            if (!world.IsComponentTypeRegistered<CoverClaim>()) return;
            bool has = world.HasComponent<CoverClaim>(self);
            var claim = has ? world.GetComponentRO<CoverClaim>(self) : default;
            if (claim.Use != ClaimUse.Parked || claim.Until <= (SimInstant)now || Flat(claim.Hide, spot) >= SpotTakenM) claim = new CoverClaim { Use = ClaimUse.Parked, Since = (SimInstant)now };
            claim.Hide = claim.Peek = spot;   // ⭐ CE-14032 — the same spot of a ship that sails on: still the same claim
            claim.Until = (SimInstant)(now + AirfieldUse.ClaimSeconds);
            if (has) world.GetComponentRW<CoverClaim>(self) = claim; else world.AddComponent(self, claim);
        }

        /// <summary>⭐ <c>CE-13150</c> — two that chose one spot in the same tick (each sees the other's claim a tick late): a plane keeps it, then the older claim, then the lower index (<see cref="CoverClaim.Since"/>'s rule).</summary>
        private static bool Yields(EntityRepository world, Entity self, double now)
        {
            if (!world.IsComponentTypeRegistered<CoverClaim>() || !world.HasComponent<CoverClaim>(self)) return false;
            var mine = world.GetComponentRO<CoverClaim>(self);
            foreach (var other in world.Query().With<CoverClaim>().Build())
            {
                if (other == self) continue;
                ref readonly var c = ref world.GetComponentRO<CoverClaim>(other);
                if (!Holds(in c, now) || Flat(c.Hide, mine.Hide) >= SpotTakenM) continue;
                if (c.Use == ClaimUse.Landing || c.Since < mine.Since || c.Since == mine.Since && other.Index < self.Index) return true;
            }
            return false;
        }

        /// <summary>⭐ <c>CE-14032</c> (§77) — the move to its spot on the ship, in HER frame (the one order a man walks a moving deck by): <see cref="OverSpotM"/> above it, then onto it.</summary>
        private static NodeStatus ToTheDeck(in ReturnToBaseState ws, Entity self, EntityRepository world)
            => ws.Down == 0 ? LocomotionMoveTo.WalkAboard(world, self, ws.SpotShip, ws.SpotOnShip + new Vector3(0f, 0f, OverSpotM), 0f, SpotRadiusM)
                            : LocomotionMoveTo.WalkAboard(world, self, ws.SpotShip, ws.SpotOnShip, 0f, SpotRadiusM * 2f);

        private static NodeStatus Land(ref ReturnToBaseState ws, Entity self, EntityRepository world, Vector3 at, double now)
        {
            var spotNow = Vector3.Zero;
            if (ws.SpotShip != 0)
            {
                // ⭐ CE-14032 — she is gone (sunk, out of the world): it chooses again
                if (!Airfields.PoseOf(world, new Fdp.Toolkit.Replication.EntityRef(ws.SpotShip).Resolve(world), out var pose)) { ws.SpotShip = 0; ws.Stage = 0; ws.Since = (SimInstant)now; return NodeStatus.Running; }
                spotNow = pose.ToWorld(ws.SpotOnShip);
            }
            var status = ws.SpotShip != 0 ? ToTheDeck(in ws, self, world) : LocomotionMoveTo.Status(world, self);
            if (ws.SpotShip != 0 && status == NodeStatus.Success && ws.Down == 0)
            {
                ws.Down = 1;
                return ToTheDeck(in ws, self, world) == NodeStatus.Failure ? NodeStatus.Failure : NodeStatus.Running;
            }
            if (status == NodeStatus.Success && ws.Down == 0 && !AirfieldUse.IsPlane(world, self))
            {
                ws.Down = 1;
                var over = world.IsComponentTypeRegistered<CoverClaim>() && world.HasComponent<CoverClaim>(self) ? world.GetComponentRO<CoverClaim>(self).Hide : at with { Z = at.Z - OverSpotM };
                return LocomotionMoveTo.Issue(world, self, over, 0f, SpotRadiusM * 2f) ? NodeStatus.Running : NodeStatus.Failure;
            }
            if (status == NodeStatus.Success) { ws.Stage = 2; ws.Since = (SimInstant)now; return NodeStatus.Running; }
            if (status == NodeStatus.Failure) return NodeStatus.Failure;
            if (AirHolds.OnTheGround(world, self)) return NodeStatus.Running;
            if (!AirfieldUse.IsPlane(world, self))
            {
                // a tie is only possible at the choice
                if (now - (double)ws.Since <= AirfieldUse.ClaimSeconds && Yields(world, self, now)) { ws.Stage = 0; ws.Since = (SimInstant)now; return NodeStatus.Running; }
                if (world.IsComponentTypeRegistered<CoverClaim>() && world.HasComponent<CoverClaim>(self)) HoldSpot(world, self, ws.SpotShip != 0 ? spotNow : world.GetComponentRO<CoverClaim>(self).Hide, now);
                return NodeStatus.Running;
            }

            if (ws.GateSince == SimInstant.Zero)
            {
                if (MathF.Min(Flat(at, ws.RunwayA), Flat(at, ws.RunwayB)) <= AirfieldUse.GateClaimMetres) ws.GateSince = (SimInstant)now;
                return NodeStatus.Running;
            }
            if (now - (double)ws.GateSince < DivertSeconds || at.Z - MathF.Max(ws.RunwayA.Z, ws.RunwayB.Z) < CommittedM) return NodeStatus.Running;

            // ⭐ R-5 — five minutes near the gate and still not down: the nearest OTHER runway
            var child = EqsChildSensor.Find(world, self, RunwaySite, ws.Diverts);
            if (ws.Diverting == 0)
            {
                ws.Diverting = 1; ws.Since = (SimInstant)now;
                if (child.IsNull)
                    EqsChildSensor.Ensure(world, self, RunwaySite, new EqsSensor
                    {
                        BlueprintId = FindRunways.BlueprintId, Epoch = 1, SearchRadius = DivertRadiusM, PublishPolicy = (byte)EqsPublishPolicy.AlwaysPush, ContextSlot0 = self,
                    }, ws.Diverts);
                return NodeStatus.Running;
            }
            bool answered = !child.IsNull && world.HasComponent<EqsCognitiveBuffer>(child) && world.GetComponentRO<EqsCognitiveBuffer>(child).IsReady;
            if (!answered && now - (double)ws.Since < AskSeconds) return NodeStatus.Running;
            Vector3 a = default, b = default; bool found = false;
            if (answered)
            {
                float need = world.HasComponent<FlightParams>(self) ? FixedWingModel.AimM + world.GetComponentRO<FlightParams>(self).LandingRun : 0f;
                var answer = world.GetComponentRO<EqsCognitiveBuffer>(child);
                var ways = answer.GetSpanRO()[..Math.Clamp(answer.Count, 0, 16)];
                for (int i = 0; i + 1 < ways.Length && !found; i++)   // nearest first
                {
                    if (!EqsRunway.TryReadPair(ways, i, out var e1, out var e2)) continue;
                    RunwayClaimKey.Of(e1, e2, out a, out b);
                    found = (Flat(a, ws.RunwayA) > 5f || Flat(b, ws.RunwayB) > 5f) && Flat(a, b) >= need;
                }
            }
            if (!child.IsNull) EqsChildSensor.Destroy(world, child);
            ws.Diverting = 0;
            if (!found) { ws.GateSince = (SimInstant)now; return NodeStatus.Running; }   // none: it keeps trying here
            var end = Airfields.IntoWind(world, a, b, out int e) ? (e == 0 ? a : b) : (Flat(a, at) <= Flat(b, at) ? a : b);
            var claim = world.HasComponent<CoverClaim>(self) ? world.GetComponentRO<CoverClaim>(self) : default;
            claim.Use = ClaimUse.Landing; claim.RunwayA = a; claim.RunwayB = b; claim.Peek = claim.Hide = end; claim.Until = (SimInstant)now;   // AirfieldUse goes on from it (§14b)
            if (world.HasComponent<CoverClaim>(self)) world.GetComponentRW<CoverClaim>(self) = claim; else world.AddComponent(self, claim);
            ws.RunwayA = a; ws.RunwayB = b; ws.Diverts++;
            ws.Stage = 0; ws.Since = (SimInstant)now;
            return NodeStatus.Running;
        }

        private static float Turnaround(EntityRepository world, Entity self) => world.HasComponent<FlightParams>(self) ? world.GetComponentRO<FlightParams>(self).Turnaround : 600f;

        /// <summary>Every mount full again. Its weapons are other entities, so inside the brains' phase this waits for the phase's end.</summary>
        private static void Rearm(EntityRepository world, Entity self)
        {
            if (ParallelReadCheck.Defers(world)) { ParallelReadCheck.CurrentBatch!.Later(RearmAfterPhase.Instance, self, 0, 0L); return; }
            RearmNow(world, self);
        }

        internal static void RearmNow(EntityRepository world, Entity plane)
        {
            if (!world.IsAlive(plane) || !world.IsComponentTypeRegistered<WeaponState>()) return;
            Fill(world, plane, plane, 0);
            if (!world.IsComponentTypeRegistered<WeaponMountInfo>() || !world.IsComponentTypeRegistered<PartMetadata>()) return;
            foreach (var child in world.Query().With<WeaponMountInfo>().With<PartMetadata>().Build())
                if (world.GetComponentRO<PartMetadata>(child).ParentEntity == plane) Fill(world, plane, child, world.GetComponentRO<WeaponMountInfo>(child).MountIndex);
        }

        private static void Fill(EntityRepository world, Entity plane, Entity mount, int index)
        {
            if (!world.HasComponent<WeaponState>(mount)) return;
            ref var w = ref world.GetComponentRW<WeaponState>(mount);
            w.Ammo = w.MaxAmmo; w.MagazineRounds = w.MagazineSize; w.ReloadSecondsRemaining = 0f;
            if (world.IsComponentTypeRegistered<AmmoLoadout>() && world.HasComponent<AmmoLoadout>(mount) && CombatTkb.MountOf(world, plane, index) is { Loadout.Count: > 0 } m)
                world.SetComponent(mount, AmmoLoadout.From(m.Loadout));
        }

        private sealed class RearmAfterPhase : Fdp.Core.Jobs.IPhaseFollowUp
        {
            public static readonly RearmAfterPhase Instance = new();
            public void Apply(EntityRepository repo, Entity e, int code, long arg) => RearmNow(repo, e);
        }

        private static bool Home(EntityRepository world, Entity self, out Vector3 a, out Vector3 b)
        {
            a = b = default;
            if (!world.IsComponentTypeRegistered<HomeRunway>() || !world.HasComponent<HomeRunway>(self)) return false;
            var home = world.GetComponentRO<HomeRunway>(self);
            if (!home.IsSet) return false;
            RunwayClaimKey.Of(home.RunwayA, home.RunwayB, out a, out b);
            return true;
        }

        private static float Flat(Vector3 p, Vector3 q) { float dx = p.X - q.X, dy = p.Y - q.Y; return MathF.Sqrt(dx * dx + dy * dy); }

        // ── the standing orders' conditions ──

        /// <summary>In the air, with a home runway to go to.</summary>
        [SharedAiCondition]
        public static bool InTheAirWithAHome(Entity self, EntityRepository world)
            => AirfieldUse.IsPlane(world, self) && !AirHolds.OnTheGround(world, self) && Home(world, self, out _, out _);

        /// <summary>On a task other than going home, with its fuel at the reserve or nothing left to fire (its decoys do not count).</summary>
        [SharedAiCondition]
        public static bool OutOfFuelOrOrdnance(Entity self, EntityRepository world)
        {
            if (!world.HasComponent<BehaviorState>(self) || Runs(world, self)) return false;
            if (world.GetComponentRO<BehaviorState>(self).ActiveBehaviorHash == BehaviorIds.None) return false;
            return DroneBatteries.Remaining(world, self) <= ReserveShare || OrdnanceSpent(world, self);
        }

        /// <summary>It carries weapons and every one is empty (the ammunition the brain mirrors; the decoy dispenser is no weapon).</summary>
        public static bool OrdnanceSpent(EntityRepository world, Entity self)
        {
            if (!world.IsComponentTypeRegistered<WeaponAmmo>() || !world.HasComponent<WeaponAmmo>(self)) return false;
            ref readonly var ammo = ref world.GetComponentRO<WeaponAmmo>(self);
            bool armed = false;
            for (int i = 0; i < ammo.Count && i < WeaponAmmo.MaxMounts; i++)
            {
                if (ammo.MaxOf(i) <= 0 || CombatTkb.MountOf(world, self, i) is { Category: WeaponCategory.Countermeasure }) continue;
                if (ammo.AmmoOf(i) > 0) return false;
                armed = true;
            }
            return armed;
        }
    }

    /// <summary>⭐ <c>CE-13142</c> (Airfields §19) — <c>PlaneSop</c>, the fixed-wing types' standing orders: out of fuel or ordnance it breaks off and goes home; with nothing to do in the air it goes home. A plane with no home runway does neither.</summary>
    public static class PlaneSop
    {
        [Behavior(BehaviorNames.PlaneSop, Classes = new[] { "Fighter", "AttackAircraft", "Bomber", "CargoPlane" }, Params = typeof(NoParams))]
        [BTreeDefinition(BehaviorNames.PlaneSop, AssetId = "a1314200-0000-0000-0000-000000000001", Curated = true, Group = "Library/Sop")]
        public static BTreeBuilder<byte, BTreeContext> Build()
            => new BTreeBuilder<byte, BTreeContext>()
            .Selector(rows => rows
                .Sequence(row => row
                    .Condition(ReturnToBaseBehavior.InTheAirWithAHome, Id("c1314200-0000-0000-0000-000000000011"))
                        .Label("In the air, with a home runway")
                    .Condition(ReturnToBaseBehavior.OutOfFuelOrOrdnance, Id("c1314200-0000-0000-0000-000000000012"))
                        .Label("Fuel at the reserve, or nothing left to fire")
                    .React(BehaviorNames.ReturnToBase, ReactionUrgency.Alert, Id("c1314200-0000-0000-0000-000000000013"))
                        .Label("React: ReturnToBase")
                        .Comment("Turned round, it goes on with its task."),
                    Id("c1314200-0000-0000-0000-000000000010"))
                    .Label("Out of fuel or ordnance → home")
                .Sequence(row => row
                    .Condition(ReturnToBaseBehavior.InTheAirWithAHome, Id("c1314200-0000-0000-0000-000000000021"))
                        .Label("In the air, with a home runway")
                    .DoWhenIdle(BehaviorNames.ReturnToBase, Id("c1314200-0000-0000-0000-000000000022"))
                        .Label("Idle: ReturnToBase"),
                    Id("c1314200-0000-0000-0000-000000000020"))
                    .Label("Its task done → home"),
                Id("c1314200-0000-0000-0000-000000000002"))
                .Label("Rows — first true wins");
    }
}
