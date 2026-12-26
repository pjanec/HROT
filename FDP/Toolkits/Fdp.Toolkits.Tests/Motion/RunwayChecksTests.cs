using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Scenario;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Tkb;
using Fdp.Toolkit.Tkb.Domain;
using Xunit;

namespace Fdp.Toolkit.Motion.Tests
{
    /// <summary>⭐ CE-13144 (DESIGN_Airfields_And_Runways §17) — the runway warnings: one owner (<see cref="RunwayChecks"/>), listed by the scenario problems.</summary>
    public sealed class RunwayChecksTests
    {
        private static readonly (string, FlightParams)[] A10 = { ("A-10C", new FlightParams { StallSpeedMps = 60f, TakeOffRunM = 950f, LandingRunM = 750f, GlideDeg = 3f }) };

        private static TerrainPrism Block(float x, float y, float top, TerrainPrismKind kind = TerrainPrismKind.Building) => new()
        {
            Kind = kind, TopZ = top, Footprint = new[] { new Vector2(x - 5, y - 5), new Vector2(x + 5, y - 5), new Vector2(x + 5, y + 5), new Vector2(x - 5, y + 5) },
            Min = new Vector2(x - 5, y - 5), Max = new Vector2(x + 5, y + 5),
        };

        private static TerrainRunway Runway(float length) => new("r", new Vector3(0, 0, 0), new Vector3(length, 0, 0), 45f);

        private static List<RunwayFinding> Check(TerrainRunway r, params TerrainPrism[] prisms)
        {
            var found = new List<RunwayFinding>();
            RunwayChecks.Check(new TerrainWorld { Name = "t", BoundsMin = new Vector2(-9000), BoundsMax = new Vector2(9000), Prisms = prisms, Runways = new[] { r } }, r, A10, found);
            return found;
        }

        /// <summary>A short strip warns for the take-off run and for the landing need (300 m + the run); a long one does not. 🔴 Red-proof: <c>LongEnoughToTakeOff</c> always true ⇒ no take-off line.</summary>
        [Fact]
        public void CE13144_AStripShorterThanAPlacedTypesRuns_Warns_OneLineEach()
        {
            var r = Runway(700f);
            var found = Check(r);
            Assert.Equal(new[] { RunwayFindingKind.TakeOffShort, RunwayFindingKind.LandingShort }, found.Select(f => f.Kind));
            Assert.Equal("700 m is shorter than A-10C's take-off run (950 m)", RunwayChecks.Text(r, found[0]));
            Assert.Equal("700 m is shorter than A-10C's landing need (1050 m)", RunwayChecks.Text(r, found[1]));
            Assert.Empty(Check(Runway(1200f)));
        }

        /// <summary>
        /// A building above the 3° surface beyond a threshold warns, naming the end it blocks, the height over and the distance out; a low one, one beside the funnel and one beside the runway do not. 🔴 Red-proof: the surface's slope
        /// taken as vertical ⇒ no line.
        /// </summary>
        [Fact]
        public void CE13144_AnObstacleAboveTheApproachSurface_Warns_ForTheEndItBlocks()
        {
            var r = Runway(1200f);                          // runs east: end 0 is "09", its approach comes from the west
            var found = Assert.Single(Check(r, Block(-200f, 0f, 20f)));
            Assert.Equal(RunwayFindingKind.Obstructed, found.Kind);
            Assert.Equal(0, found.End);
            Assert.Equal("a building 10 m above the 3.0° approach to 09, 195 m out", RunwayChecks.Text(r, found));
            var east = Assert.Single(Check(r, Block(1500f, 0f, 30f, TerrainPrismKind.Tree)));
            Assert.Equal(1, east.End);
            Assert.StartsWith("a tree", RunwayChecks.Text(r, east));
            Assert.Contains("approach to 27", RunwayChecks.Text(r, east));
            Assert.Empty(Check(r, Block(-200f, 0f, 9f), Block(-200f, 120f, 40f), Block(600f, 60f, 40f)));   // under the surface · outside the funnel · beside the strip
        }

        /// <summary>The scenario problems list a placed runway's findings with their texts, and a runway the terrain did not build.</summary>
        [Fact]
        public void CE13144_TheScenarioProblems_ListAPlacedRunwaysWarnings()
        {
            using var w = new EntityRepository();
            w.RegisterComponent<SimTransform>(); w.RegisterComponent<TerrainFeature>(); w.RegisterComponent<TkbIdentity>();
            var db = new TkbDatabase();
            var plane = new TkbTemplate("A-10C", (TkbTypeId)4242);
            plane.AddDescriptor(new LocomotionDto { Class = LocomotionClass.FixedWing });
            plane.AddDescriptor(new FlightParamsDto { StallSpeedMps = 60f, TakeOffRunM = 950f, LandingRunM = 750f, GlideDeg = 3f });
            var body = new BodyGeometryDto();
            body.GroundContacts.Add(new GroundContactPoint());
            plane.AddDescriptor(body);
            db.Register(plane);
            w.SetSingletonManaged<ITkbDatabase>(db);
            w.SetSingletonManaged(new TerrainWorld { Name = "t", BoundsMin = new Vector2(-9000), BoundsMax = new Vector2(9000), Runways = new[] { Runway(700f) } });
            Entity Put(float x, Action<Entity> add)
            {
                var e = w.CreateEntity();
                w.AddComponent(e, new SimTransform { Position = new Vector3(x, 0, 0), Rotation = Quaternion.Identity });
                add(e);
                return e;
            }
            var runway = Put(0f, e => w.AddComponent(e, new TerrainFeature { Kind = TerrainFeature.Runway }));
            var list = new List<ScenarioProblem>();
            ScenarioProblems.Collect(w, list, null);
            Assert.Empty(list);                             // no plane placed: nothing to be short for

            Put(100f, e => w.AddComponent(e, new TkbIdentity { TkbType = (TkbTypeId)4242 }));
            ScenarioProblems.Collect(w, list, null);
            Assert.Equal(2, list.Count);
            Assert.All(list, p => Assert.Equal((ScenarioProblemKind.Runway, runway), (p.Kind, p.Culprit)));
            Assert.EndsWith("700 m is shorter than A-10C's take-off run (950 m)", ScenarioProblems.Text(w, list[0], null));

            var lost = Put(5000f, e => w.AddComponent(e, new TerrainFeature { Kind = TerrainFeature.Runway }));
            ScenarioProblems.Collect(w, list, null);
            Assert.Contains(list, p => p.Kind == ScenarioProblemKind.RunwayNotBuilt && p.Culprit == lost);
        }
    }
}
