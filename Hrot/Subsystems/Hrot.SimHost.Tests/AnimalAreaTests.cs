using System;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Animals;
using Fdp.Toolkit.Creatures;
using Fdp.Toolkit.NetworkSpawning.Events;
using Fdp.Toolkit.Scenario;
using Hrot.Core.Animals;
using Hrot.Map.Common;
using Hrot.Map.Common.Components;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-4623</c> AB-9 (docs/designs/animals/DESIGN_Animals.md AR-16) — the ANIMAL AREA populates ONCE: its count of animals of its species, inside
    /// its outline, each a TRANSIENT creation request with a GUID derived from the area's (the same twice), the area marked populated and made the herd;
    /// a second frame, a RESTORED area (it carries the mark) and a REPLAY ask for nothing; a flock area asks for ONE flock of that many birds; an arriving
    /// animal joins its area's herd. 🔴 Red-proofs: the populated mark not checked ⇒ a second frame asks again ⇒ red; the outline ignored ⇒ an animal
    /// outside it ⇒ red.
    /// </summary>
    public sealed class AnimalAreaTests
    {
        private static readonly Guid AreaGuid = new("4623a0a0-0000-4000-8000-000000000001");

        private static (EntityRepository W, Entity Area) World(AnimalSpecies species, ushort count, bool populated = false)
        {
            var w = new EntityRepository();
            w.RegisterComponent<SimTransform>();
            w.RegisterComponent<AnimalArea>();
            w.RegisterComponent<AnimalAreaPopulated>();
            w.RegisterComponent<HerdState>();
            w.RegisterComponent<GroupMember>();
            w.RegisterComponent<Group>();
            w.RegisterComponent<Home>();
            w.RegisterComponent<AnimalState>();
            w.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();   // ⭐ CE-4628 — an animal's species is its TKB type's
            w.RegisterComponent<EntityGuid>();
            w.RegisterManagedComponent<EditablePolyline>();
            w.RegisterManagedEvent<EntityCreationRequest>();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var cattle = new Fdp.Interfaces.TkbTemplate("Cattle", TkbEntityTypes.Animal_Cattle);
            cattle.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.AnimalTemperamentDto { Species = (byte)AnimalSpecies.Cattle });
            db.Register(cattle);
            w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            w.SetSingleton(new GlobalTime { TotalTime = 1.0 });
            var area = w.CreateEntity();
            w.AddComponent(area, new SimTransform { Position = new Vector3(100, 0, 0), Rotation = Quaternion.Identity });
            w.AddComponent(area, new AnimalArea { Species = species, Count = count, Seed = 42 });
            w.AddComponent(area, new EntityGuid(AreaGuid));
            w.RegisterComponent<EntityInfo>();
            w.AddComponent(area, new EntityInfo { Name = new FixedString64("Pasture"), ForceId = ForceId.Neutral });
            // a 40 × 20 m field, relative to the area's anchor
            w.SetManagedComponent(area, new EditablePolyline { Points = new[] { new Vector2(-20, -10), new Vector2(20, -10), new Vector2(20, 10), new Vector2(-20, 10) } });
            if (populated) w.AddComponent(area, new AnimalAreaPopulated { At = (SimInstant)0.5 });
            return (w, area);
        }

        private static EntityCreationRequest[] Frame(EntityRepository w, AnimalAreaSystem sys)
        {
            sys.Execute(w, 0.1f);
            w.Bus.SwapBuffers();
            return w.Bus.ReadManaged<EntityCreationRequest>().ToArray();
        }

        [Fact]
        public void CE4623_AnArea_PopulatesOnce_InsideItsOutline_TransientWithDerivedIds_AndBecomesTheHerd()
        {
            var (w, area) = World(AnimalSpecies.Cattle, 6);
            var sys = new AnimalAreaSystem();
            var asked = Frame(w, sys);
            Assert.Equal(6, asked.Length);
            foreach (var r in asked)
            {
                Assert.Equal(TkbEntityTypes.Animal_Cattle, (long)r.TkbType);
                Assert.True(r.IsTransient);
                var at = (Vector3)r.InitialComponents.OfType<SimTransform>().Single().Position;
                Assert.InRange(at.X, 80f, 120f);
                Assert.InRange(at.Y, -10f, 10f);
                var home = r.InitialComponents.OfType<Home>().Single();
                Assert.Equal(new Vector3(100, 0, 0), (Vector3)home.Centre);
            }
            // ⭐ AB-10 — each named after its area, neutral (the checks and the entity list find them by name)
            Assert.Equal(Enumerable.Range(1, 6).Select(n => $"Pasture {n}"), asked.Select(r => r.InitialComponents.OfType<EntityInfo>().Single().Name.ToString()));
            Assert.All(asked, r => Assert.Equal(ForceId.Neutral, r.InitialComponents.OfType<EntityInfo>().Single().ForceId));
            var ids = asked.Select(r => r.InitialComponents.OfType<EntityGuid>().Single().Value).ToArray();
            Assert.Equal(6, ids.Distinct().Count());
            Assert.True(w.HasComponent<AnimalAreaPopulated>(area));
            Assert.True(w.HasComponent<HerdState>(area));                                   // the area is the herd
            Assert.Equal(GroupKind.Herd, w.GetComponentRO<Group>(area).Kind);               // ⭐ CE-4628 — with its Group header (centre, lead, count)
            Assert.Equal(new Vector3(100, 0, 0), (Vector3)w.GetComponentRO<Group>(area).Centre);
            Assert.Empty(Frame(w, sys));                                                    // never again

            var (w2, _) = World(AnimalSpecies.Cattle, 6);                                   // the same area in another run: the same ids
            Assert.Equal(ids, Frame(w2, new AnimalAreaSystem()).Select(r => r.InitialComponents.OfType<EntityGuid>().Single().Value).ToArray());

            // an animal arriving with the area's home joins its herd
            var cow = w.CreateEntity();
            w.AddComponent(cow, new SimTransform { Position = new Vector3(95, 0, 0), Rotation = Quaternion.Identity });
            w.AddComponent(cow, new AnimalState());
            w.AddComponent(cow, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)TkbEntityTypes.Animal_Cattle });
            w.AddComponent(cow, asked[0].InitialComponents.OfType<Home>().Single());
            new HerdSystem().Execute(w, 0.1f);
            Assert.Equal(area, w.GetComponentRO<GroupMember>(cow).Group);
            w.Dispose(); w2.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-1958</c> (pigs stuck in their pen's wall) — an ENCLOSED area's HOME circle fits INSIDE its outline with a body's room to spare: a 12 m
        /// square pen (farm-under-fire's) gives 6 − 1.5 = 4.5 m, so no grazing spot or flight is chosen past its wall. ⭐ An OPEN area keeps its reach (the
        /// outline's farthest corner) — its home is the animal's ground too (a guard dog's yard). 🔴 Red-proof: the farthest-vertex radius for the pen ⇒ 8.5 m.
        /// </summary>
        [Fact]
        public void CE1958_AnEnclosedAreasHome_FitsInsideItsOutline_AnOpenOneKeepsItsReach()
        {
            var (w, area) = World(AnimalSpecies.Pig, 3);
            w.GetComponentRW<AnimalArea>(area).Enclosed = 1;
            w.SetManagedComponent(area, new EditablePolyline { Points = new[] { new Vector2(-6, -6), new Vector2(6, -6), new Vector2(6, 6), new Vector2(-6, 6) } });
            var home = Frame(w, new AnimalAreaSystem())[0].InitialComponents.OfType<Home>().Single();
            Assert.Equal(6f - AnimalAreaSystem.BodyClearanceM, home.Radius, 3);
            Assert.Equal(home.Radius, w.GetComponentRO<Home>(area).Radius, 3);   // the herd's own home (its grazing spots) the same
            // the OPEN 40 × 20 m field keeps its reach: the farthest corner, 22.4 m
            var (w2, _) = World(AnimalSpecies.Cattle, 2);
            Assert.Equal(MathF.Sqrt(20f * 20f + 10f * 10f), Frame(w2, new AnimalAreaSystem())[0].InitialComponents.OfType<Home>().Single().Radius, 3);
            w.Dispose(); w2.Dispose();
        }

        /// <summary>⭐ <c>CE-4623</c> AB-10 — the PRODUCT registers every animal component: the shared registry the area (every node loads it with a
        /// scenario), the brain's registry the fear, herds and homes. 📐 Found by the demo: only the rails registered them, so in the product every
        /// "is it registered" guard was false — the scenario failed to load (<c>unknown component type name 'AnimalArea'</c>), and fear, herds and
        /// population were silently off. 🔴 Red-proof: drop the brain registry's animal lines ⇒ red.</summary>
        [Fact]
        public void CE4623_TheProductRegistries_RegisterEveryAnimalComponent()
        {
            using var w = new EntityRepository();
            Hrot.Map.Common.HrotSharedComponentRegistry.RegisterAll(w);
            Hrot.SimHost.CognitiveComponentRegistry.RegisterAll(w);
            Assert.True(w.IsComponentTypeRegistered<AnimalArea>());
            Assert.True(w.IsComponentTypeRegistered<AnimalAreaPopulated>());
            Assert.True(w.IsComponentTypeRegistered<AnimalState>());
            Assert.True(w.IsComponentTypeRegistered<FlockState>());
            Assert.True(w.IsComponentTypeRegistered<Fear>());
            Assert.True(w.IsComponentTypeRegistered<HerdState>());
            Assert.True(w.IsComponentTypeRegistered<GroupMember>());
            Assert.True(w.IsComponentTypeRegistered<Group>());          // ⭐ CE-4628 — the shared creature components
            Assert.True(w.IsComponentTypeRegistered<AnimalTasks>());
            Assert.True(w.IsComponentTypeRegistered<Demeanour>());
            Assert.True(w.IsComponentTypeRegistered<Home>());
        }

        /// <summary>A population area: an L-shaped outline (the notch is the top right quarter of its box) — <paramref name="count"/> civilians of two types.</summary>
        private static (EntityRepository W, Entity Area) Crowd(ushort count, string behavior = "CivilianHsm")
        {
            var (w, area) = World(AnimalSpecies.Cattle, count);
            ref var a = ref w.GetComponentRW<AnimalArea>(area);
            a.Kind = AreaPopulationKind.Civilian;
            a.Type0 = (TkbTypeId)TkbEntityTypes.Civilian_AdultMale;
            a.Type2 = (TkbTypeId)TkbEntityTypes.Civilian_AdultFemale;
            a.Behavior = new FixedString32(behavior);
            w.SetManagedComponent(area, new EditablePolyline { Points = L });
            return (w, area);
        }

        private static float Dist(Vector2[] o, Vector2 p)
        {
            float best = float.MaxValue;
            for (int i = 0; i < o.Length; i++)
            {
                Vector2 a = o[i], ab = o[(i + 1) % o.Length] - a;
                best = MathF.Min(best, Vector2.Distance(p, a + ab * Math.Clamp(Vector2.Dot(p - a, ab) / ab.LengthSquared(), 0f, 1f)));
            }
            return best;
        }

        private static readonly Vector2[] L = { new(-20, -20), new(20, -20), new(20, 0), new(0, 0), new(0, 20), new(-20, 20) };

        /// <summary>
        /// ⭐ <c>CE-13300</c> (docs/DESIGN_Scenario_Macros.md §19.7) — a CIVILIAN area populates its count of people of its types, every one INSIDE the
        /// (concave) outline, types alternating, each carrying the area's behaviour, neutral, named, transient; no herd or flock state; once.
        /// 🔴 Red-proofs: placement in the bounding box ⇒ men in the L's notch ⇒ red; only the first type dealt ⇒ red.
        /// </summary>
        [Fact]
        public void CE13300_ACivilianArea_PopulatesPeopleInsideAConcaveOutline_TypesAlternating_WithItsBehaviour()
        {
            var (w, area) = Crowd(30);
            var sys = new AnimalAreaSystem();
            var asked = Frame(w, sys);
            Assert.Equal(30, asked.Length);
            var local = new Vector2[30];
            for (int i = 0; i < 30; i++)
            {
                var r = asked[i];
                Assert.Equal(i % 2 == 0 ? TkbEntityTypes.Civilian_AdultMale : TkbEntityTypes.Civilian_AdultFemale, (long)r.TkbType);
                Assert.True(r.IsTransient);
                var at = (Vector3)r.InitialComponents.OfType<SimTransform>().Single().Position;
                local[i] = new Vector2(at.X - 100f, at.Y);
                Assert.True(Fdp.Toolkit.Terrain.PolygonMath.Contains(L, local[i]), $"civilian {i + 1} outside the outline at {local[i]}");
                var task = r.InitialComponents.OfType<Fdp.Toolkit.Behavior.Components.UnitIntent>().Single().Behavior!;
                Assert.Equal("CivilianHsm", task.Name);
                // ⭐ CE-3919 — his wander disc stays inside the outline: the radius is at most his distance to the nearest edge (default 12 m)
                float radius = System.Text.Json.JsonDocument.Parse(task.Params).RootElement.GetProperty("WanderRadius").GetSingle();
                Assert.InRange(radius, 0.05f, AnimalAreaSystem.CivilianWanderRadiusM);
                Assert.True(Dist(L, local[i]) >= AnimalAreaSystem.BodyClearanceM - 0.001f, $"civilian {i + 1} on the edge at {local[i]}");
                for (int k = 0; k < 64; k++)
                {
                    float ang = k * MathF.Tau / 64f;
                    var edge = local[i] + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * MathF.Max(radius - 0.1f, 0f);
                    Assert.True(Fdp.Toolkit.Terrain.PolygonMath.Contains(L, edge), $"civilian {i + 1} at {local[i]} wanders out of the outline ({radius} m)");
                }
                var info = r.InitialComponents.OfType<EntityInfo>().Single();
                Assert.Equal(($"Pasture {i + 1}", ForceId.Neutral), (info.Name.ToString(), info.ForceId));
                Assert.Empty(r.InitialComponents.OfType<Home>());
                Assert.Empty(r.InitialComponents.OfType<FlockState>());
            }
            Assert.Equal(30, asked.Select(r => r.InitialComponents.OfType<EntityGuid>().Single().Value).Distinct().Count());
            Assert.True(w.HasComponent<AnimalAreaPopulated>(area));
            Assert.False(w.HasComponent<HerdState>(area));
            Assert.False(w.HasComponent<Group>(area));
            Assert.Empty(Frame(w, sys));
            w.Dispose();

            var (plain, _) = Crowd(2, behavior: "");   // no behaviour named ⇒ the type's own default (nothing added)
            Assert.All(Frame(plain, new AnimalAreaSystem()), r => Assert.Empty(r.InitialComponents.OfType<Fdp.Toolkit.Behavior.Components.UnitIntent>()));
            plain.Dispose();
        }

        /// <summary>⭐ <c>CE-13300</c> — ONE total across every civilian area (R-3029, <see cref="AnimalAreaSystem.MaxCivilians"/>): the excess is not asked for.
        /// An animal area does not count. 🔴 Red-proof: no cap ⇒ 400 asked ⇒ red.</summary>
        [Fact]
        public void CE13300_TheCivilianCap_IsOneTotalAcrossAllAreas()
        {
            var (w, first) = Crowd(200);
            var cows = w.CreateEntity();
            w.AddComponent(cows, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            w.AddComponent(cows, new AnimalArea { Species = AnimalSpecies.Cattle, Count = 7, Seed = 1 });
            var second = w.CreateEntity();
            w.AddComponent(second, new SimTransform { Position = new Vector3(300, 0, 0), Rotation = Quaternion.Identity });
            var a = w.GetComponentRO<AnimalArea>(first);
            w.AddComponent(second, a);
            w.SetManagedComponent(second, new EditablePolyline { Points = L });
            var asked = Frame(w, new AnimalAreaSystem());
            Assert.Equal(AnimalAreaSystem.MaxCivilians, asked.Count(r => (long)r.TkbType != TkbEntityTypes.Animal_Cattle));
            Assert.Equal(7, asked.Count(r => (long)r.TkbType == TkbEntityTypes.Animal_Cattle));
            Assert.True(w.HasComponent<AnimalAreaPopulated>(second));
            w.Dispose();
        }

        /// <summary>⭐ <c>CE-13300</c> — the civilian fields are AUTHORED: a scenario saves and loads them (kind, types, behaviour).</summary>
        [Fact]
        public void CE13300_ACivilianAreasFields_AreSavedAndLoadedByAScenario()
        {
            var (w, area) = Crowd(30);
            var serializer = new ScenarioSerializerBuilder("TestSubsystem").Build();
            var dom = serializer.Serialize(w, new ScenarioHeader("TestSubsystem"));
            var into = new EntityRepository();
            into.RegisterComponent<SimTransform>();
            into.RegisterComponent<AnimalArea>();
            into.RegisterComponent<EntityGuid>();
            into.RegisterComponent<EntityInfo>();
            into.RegisterManagedComponent<EditablePolyline>();
            serializer.Deserialize(into, dom);
            var loaded = new System.Collections.Generic.List<AnimalArea>();
            foreach (var e in into.Query().With<AnimalArea>().Build()) loaded.Add(into.GetComponentRO<AnimalArea>(e));
            var x = w.GetComponentRO<AnimalArea>(area);
            var y = Assert.Single(loaded);
            Assert.Equal((AreaPopulationKind.Civilian, x.Count, x.Seed), (y.Kind, y.Count, y.Seed));
            Assert.Equal((x.Type0, x.Type1, x.Type2, x.Type3), (y.Type0, y.Type1, y.Type2, y.Type3));
            Assert.Equal("CivilianHsm", y.Behavior.ToString());
            w.Dispose(); into.Dispose();
        }

        [Fact]
        public void CE4623_ARestoredArea_AndAReplay_NeverRepopulate_AFlockAreaAsksForOneFlock()
        {
            var (restored, _) = World(AnimalSpecies.Cattle, 6, populated: true);
            Assert.Empty(Frame(restored, new AnimalAreaSystem()));
            restored.Dispose();

            var (replay, _) = World(AnimalSpecies.Cattle, 6);
            Fdp.Toolkit.Replay.ReplayState.Enter(replay);
            Assert.Empty(Frame(replay, new AnimalAreaSystem()));
            replay.Dispose();

            var (birds, _) = World(AnimalSpecies.BirdFlock, 35);
            var one = Assert.Single(Frame(birds, new AnimalAreaSystem()));
            Assert.Equal(TkbEntityTypes.Animal_BirdFlock, (long)one.TkbType);
            Assert.Equal((ushort)35, one.InitialComponents.OfType<FlockState>().Single().Count);
            birds.Dispose();
        }
    }
}
