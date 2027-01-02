using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Replication.Components;
using Xunit;

namespace Fdp.Toolkit.Terrain.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-13445</c> Q4 (📄 docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md §8.4 Q4, C-4; the <c>pl-lot-full</c> rows as rails) — the open-lot bay grants: a lot of 4 bays asked by 6
    /// cars. 🔴 Red-proofs (compiling): the "held already" test dropped ⇒ a repeat reserve takes a SECOND bay · the gone-holder
    /// sweep dropped ⇒ a bay whose car is gone stays taken.
    /// </summary>
    public class BayGrantSystemTests
    {
        private static TerrainSurface Lot(float x0, string label) => new()
        {
            Type = TerrainSurfaceType.Paved, Tag = OpenLots.ParkingTag, Label = label,
            Polygon = new[] { new Vector2(x0, 0), new Vector2(x0 + 12f, 0), new Vector2(x0 + 12f, 11f), new Vector2(x0, 11f) },   // one row of 4 bays and its aisle
            Min = new Vector2(x0, 0), Max = new Vector2(x0 + 12f, 11f),
        };

        private static EntityRepository Town()
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<BayRequest>(); repo.RegisterComponent<BayGrant>(); repo.RegisterComponent<BayTable>(); repo.RegisterComponent<NetworkIdentity>();
            repo.SetSingletonManaged(new TerrainWorld { Name = "lots", Surfaces = new[] { Lot(0f, "mall"), Lot(100f, "next door") } });
            return repo;
        }

        private static Entity[] Ask(EntityRepository repo, int count)
        {
            var cars = new Entity[count];
            for (int i = 0; i < count; i++)
            {
                cars[i] = repo.CreateEntity();
                repo.AddComponent(cars[i], new NetworkIdentity { Value = 1000 + i });
            }
            for (int i = count - 1; i >= 0; i--)   // asked in REVERSE: the grants must still go by entity id
                repo.AddComponent(cars[i], new BayRequest { Seq = 1, Lot = 0, Op = BayOp.Reserve });
            return cars;
        }

        [Fact]
        public void CE13445_FourBaysSixCars_OneAnswerEach_GrantsInEntityIdOrder_ARefusedCarIsSentOn_AndABayIsFreedWhenItsCarLeaves()
        {
            var repo = Town();
            var lots = OpenLots.Of(repo.GetSingletonManaged<TerrainWorld>());
            Assert.Equal(2, lots.Count);
            Assert.All(lots, l => Assert.Equal(4, l.Bays.Length));
            var cars = Ask(repo, 6);
            var system = new BayGrantSystem();
            system.Execute(repo, 0.1f);

            var grants = cars.Select(c => repo.GetComponentRO<BayGrant>(c)).ToArray();
            Assert.All(grants, g => Assert.Equal(1u, g.Seq));   // ① one answer each
            Assert.Equal(new short[] { 0, 1, 2, 3 }, grants.Take(4).Select(g => g.Bay).ToArray());   // ② ③ the lowest ids first, one bay each
            Assert.All(grants.Take(4), g => Assert.Equal(BayResult.Granted, g.Result));
            Assert.All(grants.Skip(4), g => { Assert.Equal(BayResult.Refused, g.Result); Assert.Equal(-1, g.Bay); Assert.Equal(1, g.NextLot); });   // ④ sent to the next lot

            system.Execute(repo, 0.1f);   // nothing new asked ⇒ nothing changes
            Assert.Equal(grants, cars.Select(c => repo.GetComponentRO<BayGrant>(c)).ToArray());

            repo.SetComponent(cars[1], new BayRequest { Seq = 2, Lot = 0, Op = BayOp.Reserve });   // asked again: the bay it holds, not a second
            system.Execute(repo, 0.1f);
            Assert.Equal(1, repo.GetComponentRO<BayGrant>(cars[1]).Bay);

            repo.SetComponent(cars[2], new BayRequest { Seq = 3, Lot = 0, Bay = 2, Op = BayOp.Release });   // ⑤ it leaves
            repo.SetComponent(cars[4], new BayRequest { Seq = 2, Lot = 0, Op = BayOp.Reserve });
            system.Execute(repo, 0.1f);
            Assert.Equal(BayResult.Released, repo.GetComponentRO<BayGrant>(cars[2]).Result);
            Assert.Equal((BayResult.Granted, (short)2), (repo.GetComponentRO<BayGrant>(cars[4]).Result, repo.GetComponentRO<BayGrant>(cars[4]).Bay));

            repo.DestroyEntity(cars[3]);   // gone without a word: its bay is freed
            repo.SetComponent(cars[5], new BayRequest { Seq = 2, Lot = 0, Op = BayOp.Reserve });
            system.Execute(repo, 0.1f);
            Assert.Equal((BayResult.Granted, (short)3), (repo.GetComponentRO<BayGrant>(cars[5]).Result, repo.GetComponentRO<BayGrant>(cars[5]).Bay));
        }

        [Fact]
        public void CE13445_TheGrants_AreTheSameOnASecondRun()
        {
            string Run()
            {
                var repo = Town();
                var cars = Ask(repo, 6);
                new BayGrantSystem().Execute(repo, 0.1f);
                return string.Join(",", cars.Select(c => repo.GetComponentRO<BayGrant>(c)).Select(g => $"{g.Result}:{g.Bay}:{g.NextLot}"));
            }
            Assert.Equal(Run(), Run());
        }

        /// <summary>⭐ <c>CE-13446</c> B-3 — a PLANNER holds a bay per trip row before the trip's car exists: it asks for row 0, then row 1, and keeps both; the car of row 0 releases it on the planner's
        /// behalf; the planner gone frees the rest. 🔴 Red-proofs (compiling): the row left out of the key ⇒ row 1 is given row 0's bay again.</summary>
        [Fact]
        public void CE13446_APlannerHoldsABayPerTripRow_ItsCarReleasesOne_AndThePlannerGoneFreesTheRest()
        {
            var repo = Town();
            var system = new BayGrantSystem();
            var planner = repo.CreateEntity();
            repo.AddComponent(planner, new NetworkIdentity { Value = 500 });
            repo.AddComponent(planner, new BayRequest { Seq = 1, Lot = 0, Op = BayOp.Reserve, For = 0 });
            system.Execute(repo, 0.1f);
            Assert.Equal((BayResult.Granted, (short)0), (repo.GetComponentRO<BayGrant>(planner).Result, repo.GetComponentRO<BayGrant>(planner).Bay));
            repo.SetComponent(planner, new BayRequest { Seq = 2, Lot = 0, Op = BayOp.Reserve, For = 1 });
            system.Execute(repo, 0.1f);
            Assert.Equal((short)1, repo.GetComponentRO<BayGrant>(planner).Bay);   // row 1: its own bay, row 0 keeps bay 0

            var car = repo.CreateEntity();   // the trip of row 0, made later: it lets the bay go for the planner
            repo.AddComponent(car, new NetworkIdentity { Value = 900 });
            repo.AddComponent(car, new BayRequest { Seq = 1, Lot = 0, Bay = 0, Op = BayOp.Release, For = 0, OnBehalfOf = 500 });
            var other = repo.CreateEntity();
            repo.AddComponent(other, new NetworkIdentity { Value = 901 });
            repo.AddComponent(other, new BayRequest { Seq = 1, Lot = 0, Op = BayOp.Reserve });
            system.Execute(repo, 0.1f);
            Assert.Equal(BayResult.Released, repo.GetComponentRO<BayGrant>(car).Result);
            Assert.Equal((short)0, repo.GetComponentRO<BayGrant>(other).Bay);   // bay 0 free again, row 1's bay 1 still held

            repo.DestroyEntity(planner);   // the planner gone: row 1's bay is freed
            var late = repo.CreateEntity();
            repo.AddComponent(late, new NetworkIdentity { Value = 902 });
            repo.AddComponent(late, new BayRequest { Seq = 1, Lot = 0, Op = BayOp.Reserve });
            system.Execute(repo, 0.1f);
            Assert.Equal((short)1, repo.GetComponentRO<BayGrant>(late).Bay);
        }

        /// <summary>⭐ <c>CE-13445</c> <c>pl-lot-full</c> ⑥ (accepted BY CONSTRUCTION, the coordinator `2027-01-02`) — the bay table has ONE writer: no production source outside
        /// <c>OpenLotBays.cs</c> names <c>BayTable</c> (the id catalogue and the component registry excepted). A brain node that wanted to write it would have to name it.
        /// 🔴 Red-proof: a second file naming it ⇒ red (run once with a stray line in BayNodes.cs).</summary>
        [Fact]
        public void CE13445_TheBayTable_HasNoWriterButTheGrantSystem()
        {
            string root = Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!;
            var allowed = new[] { "OpenLotBays.cs", "GlobalComponentIds.cs", "HrotSharedComponentRegistry.cs" };
            var offenders = new System.Collections.Generic.List<string>();
            foreach (var dir in new[] { "FDP", "Hrot" })
                foreach (var f in System.IO.Directory.EnumerateFiles(System.IO.Path.Combine(root, dir), "*.cs", System.IO.SearchOption.AllDirectories))
                {
                    if (f.Contains("/obj/") || f.Contains("/bin/") || f.Contains(".Tests/") || f.Contains("Tests.cs")) continue;
                    if (System.Array.IndexOf(allowed, System.IO.Path.GetFileName(f)) >= 0) continue;
                    if (System.Text.RegularExpressions.Regex.IsMatch(System.IO.File.ReadAllText(f), @"\bBayTable\b")) offenders.Add(f.Substring(root.Length));
                }
            Assert.True(offenders.Count == 0, "the bay table is named outside its one writer: " + string.Join(", ", offenders));
        }
    }
}
