using System;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Threading;
using CarKinem.Road;
using Fdp.Core;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Services;
using Fdp.Toolkit.Replication.Systems;
using Fdp.Toolkit.Terrain;
using Hrot.Map.Common.Replication.Egress;
using Hrot.Map.Common.Replication.Ingress;
using Hrot.Map.Common.Services;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-11116</c> (R-11025; docs/designs/structure-damage/DESIGN_Solid_Building_Collapse.md §4.1, §6) — a collapsed SOLID building (a shed) leaves the baked world and its rubble mound takes its place on every
    /// node (the navmesh and the drawing follow), its box is the dirty rectangle, a seek back brings the shed back; and the record crosses the wire (<c>dtSolidDamage</c>: key, time, cause, blast). The
    /// <see cref="TreeFellingBakeTests"/> shape.
    /// </summary>
    public sealed class SolidCollapseBakeTests : IDisposable
    {
        private const string Field = """
            {"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[0,0,60,60],"groundZ":0},"features":[
             {"type":"Feature","properties":{"kind":"building","label":"shed","height":2.4,"material":"concrete"},"geometry":{"type":"Polygon","coordinates":[[[30,30],[33,30],[33,33],[30,33],[30,30]]]}},
             {"type":"Feature","properties":{"kind":"building","label":"shed-roof","height":0.8,"baseZ":2.4,"floors":0,"material":"concrete"},"geometry":{"type":"Polygon","coordinates":[[[30,30],[33,30],[33,33],[30,33],[30,30]]]}}]}
            """;
        private readonly EntityRepository _world = new();
        private readonly string _staging = Path.Combine(Path.GetTempPath(), "sc-" + Guid.NewGuid().ToString("N"));
        private readonly TerrainWorld _field = TerrainWorldParser.Parse(Field, "range");
        private double _wall;

        public SolidCollapseBakeTests() { SimHostComponentRegistry.RegisterAll(_world); Directory.CreateDirectory(_staging); }
        public void Dispose() { _world.Dispose(); try { Directory.Delete(_staging, true); } catch { } }

        private void Bake(StaticObstacleBakeSystem sys, int bakes)
        {
            sys.Execute(_world, 0.016f); _wall += 0.6;
            var deadline = DateTime.UtcNow.AddSeconds(60);
            while (sys.Bakes < bakes && DateTime.UtcNow < deadline) { sys.Execute(_world, 0.016f); if (sys.Bakes < bakes) Thread.Sleep(5); }
            Assert.Equal(bakes, sys.Bakes);
        }

        private TerrainWorld Resident => _world.GetSingletonManaged<TerrainWorld>()!;
        private TerrainPrism Shed => _field.Prisms.First(p => p.Label == "shed");

        private SolidDamage Record(TerrainPrism p, float at = 7.25f, BreachCause cause = BreachCause.Ram)
        {
            var k = SolidBuildings.KeyOf(p);
            var d = new SolidDamage(); (d.CellX, d.CellY) = SolidBuildings.CellOf(k);
            var item = new SolidCollapse { X = k.X, Y = k.Y, At = at, Cause = (byte)cause, BlastX = 28.5f, BlastY = 31.5f, BlastZ = 0.9f };
            SolidDamages.Add(ref d, in item, out _);
            return d;
        }

        /// <summary>🔴 Red-proof: drop the solids from <c>TerrainObstacles.With</c> ⇒ the resident world keeps the shed; drop <c>SolidDirt</c> ⇒ no dirty rectangle.</summary>
        [Fact]
        public void ACollapsedShed_LeavesTheBakedWorld_ItsMoundTakesItsPlace_ItsBoxIsDirty_AndASeekBackRestoresIt()
        {
            var residency = new TerrainResidency(_staging, new RoadNetworkHolder());
            residency.Commit(_world, new TerrainResidency.Staged { Definition = new TerrainDefinition { Name = "range" }, World = _field, TerrainName = "range" });
            var sys = new StaticObstacleBakeSystem(() => _wall);
            var baseline = new SolidDamage(); baseline.CellX = 9; baseline.CellY = 9;
            var item0 = new SolidCollapse { X = 100, Y = 100 }; SolidDamages.Add(ref baseline, in item0, out _);   // a far, non-existent key: the baseline bake
            var e0 = _world.CreateEntity(); _world.AddComponent(e0, baseline);
            Bake(sys, 1);
            Assert.Contains(Resident.Prisms, p => p.Label == "shed");
            Assert.Contains(Resident.Prisms, p => p.Label == "shed-roof");

            var e = _world.CreateEntity(); _world.AddComponent(e, Record(Shed));
            Bake(sys, 2);
            Assert.DoesNotContain(Resident.Prisms, p => p.Label == "shed" || p.Label == "shed-roof");
            var heap = Assert.Single(Resident.Prisms, p => p.Label == "shed (rubble)");
            Assert.Equal(2.4f * 0.18f, heap.TopZ - heap.BaseZ, 3);
            Assert.False(SolidBuildings.IsSolid(heap));
            var dirty = Assert.Single(sys.LastDirty!);
            Assert.True(dirty.Min.X < 30f && dirty.Max.X > 33f && dirty.Min.Y < 30f && dirty.Max.Y > 33f);

            _world.DestroyEntity(e);   // a seek back before the collapse
            Bake(sys, 3);
            Assert.Contains(Resident.Prisms, p => p.Label == "shed");
            Assert.DoesNotContain(Resident.Prisms, p => p.Label == "shed (rubble)");
        }

        [Fact]
        public void TheToolkitsOrdinal_IsTheDescriptorsOrdinal_269()
        {
            Assert.Equal((long)Hrot.NED.Descriptors.EDescriptorType.dtSolidDamage, SolidDamageSystem.DescriptorOrdinal);
            Assert.Equal(269L, SolidDamageSystem.DescriptorOrdinal);
        }

        /// <summary>The wire form round-trips byte for byte (key, time, cause, blast) and the replica's view has the shed collapsed — sight over it passes.</summary>
        [Fact]
        public void TheSample_RoundTrips_KeyTimeCauseAndBlast_AndTheReplicasViewHasTheShedCollapsed()
        {
            using var replica = new EntityRepository();
            replica.RegisterComponent<NetworkIdentity>(); replica.RegisterComponent<NetworkAuthority>(); replica.RegisterComponent<GhostStateTracker>(); replica.RegisterComponent<SolidDamage>();
            replica.SetSingletonManaged(_field);
            var d = Record(Shed);
            var sample = EntitySolidDamageEgressTranslator.ToSample(6300, in d);
            Assert.True(EntitySolidDamageEgressTranslator.Matches(in sample, in d));
            var one = Assert.Single(sample.Solids);
            Assert.Equal((SolidBuildings.KeyOf(Shed).X, SolidBuildings.KeyOf(Shed).Y, 7.25f, (byte)BreachCause.Ram, 28.5f, 31.5f, 0.9f), (one.X, one.Y, one.At, one.Cause, one.BlastX, one.BlastY, one.BlastZ));
            var map = new NetworkEntityMap();
            var ingress = new EntitySolidDamageIngressTranslator(participant: null, map, new GhostCreationSystem(map), localNodeId: 2);
            using (var cmd = new EntityCommandBuffer()) { ingress.Receive(in sample, cmd, replica); cmd.Playback(replica); }
            Assert.True(map.TryGetEntity(6300, out var ghost));
            Assert.True(System.Runtime.InteropServices.MemoryMarshal.AsBytes(new ReadOnlySpan<SolidDamage>(in d))
                .SequenceEqual(System.Runtime.InteropServices.MemoryMarshal.AsBytes(new ReadOnlySpan<SolidDamage>(replica.GetComponentRO<SolidDamage>(ghost)))));
            var doors = DoorStates.Of(replica, _field);
            Assert.True(doors.Solids!.TryGet(SolidBuildings.KeyOf(Shed), out var c));
            Assert.Equal((7.25f, (byte)BreachCause.Ram), (c.At, c.Cause));
            Assert.False(_field.SegmentBlocked(new Vector3(20f, 31.5f, 1.5f), new Vector3(40f, 31.5f, 1.5f), doors));
            // a changed cause / blast / time is a NEW sample (the send-on-change compare sees every field)
            var later = Record(Shed, at: 8f, cause: BreachCause.Push);
            Assert.False(EntitySolidDamageEgressTranslator.Matches(in sample, in later));
        }
    }
}
