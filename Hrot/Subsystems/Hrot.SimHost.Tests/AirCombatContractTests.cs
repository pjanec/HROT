using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.Map.Common.Replication.Egress;
using Hrot.NED.Descriptors;
using Xunit;
using Hrot.Map.Common;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐ <c>CE-10000</c> (air lane, the contract — docs/blueprints/batches/NOTE_Air_To_Ui_Air_Combat_Contract.md) — the ids ui and every lane key on
    /// are the ones the note states, mode 8 crosses the wire both ways (RV-6: an unknown mode used to become NAV_NONE and the fighter flew straight),
    /// and the air-combat samples carry what the brain and the looks read.
    /// </summary>
    public sealed class AirCombatContractTests
    {
        [Fact]
        public void TheIds_AreTheContract()
        {
            Assert.Equal(277, GlobalComponentIds.AirCombatSteer);
            Assert.Equal(278, GlobalComponentIds.FighterPilotState);
            Assert.Equal(279, GlobalComponentIds.AirCombatState);
            Assert.Equal(128, GlobalComponentIds.MissileDefenceState);
            Assert.Equal(160, GlobalComponentIds.AirArena);
            Assert.Equal(216L, (long)EDescriptorType.dtAirCombatSteer);
            Assert.Equal(217L, (long)EDescriptorType.dtFighterPilotState);
            Assert.Equal(218L, (long)EDescriptorType.dtAirArena);
            Assert.Equal(8, (int)NavigationMode.AirCombat);
            Assert.Equal(8, (int)ENavigationMode.NAV_AIR_COMBAT);
            Assert.Equal(409L, Hrot.Map.Common.TkbEntityTypes.Jet_MiG29);
            Assert.Equal(13, (int)WeaponCategory.AirToAir);
            Assert.Equal(new long[] { 6060, 6061, 6062, 6063, 6064, 6065 }, new[]
            {
                TkbEntityTypes.Munition_Aim9x, TkbEntityTypes.Munition_Aim120, TkbEntityTypes.Munition_R73,
                TkbEntityTypes.Munition_R77, TkbEntityTypes.Munition_M61Hei, TkbEntityTypes.Munition_Gsh30Hei,
            });
        }

        [Fact]
        public void ModeEight_RoundTripsTheWire()
        {
            Assert.Equal(ENavigationMode.NAV_AIR_COMBAT, Hrot.Map.Common.Replication.Egress.NavigationIntentEgressTranslator.MapMode(NavigationMode.AirCombat));
            Assert.Equal(NavigationMode.AirCombat, Hrot.Map.Common.Replication.Ingress.NavigationIntentIngressTranslator.MapMode(ENavigationMode.NAV_AIR_COMBAT));
        }

        /// <summary>⭐ <c>CE-13076</c> (Drone_War §13.9, DW-16) — a drone's INDOOR order crosses the wire as mode 9 both ways (the brain names the room's look
        /// point; the motion node plans the way in). 🔴 Red-proof: either MapMode arm dropped ⇒ it arrives as None ⇒ red.</summary>
        [Fact]
        public void CE13076_ModeNine_Indoor_RoundTripsTheWire()
        {
            Assert.Equal(9, (int)NavigationMode.FlyIndoors);
            Assert.Equal(9, (int)ENavigationMode.NAV_INDOOR);
            Assert.Equal(ENavigationMode.NAV_INDOOR, Hrot.Map.Common.Replication.Egress.NavigationIntentEgressTranslator.MapMode(NavigationMode.FlyIndoors));
            Assert.Equal(NavigationMode.FlyIndoors, Hrot.Map.Common.Replication.Ingress.NavigationIntentIngressTranslator.MapMode(ENavigationMode.NAV_INDOOR));
        }

        /// <summary>⭐ CE-13137 — landing crosses the wire by its own value both ways, and so does the clearance hold's.</summary>
        [Fact]
        public void TheLandMode_IsWireIdentical_AndMapsBothWays()
        {
            Assert.Equal(10, (int)NavigationMode.Land);
            Assert.Equal(10, (int)ENavigationMode.NAV_LAND);
            Assert.Equal(ENavigationMode.NAV_LAND, Hrot.Map.Common.Replication.Egress.NavigationIntentEgressTranslator.MapMode(NavigationMode.Land));
            Assert.Equal(NavigationMode.Land, Hrot.Map.Common.Replication.Ingress.NavigationIntentIngressTranslator.MapMode(ENavigationMode.NAV_LAND));
            Assert.Equal(6, (int)RouteHold.Clearance);
        }

        [Fact]
        public void ThePilotReport_IsRounded_SoASteadyTurnSendsFewSamples()
        {
            var a = new FighterPilotState { GLoad = 6.42f, Throttle = 0.97f, Inbound = 2, ThreatTtiS = 3.04f, SpeedMps = 220.4f, ThreatSeeker = GuidanceKind.InfraRed };
            var b = a; b.GLoad = 6.38f; b.SpeedMps = 220.2f;
            var sa = EntityFighterPilotStateEgressTranslator.ToSample(7, in a);
            var sb = EntityFighterPilotStateEgressTranslator.ToSample(7, in b);
            Assert.Equal(sa, sb);   // a jitter under the rounding sends nothing
            Assert.Equal(6.4f, sa.GLoad, 3);
            Assert.Equal(2, sa.Inbound);
            Assert.Equal((byte)GuidanceKind.InfraRed, sa.ThreatSeeker);
        }

        [Fact]
        public void TheMissiles_CarryAMotor_AndTheGuns_ARound()
        {
            var tkb = new Fdp.Toolkit.Tkb.TkbDatabase();
            Hrot.Core.Tkb.MunitionTkbCatalog.RegisterAll(tkb);
            foreach (var id in new long[] { 6060, 6061, 6062, 6063 })
            {
                Assert.True(tkb.TryGetByType(id, out var t));
                var m = t!.GetDescriptor<MissileDto>();
                Assert.NotNull(m);
                Assert.Equal(TargetDomain.Air, m!.TargetDomain);
                Assert.True(m.BurnSeconds > 0f && m.MaxG > 0f && m.MinSpeedMps > 0f && m.SteerLagS > 0f);
                Assert.NotNull(t.GetDescriptor<MunitionVisualDto>());   // a placeholder look until ui's
            }
            foreach (var id in new long[] { 6064, 6065 })
            {
                Assert.True(tkb.TryGetByType(id, out var t));
                Assert.NotNull(t!.GetDescriptor<MunitionVisualDto>());
            }
        }
    }
}
