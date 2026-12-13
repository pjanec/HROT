using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using Fbt;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Combat.Executors;
using Fdp.Toolkit.Perception.Components;
using Fdp.Toolkit.Blueprints.Partitioning;
using Hrot.AI.Behaviors.Brains;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐ <c>CE-2152</c> C-c (R-b, Squad Tactics §7.5) — the library <c>Suppress</c>: a covering soldier puts rounds on a NAMED contact
    /// whether or not he can see him. 🔴 Red before: no order made a soldier fire — a <c>Hold</c> fires only when the soldier's own
    /// posture decision picks Suppress and he sees or remembers a target (§7.5.1).
    /// </summary>
    public sealed unsafe class SuppressNodesTests
    {
        private static readonly Vector3 EnemyAt = new(30f, 0f, 0f);

        private sealed class Coverer : IDisposable
        {
            public readonly EntityRepository Repo = new();
            public readonly Entity Self, Enemy;
            public SuppressContactParams P;
            public SuppressContactState Ws;

            public void Dispose() => Repo.Dispose();

            public Coverer(bool remembers, bool sees)
            {
                SimHostComponentRegistry.RegisterAll(Repo);
                CognitiveComponentRegistry.RegisterAll(Repo);
                BlueprintTierTable.RegisterAll(Repo);
                if (!Repo.IsComponentTypeRegistered<ActiveSensorTracks>()) Repo.RegisterComponent<ActiveSensorTracks>();
                Self = Repo.CreateEntity();
                Repo.AddComponent(Self, new BehaviorState());
                Repo.AddComponent(Self, new LocomotionChannel());
                Repo.AddComponent(Self, new WeaponChannel());
                Repo.AddComponent(Self, new WeaponState { Ammo = 150, MaxAmmo = 150, MagazineSize = 30, MagazineRounds = 30, ReloadSeconds = 3f });
                Repo.AddComponent(Self, new ActiveSensorTracks());
                Repo.AddComponent(Self, new TargetMemory());
                Enemy = Repo.CreateEntity();
                Repo.AddComponent(Enemy, new SimTransform { Position = EnemyAt, Rotation = Quaternion.Identity });
                if (remembers)
                {
                    ref var mem = ref Repo.GetComponentRW<TargetMemory>(Self);
                    mem.EntityIds[0] = (long)Enemy.PackedValue;
                    mem.Freshness[0] = Fdp.Toolkit.Perception.PerceptionConstants.FreshnessSaturation;
                    mem.Modalities[0] = (byte)SensorModality.Visual;
                    mem.PositionsX[0] = EnemyAt.X; mem.PositionsY[0] = EnemyAt.Y; mem.PositionsZ[0] = EnemyAt.Z;
                    mem.Count = 1;
                }
                if (sees)
                {
                    ref var t = ref Repo.GetComponentRW<ActiveSensorTracks>(Self);
                    t.EntityIds[0] = (long)Enemy.PackedValue;
                    t.Modalities[0] = (byte)SensorModality.Visual;
                    t.Count = 1;
                }
                Repo.SetSingleton(new GlobalTime { TotalTime = 1, DeltaTime = 0.1f, TimeScale = 1f, FrameNumber = 1 });
                P = new SuppressContactParams { Target = Enemy, Point = EnemyAt + new Vector3(2, 0, 0), HasPoint = 1, CooldownSeconds = 1f };
            }

            public NodeStatus Tick() => SuppressNodes.SuppressContact(ref P, ref Ws, Self, Repo);
            public ref WeaponChannel Channel => ref Repo.GetComponentRW<WeaponChannel>(Self);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-8314</c> — the squad-ordered suppressor uses D-15's ONE placement (<c>PostureNodes.PlaceSuppressor</c>): where he holds, the
        /// lowest stance whose round reaches the man he suppresses — open ground ⇒ prone; a chest-high (1.2 m) wall 2 m in front ⇒ standing over it;
        /// and the same for a man who never saw him, aimed at the squad's reported point. 📐 live pc-corridor-fight: Blue Squad 3's covering men
        /// crouched in the open (no stance rule). 🔴 Red-proof: drop the placement call ⇒ no stance asked ⇒ red.
        /// </summary>
        [Theory]
        [InlineData(0f, true, Fdp.Toolkit.Tkb.Domain.StanceId.Prone)]
        [InlineData(1.2f, true, Fdp.Toolkit.Tkb.Domain.StanceId.Standing)]
        [InlineData(0f, false, Fdp.Toolkit.Tkb.Domain.StanceId.Prone)]
        [InlineData(1.2f, false, Fdp.Toolkit.Tkb.Domain.StanceId.Standing)]
        public void CE8314_AnOrderedSuppressor_TakesTheLowestStanceThatReachesHim(float wall, bool remembers, Fdp.Toolkit.Tkb.Domain.StanceId expected)
        {
            using var c = new Coverer(remembers, sees: false);
            string feature = wall <= 0f ? "" : $$"""
                { "type": "Feature", "properties": { "kind": "wall", "height": {{wall.ToString(System.Globalization.CultureInfo.InvariantCulture)}}, "material": "concrete", "thickness": 0.3 },
                  "geometry": { "type": "LineString", "coordinates": [[102, 95], [102, 105]] } }
                """;
            c.Repo.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse($$"""
                { "type": "FeatureCollection", "hrot": { "schemaVersion": 1, "bounds": [0, 0, 200, 200], "groundZ": 0 }, "features": [ {{feature}} ] }
                """, "stance-range"));
            // he holds at (100, 100), the enemy 30 m east of him (the fixture's EnemyAt moved into the range)
            c.Repo.AddComponent(c.Self, new SimTransform { Position = new Vector3(100f, 100f, 0f), Rotation = Quaternion.Identity });
            c.Repo.AddComponent(c.Self, new Hrot.MuscleCharacter.Animation.Components.StanceIntent());
            // ⭐ CE-2494 (R-2147 ③) — D-15 is the rule for a man WILLING to be exposed: the 2 m wall is not cover at hand, so the ordinary
            //   soldier would fire prone in the open (TacticsTreesTests.CE2494_*); this man is brave
            if (!c.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.CombatTemperament>()) c.Repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.CombatTemperament>();
            c.Repo.AddComponent(c.Self, new Fdp.Toolkit.Behavior.Components.CombatTemperament { RiskAcceptance = 0.8f, Set = Fdp.Toolkit.Behavior.Components.CombatTemperament.RiskAcceptanceSet });
            var enemyAt = new Vector3(130f, 100f, 0f);
            c.Repo.GetComponentRW<SimTransform>(c.Enemy).Position = enemyAt;
            if (remembers)
            {
                ref var mem = ref c.Repo.GetComponentRW<TargetMemory>(c.Self);
                mem.PositionsX[0] = enemyAt.X; mem.PositionsY[0] = enemyAt.Y; mem.PositionsZ[0] = 0f;
            }
            c.P.Point = enemyAt;
            Assert.Equal(NodeStatus.Running, c.Tick());
            Assert.Equal(expected, c.Repo.GetComponentRO<Hrot.MuscleCharacter.Animation.Components.StanceIntent>(c.Self).TargetStance);
            Assert.NotEqual(Fdp.Toolkit.Navigation.NavigationConstants.ActionIdMoveTo, c.Repo.GetComponentRO<LocomotionChannel>(c.Self).ActiveAction);   // reach 0: he holds
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2537</c> (user `2026-12-12`: "seek cover behind cars and building edges and shoot from those") — a suppressor ALREADY in cover
        /// (a cover point at his feet facing the enemy) whose round reaches the enemy from some stance (over the 1.2 m wall 2 m in front) FIRES FROM
        /// THERE: no firing-position search although he has a search reach. Out of cover the search runs as before. 📐 uf-car-shootout: the Leader
        /// shuttled between two firing spots 3 m apart five times in 40 s. 🔴 Red-proof: no ReachesFromCover ⇒ he seeks.
        /// </summary>
        [Fact]
        public void CE2537_ASuppressorInCoverWhoReaches_FiresFromThere_NoSearch()
        {
            foreach (var (inCover, brave) in new[] { (true, false), (false, false), (true, true) })
            {
                using var c = new Coverer(remembers: true, sees: false);
                if (brave)   // ⭐ CE-2544 — a man WILLING to take the exposure still pushes to a better firing position (ts-aggression's bold man)
                {
                    if (!c.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.CombatTemperament>()) c.Repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.CombatTemperament>();
                    c.Repo.AddComponent(c.Self, new Fdp.Toolkit.Behavior.Components.CombatTemperament { RiskAcceptance = 0.9f, Set = Fdp.Toolkit.Behavior.Components.CombatTemperament.RiskAcceptanceSet });
                }
                c.Repo.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("""
                    { "type": "FeatureCollection", "hrot": { "schemaVersion": 1, "bounds": [0, 0, 200, 200], "groundZ": 0 }, "features": [
                      { "type": "Feature", "properties": { "kind": "wall", "height": 1.2, "material": "concrete", "thickness": 0.3 },
                        "geometry": { "type": "LineString", "coordinates": [[102, 95], [102, 105]] } } ] }
                    """, "stance-range"));
                if (inCover)
                    c.Repo.SetSingletonManaged<Fdp.Toolkit.Spatial.Eqs.ICoverProvider>(new Fdp.Toolkit.Spatial.Eqs.ManualCoverProvider(new[]
                    {
                        new Fdp.Toolkit.Spatial.Eqs.CoverPoint { PositionX = 100f, PositionY = 100f, DirectionX = 1f, DirectionY = 0f, Quality = 1f, StanceHeight = 1 },
                    }));
                c.Repo.AddComponent(c.Self, new SimTransform { Position = new Vector3(100f, 100f, 0f), Rotation = Quaternion.Identity });
                c.Repo.AddComponent(c.Self, new Hrot.MuscleCharacter.Animation.Components.StanceIntent());
                var enemyAt = new Vector3(130f, 100f, 0f);
                c.Repo.GetComponentRW<SimTransform>(c.Enemy).Position = enemyAt;
                ref var mem = ref c.Repo.GetComponentRW<TargetMemory>(c.Self);
                mem.PositionsX[0] = enemyAt.X; mem.PositionsY[0] = enemyAt.Y; mem.PositionsZ[0] = 0f;
                c.P.Point = enemyAt;
                c.P.From.SearchRadius = 20f;   // he COULD look for a firing position
                c.Tick();
                if (inCover && !brave) Assert.Equal(2, c.Ws.Place.Phase);   // he fires from where he is
                else Assert.NotEqual(2, c.Ws.Place.Phase);                  // out of cover, or a bold man: the search runs
            }
        }

        /// <summary>
        /// ⭐ <c>CE-2540</c> (the realism pack's P3, user: "crouch and immediately stand up and over and over") — a suppressor goes UP at once when
        /// only a higher stance reaches (prone in the open, then a chest-high wall appears: standing), but DOWN only once the lower stance has kept
        /// reaching for <c>SuppressLowerSeconds</c> (the wall gone: still standing 1 s and 2 s later, prone after 3 s). 🔴 Red-proof: no wait ⇒ prone
        /// at the first re-pick ⇒ red.
        /// </summary>
        [Fact]
        public void CE2540_ASuppressor_GoesUpAtOnce_DownOnlyAfterItKeepsReaching()
        {
            using var c = new Coverer(remembers: true, sees: false);
            string open = """{ "type": "FeatureCollection", "hrot": { "schemaVersion": 1, "bounds": [0, 0, 200, 200], "groundZ": 0 }, "features": [] }""";
            string walled = """
                { "type": "FeatureCollection", "hrot": { "schemaVersion": 1, "bounds": [0, 0, 200, 200], "groundZ": 0 }, "features": [
                  { "type": "Feature", "properties": { "kind": "wall", "height": 1.2, "material": "concrete", "thickness": 0.3 },
                    "geometry": { "type": "LineString", "coordinates": [[102, 95], [102, 105]] } } ] }
                """;
            c.Repo.AddComponent(c.Self, new SimTransform { Position = new Vector3(100f, 100f, 0f), Rotation = Quaternion.Identity });
            c.Repo.AddComponent(c.Self, new Hrot.MuscleCharacter.Animation.Components.StanceIntent());
            if (!c.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.CombatTemperament>()) c.Repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.CombatTemperament>();
            c.Repo.AddComponent(c.Self, new Fdp.Toolkit.Behavior.Components.CombatTemperament { RiskAcceptance = 0.8f, Set = Fdp.Toolkit.Behavior.Components.CombatTemperament.RiskAcceptanceSet });
            var enemyAt = new Vector3(130f, 100f, 0f);
            c.Repo.GetComponentRW<SimTransform>(c.Enemy).Position = enemyAt;
            ref var mem = ref c.Repo.GetComponentRW<TargetMemory>(c.Self);
            mem.PositionsX[0] = enemyAt.X; mem.PositionsY[0] = enemyAt.Y; mem.PositionsZ[0] = 0f;
            c.P.Point = enemyAt;
            Fdp.Toolkit.Tkb.Domain.StanceId At(double t, string terrain)
            {
                c.Repo.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(terrain, "stance-range"));
                c.Repo.SetSimulationTime((float)t);
                c.Tick();
                return c.Repo.GetComponentRO<Hrot.MuscleCharacter.Animation.Components.StanceIntent>(c.Self).TargetStance;
            }
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Prone, At(1.0, open));        // first pick: the lowest that reaches
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Standing, At(2.1, walled));   // up at once
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Standing, At(3.2, open));     // prone reaches again: he waits
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Standing, At(4.3, open));
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Standing, At(5.4, open));
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Prone, At(6.5, open));        // 3.3 s of it: down
        }

        /// <summary>
        /// ⭐⭐ <c>CE-8319</c> — a round at the squad's REPORTED point (a man who never saw him) goes at that point ON THE GROUND: a reported post is 2-D
        /// (Z 0), and on ground 50 m up the round flew at a point 50 m under it and "expired" (📐 village-street, ground ≈ 176 m: 220 of 262 rounds).
        /// 🔴 Red-proof: aim the point as given ⇒ Z 0 ⇒ red.
        /// </summary>
        [Fact]
        public void CE8319_ARoundAtTheReportedPoint_IsAimedOnTheGround_NotUnderIt()
        {
            using var c = new Coverer(remembers: false, sees: false);
            c.Repo.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("""
                { "type": "FeatureCollection", "hrot": { "schemaVersion": 1, "bounds": [0, 0, 200, 200], "groundZ": 50 }, "features": [] }
                """, "raised"));
            c.Repo.AddComponent(c.Self, new SimTransform { Position = new Vector3(100f, 100f, 50f), Rotation = Quaternion.Identity });
            c.P.Point = new Vector3(130f, 100f, 0f);   // 2-D, as the squad reports it
            Assert.Equal(NodeStatus.Running, c.Tick());
            Assert.Equal(CombatConstants.ActionIdFireAtPoint, c.Channel.ActiveAction);
            var fire = Unsafe.As<byte, FireAtPointParams>(ref c.Channel.Params[0]);
            Assert.InRange(fire.Point.Z, 50f, 52f);   // on the ground + the blind aim height
        }

        [Fact]
        public void CE2152_ASuppressorWhoSeesHim_FiresAimedAtHim()
        {
            using var c = new Coverer(remembers: true, sees: true);
            Assert.Equal(NodeStatus.Running, c.Tick());
            Assert.Equal(CombatConstants.ActionIdAimAndFire, c.Channel.ActiveAction);
            var fire = Unsafe.As<byte, AimAndFireParams>(ref c.Channel.Params[0]);
            Assert.Equal(c.Enemy, fire.Target);
            Assert.Equal(1, fire.BlindFire);   // the executor fires aimed while seen, blind at the memory when he hides
        }

        [Fact]
        public void CE2152_ASuppressorWhoRemembersButCannotSeeHim_StillFiresAtHim_Blind()
        {
            using var c = new Coverer(remembers: true, sees: false);
            Assert.Equal(NodeStatus.Running, c.Tick());
            Assert.Equal(CombatConstants.ActionIdAimAndFire, c.Channel.ActiveAction);
            var fire = Unsafe.As<byte, AimAndFireParams>(ref c.Channel.Params[0]);
            Assert.Equal(c.Enemy, fire.Target);
            Assert.Equal(1, fire.BlindFire);
        }

        [Fact]
        public void CE2152_ASuppressorWhoNeverSawHim_FiresAtTheSquadsReportedPoint()
        {
            using var c = new Coverer(remembers: false, sees: false);
            Assert.Equal(NodeStatus.Running, c.Tick());
            Assert.Equal(CombatConstants.ActionIdFireAtPoint, c.Channel.ActiveAction);
            var fire = Unsafe.As<byte, FireAtPointParams>(ref c.Channel.Params[0]);
            Assert.Equal(c.P.Point, fire.Point);
            uint started = c.Channel.ActionInstanceId;
            c.Tick();
            Assert.Equal(started, c.Channel.ActionInstanceId);   // one action, not restarted every tick
        }

        [Fact]
        public void CE2152_WhenHeIsDown_TheSuppressorStops()
        {
            using var c = new Coverer(remembers: false, sees: false);
            c.Tick();
            c.Repo.AddComponent(c.Enemy, new Health { Current = 0f, Max = 100f });
            c.Tick();
            Assert.Equal(0, c.Channel.ActiveAction);
        }
    }
}
