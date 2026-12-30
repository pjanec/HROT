using System.Linq;
using System;
using System.Numerics;
using CarKinem.Spatial;
using Fdp.Core;
using Fdp.Core.Collections;
using Fdp.Interfaces;
using Fdp.Toolkit.Civilians;
using Fdp.Toolkit.Perception.Components;
using Fdp.Toolkit.Perception.Sensors;
using Fdp.Toolkit.Perception.Signatures;
using Fdp.Toolkit.Perception.Tests;
using Fdp.Toolkit.Spatial.Eqs;
using Fdp.Toolkit.Tkb.Domain;
using Xunit;

namespace Fdp.Toolkit.Tests.Perception
{
    /// <summary>
    /// ⭐⭐ AQ104 E ② / AQ105 D (R-2079, R-2080; docs/DESIGN_Thermal_And_Acoustic_Sensing.md §8.8) — what the hearing sensor hears
    /// through a building, and a shout. A wall or a slab between halves how far a high sound carries (never more than its material
    /// stops), a low one loses a fifth of that; a man whose Utterance is a shouted kind is heard ~40 m while he speaks, talk is not.
    /// </summary>
    public sealed class AcousticHearingTests
    {
        // a two-storey house, 10 x 10 m at the origin, a slab at z 3; no interior walls, no openings
        private const string Walls = "\"walls\":[{\"from\":[0,0],\"to\":[10,0]},{\"from\":[10,0],\"to\":[10,10]},{\"from\":[10,10],\"to\":[0,10]},{\"from\":[0,10],\"to\":[0,0]}]";
        private static readonly string House =
            "{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[-100,-100,200,100],\"groundZ\":0},\"features\":[" +
            "{\"type\":\"Feature\",\"properties\":{\"kind\":\"building\",\"label\":\"H\",\"building\":{\"footprint\":[[0,0],[10,0],[10,10],[0,10]]," +
            "\"storeys\":[{\"height\":3," + Walls + "},{\"height\":3," + Walls + "}]}},\"geometry\":{\"type\":\"Point\",\"coordinates\":[0,0]}}]}";

        private static EntityRepository World(bool house)
        {
            var w = PerceptionTestWorldFactory.Create();
            w.RegisterComponent<AcousticEmitter>();
            w.RegisterComponent<Utterance>();
            w.RegisterComponent<EqsSensor>();
            w.RegisterManagedComponent<SensorCapability>();
            w.SetSingleton(new GlobalTime { TotalTime = 0 });
            if (house)
            {
                w.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
                w.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(House, "h"));
            }
            return w;
        }

        private static Entity Man(EntityRepository w, Vector3 at, ForceId force)
        {
            var e = w.CreateEntity();
            w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            w.AddComponent(e, new EntityInfo { ForceId = force });
            return e;
        }

        // one solve of a 100 m ear at `ear`, with `source` in the grid; how many answers
        private static int Solve(EntityRepository w, Vector3 ear, Entity? source = null, ForceId side = ForceId.Friend, bool civilian = false)
        {
            var unit = Man(w, ear, side);
            if (civilian)
            {
                if (!w.IsComponentTypeRegistered<Fdp.Toolkit.Civilians.CivilianState>()) w.RegisterComponent<Fdp.Toolkit.Civilians.CivilianState>();
                w.AddComponent(unit, new Fdp.Toolkit.Civilians.CivilianState());
            }
            var s = w.CreateEntity();
            var entry = new SensorEntryDto { Acoustic = new AcousticSensorDto { Range = 100f } };
            w.SetManagedComponent(s, new SensorCapability { Default = entry, Current = entry });
            w.SetSingleton(new GlobalTime { TotalTime = 0.1 });   // a solve hears what was made before its own time
            var grid = SpatialHashGrid.Create(100, 100, 5f, 1000, Allocator.Persistent);
            try
            {
                grid.Clear();
                if (source is { } src)
                {
                    var p = w.GetComponentRO<SimTransform>(src).Position;
                    grid.Add(src, new Vector2(p.X, p.Y));
                }
                var sensor = new EqsSensor { ContextSlot0 = unit };
                Span<EqsResult> c = stackalloc EqsResult[8];
                return new AcousticSensorGenerator(grid).Generate(s, ref sensor, w, c);
            }
            finally { grid.Dispose(); }
        }

        // a short sound of `cls` made at `at`, carrying `carry`, heard at `ear`?
        private static bool Heard(bool house, Vector3 at, Vector3 ear, float carry, SoundSourceClass cls)
        {
            using var w = World(house);
            var maker = Man(w, at, ForceId.Hostile);
            SoundEmissionRing.Of(w).Append(new SoundEmission { Source = maker.PackedValue, Force = (byte)ForceId.Hostile,
                Kind = (byte)SoundKind.Movement, Class = (byte)cls, At = at, Carry = carry });
            return Solve(w, ear) == 1;
        }

        /// <summary>⭐⭐ <c>CE-4621</c> MC-4 (Motorcycle MV-7, R-2123) — riding masks hearing: a man on a vehicle moving at 10 m/s hears a quarter as
        /// far (his engine, the wind); stopped on it, or walking at the same speed unmounted, he hears all of it. ✅ Red-proof: the riding factor
        /// left out of <c>TryEars</c> ⇒ the rider hears 100 m ⇒ red.</summary>
        [Theory]
        [InlineData(true, 10f, 0.25f)]
        [InlineData(true, 2f, 1f)]
        [InlineData(false, 10f, 1f)]
        public void CE4621_MC4_ARiderOnAMovingVehicle_HearsAQuarterAsFar_StoppedOrUnmountedAll(bool embarked, float speed, float factor)
        {
            using var w = World(false);
            if (!w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>()) w.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
            if (!w.IsComponentTypeRegistered<SimVelocity>()) w.RegisterComponent<SimVelocity>();
            var unit = Man(w, Vector3.Zero, ForceId.Friend);
            w.AddComponent(unit, new SimVelocity { Linear = new Vector3(speed, 0f, 0f) });
            if (embarked) w.AddComponent(unit, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { Exposed = 1 });
            var s = w.CreateEntity();
            var entry = new SensorEntryDto { Acoustic = new AcousticSensorDto { Range = 100f } };
            w.SetManagedComponent(s, new SensorCapability { Default = entry, Current = entry });
            Assert.True(AcousticSensorGenerator.TryEars(w, s, unit, out var ears));
            Assert.Equal(100f * factor, ears.Range, 2);
        }

        /// <summary>⭐ AQ104 E ② / ⭐ <c>CE-2479</c> (R-2143 — a wall costs its material's REAL loss, no one-halving cap) — inside a closed concrete box,
        /// 13 m from a man outside its west wall: footsteps carrying 30 m are heard in the open and NOT through the wall (40 dB, High band: 0.3 m);
        /// a rifle shot (Mid, ×0.6: 24 dB) carrying 400 m still is (25 m), one carrying 150 m is not (9.5 m). ✅ Red-proofs: the wall line removed ⇒
        /// the steps heard through the wall ⇒ red; the cap back (6 dB) ⇒ the 30 m steps heard (15 m) ⇒ red.</summary>
        [Fact]
        public void AQ104E_CE2479_AWallBetween_StopsFootsteps_ARifleShotPasses()
        {
            var inside = new Vector3(5f, 5f, 0f);
            var outside = new Vector3(-8f, 5f, 0f);
            Assert.True(Heard(false, inside, outside, 30f, SoundSourceClass.Footsteps));
            Assert.False(Heard(true, inside, outside, 30f, SoundSourceClass.Footsteps));
            Assert.True(Heard(true, inside, outside, 400f, SoundSourceClass.SmallArms));
            Assert.False(Heard(true, inside, outside, 150f, SoundSourceClass.SmallArms));
        }

        /// <summary>⭐ <c>CE-4666</c> (D-8) — a sound heard STRAIGHT (open ground, nothing between) carries no via bit: its point is the source
        /// estimate. ✅ Red-proof: the bit set on every answer ⇒ red.</summary>
        [Fact]
        public void CE4666_ASoundHeardStraight_HasNoViaBit()
        {
            using var w = World(false);
            var at = new Vector3(5f, 5f, 0f);
            var maker = Man(w, at, ForceId.Hostile);
            SoundEmissionRing.Of(w).Append(new SoundEmission { Source = maker.PackedValue, Force = (byte)ForceId.Hostile,
                Kind = (byte)SoundKind.Shot, Class = (byte)SoundSourceClass.SmallArms, At = at, Carry = 50f });
            var unit = Man(w, new Vector3(-8f, 5f, 0f), ForceId.Friend);
            var s = w.CreateEntity();
            var entry = new SensorEntryDto { Acoustic = new AcousticSensorDto { Range = 100f } };
            w.SetManagedComponent(s, new SensorCapability { Default = entry, Current = entry });
            w.SetSingleton(new GlobalTime { TotalTime = 0.1 });
            var grid = SpatialHashGrid.Create(100, 100, 5f, 1000, Allocator.Persistent);
            try
            {
                var sensor = new EqsSensor { ContextSlot0 = unit };
                Span<EqsResult> c = stackalloc EqsResult[8];
                Assert.Equal(1, new AcousticSensorGenerator(grid).Generate(s, ref sensor, w, c));
                Assert.Equal(0, c[0].Flags & AcousticPerception.ViaMask);
            }
            finally { grid.Dispose(); }
        }

        /// <summary>⭐ AQ104 E ② / ⭐ <c>CE-2479</c> — the slab: steps upstairs, 3 m over a man downstairs, are not heard through a concrete slab (the
        /// airborne loss — ⚠ impact sound through a floor is not modelled, Sensing §8.6f); a rifle shot up there carrying 100 m is (6.3 m).</summary>
        [Fact]
        public void AQ104E_CE2479_ASlabBetween_StopsSteps_NotAShot()
        {
            var below = new Vector3(5f, 5f, 0f);
            var above = new Vector3(5f, 5f, 3f);
            Assert.False(Heard(true, above, below, 8f, SoundSourceClass.Footsteps));
            Assert.True(Heard(true, above, below, 100f, SoundSourceClass.SmallArms));
        }

        /// <summary>⭐ AQ104 E ② (Q95 B3) / ⭐ <c>CE-2479</c> — the band: an explosion (Low, × 0.2 of the wall's 40 dB = 8 dB) keeps ~40 % of its carry
        /// through the wall that stops the steps: carrying 40 m it is heard 13 m away (16 m), carrying 15 m it is not (6 m).</summary>
        [Fact]
        public void AQ104E_ALowSound_PassesTheWall()
        {
            Assert.True(Heard(true, new Vector3(5f, 5f, 0f), new Vector3(-8f, 5f, 0f), 40f, SoundSourceClass.Explosion));
            Assert.False(Heard(true, new Vector3(5f, 5f, 0f), new Vector3(-8f, 5f, 0f), 15f, SoundSourceClass.Explosion));
            Assert.Equal(1f, AcousticPerception.WallFactor(null, Vector3.Zero, Vector3.One, (byte)SoundSourceClass.Footsteps));
        }

        /// <summary>⭐ AQ106 (R-3050) F — at the SENSOR: steps in house-2f's west room, a man in the east room, the hall door open; an 8 m carry
        /// is heard (6.5 m away, round through the door) though the straight line alone (the inner wall's halving) would stop it at 4 m, and
        /// the answer is placed at the DOORWAY, not on the steps. ✅ Red-proof: the answer at the source (<c>where</c>) ⇒ red.</summary>
        [Fact]
        public void AQ106_ASoundRoundTheCorner_IsHeard_FromTheDoorway()
        {
            var folder = System.IO.Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "bt-range");
            string json = "{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[-50,-50,50,50],\"groundZ\":0},\"features\":[" +
                          "{\"type\":\"Feature\",\"properties\":{\"kind\":\"building\",\"template\":\"house-2f\",\"label\":\"H\",\"baseZ\":0," +
                          "\"rotation\":0,\"doors\":{\"hall\":\"open\"}},\"geometry\":{\"type\":\"Point\",\"coordinates\":[0,0]}}]}";
            using var w = World(house: false);
            w.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            w.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(json, "h", Fdp.Toolkit.Terrain.TerrainAssets.ForFolder(folder)));
            var source = new Vector3(2f, 6.6f, 0f);
            var maker = Man(w, source, ForceId.Hostile);
            SoundEmissionRing.Of(w).Append(new SoundEmission { Source = maker.PackedValue, Force = (byte)ForceId.Hostile,
                Kind = (byte)SoundKind.Movement, Class = (byte)SoundSourceClass.Footsteps, At = source, Carry = 8f });
            var unit = Man(w, new Vector3(8f, 4f, 0f), ForceId.Friend);
            var s = w.CreateEntity();
            var entry = new SensorEntryDto { Acoustic = new AcousticSensorDto { Range = 100f } };
            w.SetManagedComponent(s, new SensorCapability { Default = entry, Current = entry });
            w.SetSingleton(new GlobalTime { TotalTime = 0.1 });
            var grid = SpatialHashGrid.Create(100, 100, 5f, 1000, Allocator.Persistent);
            try
            {
                var sensor = new EqsSensor { ContextSlot0 = unit };
                Span<EqsResult> c = stackalloc EqsResult[8];
                Assert.Equal(1, new AcousticSensorGenerator(grid).Generate(s, ref sensor, w, c));
                var heardAt = new Vector2(c[0].PositionX, c[0].PositionY);
                Assert.True(Vector2.Distance(heardAt, new Vector2(5f, 6.6f)) <= c[0].Score + 0.1f, $"answered at {heardAt}, radius {c[0].Score}");
                Assert.True(Vector2.Distance(heardAt, new Vector2(source.X, source.Y)) > 1.5f, $"answered on the steps themselves: {heardAt}");
                // ⭐ CE-4666 (D-8) — and the answer says so: heard FROM the doorway, not from the source
                Assert.True((c[0].Flags & AcousticPerception.ViaMask) != 0, "heard through the doorway: the via bit");
            }
            finally { grid.Dispose(); }
        }

        /// <summary>⭐ AQ106 L — the debug explain is a dry run of the SAME sensor: in house-2f, steps round the open hall door (heard, via the
        /// openings, waypoints through the doorway), a shot 300 m off carrying 100 m (beyond its carry), a friend's steps (his own side); and
        /// what it calls heard is exactly what the sensor answered. ✅ Red-proof: Explain judging without the walls ⇒ reasons disagree ⇒ red.</summary>
        [Fact]
        public void AQ106L_ExplainHearing_GivesEachSoundsVerdict_AsTheSensorHeardIt()
        {
            var folder = System.IO.Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "bt-range");
            string json = "{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[-500,-500,500,500],\"groundZ\":0},\"features\":[" +
                          "{\"type\":\"Feature\",\"properties\":{\"kind\":\"building\",\"template\":\"house-2f\",\"label\":\"H\",\"baseZ\":0," +
                          "\"rotation\":0,\"doors\":{\"hall\":\"open\"}},\"geometry\":{\"type\":\"Point\",\"coordinates\":[0,0]}}]}";
            using var w = World(house: false);
            w.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            w.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(json, "h", Fdp.Toolkit.Terrain.TerrainAssets.ForFolder(folder)));
            var ring = SoundEmissionRing.Of(w);
            var steps = Man(w, new Vector3(2f, 6.6f, 0f), ForceId.Hostile);
            ring.Append(new SoundEmission { Source = steps.PackedValue, Force = (byte)ForceId.Hostile, Kind = (byte)SoundKind.Movement,
                Class = (byte)SoundSourceClass.Footsteps, At = new Vector3(2f, 6.6f, 0f), Carry = 8f });
            var far = Man(w, new Vector3(300f, 0f, 0f), ForceId.Hostile);
            ring.Append(new SoundEmission { Source = far.PackedValue, Force = (byte)ForceId.Hostile, Kind = (byte)SoundKind.Shot,
                Class = (byte)SoundSourceClass.SmallArms, At = new Vector3(300f, 0f, 0f), Carry = 100f });
            var friend = Man(w, new Vector3(9f, 6f, 0f), ForceId.Friend);
            ring.Append(new SoundEmission { Source = friend.PackedValue, Force = (byte)ForceId.Friend, Kind = (byte)SoundKind.Movement,
                Class = (byte)SoundSourceClass.Footsteps, At = new Vector3(9f, 6f, 0f), Carry = 20f });
            var unit = Man(w, new Vector3(8f, 4f, 0f), ForceId.Friend);
            var s = w.CreateEntity();
            var entry = new SensorEntryDto { Acoustic = new AcousticSensorDto { Range = 100f } };
            w.SetManagedComponent(s, new SensorCapability { Default = entry, Current = entry });
            w.RegisterComponent<Fdp.Toolkit.Replication.Components.PartMetadata>();
            w.AddComponent(s, new Fdp.Toolkit.Replication.Components.PartMetadata { ParentEntity = unit });
            w.SetSingleton(new GlobalTime { TotalTime = 0.1 });

            var list = new System.Collections.Generic.List<HeardSoundExplanation>();
            Assert.True(HearingExplain.TryExplain(w, unit, 10, list, out var why), why);
            var byFrom = list.ToDictionary(x => x.Source);
            Assert.Equal(HearingReason.Heard, byFrom[steps.PackedValue].Verdict.Reason);
            Assert.Equal(SoundVia.Openings, byFrom[steps.PackedValue].Verdict.Route.Via);
            Assert.Contains(byFrom[steps.PackedValue].Waypoints, p => Vector2.Distance(new Vector2(p.X, p.Y), new Vector2(5f, 6.6f)) < 0.3f);
            Assert.Equal(HearingReason.BeyondItsCarry, byFrom[far.PackedValue].Verdict.Reason);
            Assert.Equal(HearingReason.HisOwnSide, byFrom[friend.PackedValue].Verdict.Reason);

            var grid = SpatialHashGrid.Create(100, 100, 5f, 1000, Allocator.Persistent);
            try
            {
                var sensor = new EqsSensor { ContextSlot0 = unit };
                Span<EqsResult> c = stackalloc EqsResult[8];
                Assert.Equal(list.Count(x => x.Verdict.Reason == HearingReason.Heard), new AcousticSensorGenerator(grid).Generate(s, ref sensor, w, c));
            }
            finally { grid.Dispose(); }
        }

        /// <summary>⭐ AQ105 D (R-2080) — a SHOUT: a hostile challenging 30 m off is heard (no emitter needed); talk is not; 50 m is past
        /// the voice's 40 m; his own side never. ✅ Red-proof: the voice line removed from <c>AcousticSensorGenerator.Generate</c> ⇒ the
        /// challenge unheard ⇒ red.</summary>
        [Theory]
        [InlineData(UtteranceKind.Challenge, 30f, ForceId.Hostile, true)]
        [InlineData(UtteranceKind.CallManDown, 30f, ForceId.Hostile, true)]
        [InlineData(UtteranceKind.Talk, 30f, ForceId.Hostile, false)]
        [InlineData(UtteranceKind.Challenge, 50f, ForceId.Hostile, false)]
        [InlineData(UtteranceKind.Challenge, 30f, ForceId.Friend, false)]
        public void AQ105D_AShout_IsHeardByTheEnemyInEarshot(UtteranceKind kind, float distance, ForceId side, bool heard)
        {
            using var w = World(house: false);
            var speaker = Man(w, new Vector3(distance, 0f, 0f), side);
            w.AddComponent(speaker, new Utterance { Kind = kind, Until = (SimInstant)5.0 });
            Assert.Equal(heard ? 1 : 0, Solve(w, Vector3.Zero, speaker));
        }

        /// <summary>⭐⭐ <c>CE-4623</c> AB-8 (Animals AR-7) — ANIMAL calls on the voice path, each at its own range: a soldier (a 100 m ear) hears a
        /// guard dog's BARK and a cow's CALL at 80 m, where a man's shouted challenge (40 m) is lost; through the same door the operator hears.
        /// 🔴 Red-proof: the shout line back to the man's voice range for every kind ⇒ the bark unheard ⇒ red.</summary>
        [Theory]
        [InlineData(UtteranceKind.Bark, 80f, true)]
        [InlineData(UtteranceKind.AnimalCall, 80f, true)]
        [InlineData(UtteranceKind.AnimalAlarm, 80f, true)]
        [InlineData(UtteranceKind.Challenge, 80f, false)]
        public void CE4623_ABark_AndACall_AreHeardAtTheirOwnRange(UtteranceKind kind, float distance, bool heard)
        {
            using var w = World(house: false);
            var dog = Man(w, new Vector3(distance, 0f, 0f), ForceId.Neutral);
            w.AddComponent(dog, new Utterance { Kind = kind, Until = (SimInstant)5.0 });
            Assert.Equal(heard ? 1 : 0, Solve(w, Vector3.Zero, dog));
        }

        /// <summary>⭐⭐ <c>CE-4871</c> — a CALM animal's hooves are no contact to a man (CE-3453's rule for sight, <c>Animals.NotAContact</c>, now
        /// for hearing): a grazing cow walking 20 m off is not heard as an anonymous contact; the same cow ATTACKING is, and so is a neutral man
        /// walking there. 📌 farm-under-fire: the M1 heard the herd as four anonymous contacts, its SOP took them for a first threat at 1.7 s and
        /// it never drove its route.</summary>
        [Theory]
        [InlineData(false, false, false, false)]   // a calm cow walking (the emitter): not heard as a contact
        [InlineData(false, false, false, true)]    // a calm cow's hooves in the sound ring (AB-8 — what the live run heard): not heard
        [InlineData(false, true,  true,  false)]   // an attacking cow: heard
        [InlineData(false, true,  true,  true)]
        [InlineData(true,  false, true,  false)]   // a man walking there: heard
        [InlineData(true,  false, true,  true)]
        public void CE4871_ACalmAnimalsSteps_AreNoContact_ToAMan(bool aMan, bool attacking, bool heard, bool viaRing)
        {
            using var w = World(house: false);
            if (!w.IsComponentTypeRegistered<Fdp.Toolkit.Animals.AnimalState>()) w.RegisterComponent<Fdp.Toolkit.Animals.AnimalState>();
            var at = new Vector3(20f, 0f, 0f);
            var walker = Man(w, at, ForceId.Neutral);
            if (viaRing)
                SoundEmissionRing.Of(w).Append(new SoundEmission { Source = walker.PackedValue, Force = (byte)ForceId.Neutral,
                    Kind = (byte)SoundKind.Movement, Class = (byte)SoundSourceClass.Footsteps, At = at, Carry = 25f });
            else
                w.AddComponent(walker, new AcousticEmitter { CurrentMovingRange = 25f, MovingClass = (byte)SoundSourceClass.Footsteps });
            if (!aMan)
                w.AddComponent(walker, new Fdp.Toolkit.Animals.AnimalState { Flags = attacking ? Fdp.Toolkit.Animals.AnimalFlags.Dangerous : default });
            Assert.Equal(heard ? 1 : 0, Solve(w, Vector3.Zero, viaRing ? null : walker));
        }

        /// <summary>⭐⭐ <c>CE-13364</c> — a heard sound keeps its CLASS, all of them: the flag bits held three bits and the classes run to 11 (📐 a crash was heard as a tracked
        /// engine, a flamethrower's roar as footsteps). And the class's bits touch no other field's. 🔴 Red-proof (compiles): the high bit dropped from <c>ClassBits</c>.</summary>
        [Fact]
        public void CE13364_EverySoundClass_SurvivesTheAnswersFlagBits()
        {
            foreach (var cls in Enum.GetValues<SoundSourceClass>())
            {
                int bits = AcousticPerception.ClassBits((byte)cls);
                Assert.Equal((byte)cls, AcousticPerception.ClassOf(unchecked((short)bits)));
                Assert.Equal((byte)cls, AcousticPerception.ClassOf(unchecked((short)(bits | AcousticPerception.KindMask | AcousticPerception.FamilyMask | AcousticPerception.ViaMask))));
                Assert.Equal(0, bits & (AcousticPerception.KindMask | AcousticPerception.ViaMask | (0x7 << AcousticPerception.FamilyShift)));
            }
        }

        /// <summary>⭐⭐ <c>CE-2629</c> (Living City SD-2) — a CIVILIAN hears his own side's BLAST: a bomb frightens him whoever
        /// set it off; his own side's shots and steps stay no contact, and a SOLDIER still drops his own side's blast. The explainer gives the same verdict.
        /// 🔴 Red-proof: drop the civilian clause from <c>AcousticPerception.HisOwnSide</c> ⇒ the Neutral crowd never hears the Neutral bomber's blast.</summary>
        [Theory]
        [InlineData(true,  SoundSourceClass.Explosion, true)]
        [InlineData(true,  SoundSourceClass.Crash, true)]        // ⭐ CE-13364 — a car crash too: the witness who calls it in
        [InlineData(false, SoundSourceClass.Crash, false)]
        [InlineData(true,  SoundSourceClass.SmallArms, false)]   // ⛔ narrowed: a celebration's shots into the air frighten no guest
        [InlineData(true,  SoundSourceClass.Footsteps, false)]
        [InlineData(false, SoundSourceClass.Explosion, false)]
        public void CE2629_ACivilian_HearsHisOwnSidesBlast_ASoldierDoesNot(bool civilian, SoundSourceClass cls, bool heard)
        {
            using var w = World(house: false);
            var at = new Vector3(20f, 0f, 0f);
            var bomber = Man(w, at, ForceId.Neutral);
            SoundEmissionRing.Of(w).Append(new SoundEmission { Source = bomber.PackedValue, Force = (byte)ForceId.Neutral,
                Kind = (byte)SoundKind.Detonation, Class = (byte)cls, At = at, Carry = 60f });
            Assert.Equal(heard ? 1 : 0, Solve(w, Vector3.Zero, side: ForceId.Neutral, civilian: civilian));
            Assert.Equal(!heard, AcousticPerception.HisOwnSide((byte)ForceId.Neutral, (byte)ForceId.Neutral, (byte)cls, animal: false, civilian: civilian));
        }

        /// <summary>⭐⭐ <c>CE-4871</c> — what a calm animal SAYS: its routine CALL (a moo — a quiet footsteps-class sound) is no contact to a man;
        /// its ALARM and a dog's BARK still are (a dog wakes a sentry, AN-5). 📌 farm-under-fire: the calls of the herd, the hens, the pigs and the
        /// birds were the five anonymous contacts the M1 took for a first threat.</summary>
        [Theory]
        [InlineData(UtteranceKind.AnimalCall,  false)]
        [InlineData(UtteranceKind.AnimalAlarm, true)]
        [InlineData(UtteranceKind.Bark,        true)]
        public void CE4871_ACalmAnimalsCall_IsNoContact_ItsAlarmAndABarkAre(UtteranceKind kind, bool heard)
        {
            using var w = World(house: false);
            if (!w.IsComponentTypeRegistered<Fdp.Toolkit.Animals.AnimalState>()) w.RegisterComponent<Fdp.Toolkit.Animals.AnimalState>();
            var cow = Man(w, new Vector3(30f, 0f, 0f), ForceId.Neutral);
            w.AddComponent(cow, new Fdp.Toolkit.Animals.AnimalState());
            w.AddComponent(cow, new Utterance { Kind = kind, Until = (SimInstant)5.0 });
            Assert.Equal(heard ? 1 : 0, Solve(w, Vector3.Zero, cow));
        }

        /// <summary>⭐ <c>CE-4871</c> — an ALARM tells a man nothing when HE frightened the animal (its <c>Fear.FrightFrom</c> within
        /// <see cref="AcousticPerception.FrightCauseMetres"/> of him); frightened by something 100 m off, the same alarm is heard (the sentry, AN-5).
        /// 📌 farm-under-fire: the M1 drove up to the herd and a cow's alarm 9 m away stopped its drive as a "first threat".</summary>
        [Theory]
        [InlineData(5f,   false, (byte)0)]   // he frightened it
        [InlineData(100f, true,  (byte)0)]   // something else did
        [InlineData(20f,  false, (byte)0)]   // a HEARD fright 20 m off: the animal's estimate scatters — still his (30 m reach)
        [InlineData(20f,  true,  (byte)1)]   // a SEEN fright 20 m off: not him (15 m reach)
        public void CE4871_AnAlarmHeCausedHimself_IsNoContact_OneCausedElsewhereIs(float frightFromX, bool heard, byte seen)
        {
            using var w = World(house: false);
            if (!w.IsComponentTypeRegistered<Fdp.Toolkit.Animals.AnimalState>()) w.RegisterComponent<Fdp.Toolkit.Animals.AnimalState>();
            if (!w.IsComponentTypeRegistered<Fdp.Toolkit.Creatures.Fear>()) w.RegisterComponent<Fdp.Toolkit.Creatures.Fear>();
            var cow = Man(w, new Vector3(9f, 0f, 0f), ForceId.Neutral);
            w.AddComponent(cow, new Fdp.Toolkit.Animals.AnimalState { FearBand = 3 });
            w.AddComponent(cow, new Fdp.Toolkit.Creatures.Fear { Value = 0.9f, HasFrightFrom = 1, Seen = seen, FrightFrom = new WorldPoint(frightFromX, 0f, 0f) });
            w.AddComponent(cow, new Utterance { Kind = UtteranceKind.AnimalAlarm, Until = (SimInstant)5.0 });
            Assert.Equal(heard ? 1 : 0, Solve(w, Vector3.Zero, cow));
        }

        /// <summary>⭐ <c>CE-4871</c> — an alarm frightened by a man of HIS SIDE is no news to him (his side's fire); by an enemy there, it is.
        /// 📌 farm-under-fire: the friendly Rifleman's shots re-frightened the herd at 40 s and its alarms stopped the M1 a second time.</summary>
        [Theory]
        [InlineData(ForceId.Friend,  false)]
        [InlineData(ForceId.Hostile, true)]
        public void CE4871_AnAlarmHisSideCaused_IsNoContact_OneAnEnemyCausedIs(ForceId causer, bool heard)
        {
            using var w = World(house: false);
            if (!w.IsComponentTypeRegistered<Fdp.Toolkit.Animals.AnimalState>()) w.RegisterComponent<Fdp.Toolkit.Animals.AnimalState>();
            if (!w.IsComponentTypeRegistered<Fdp.Toolkit.Creatures.Fear>()) w.RegisterComponent<Fdp.Toolkit.Creatures.Fear>();
            Man(w, new Vector3(90f, 40f, 0f), causer);   // the one who fired, 50 m from the listener
            var cow = Man(w, new Vector3(30f, 0f, 0f), ForceId.Neutral);
            w.AddComponent(cow, new Fdp.Toolkit.Animals.AnimalState { FearBand = 3 });
            w.AddComponent(cow, new Fdp.Toolkit.Creatures.Fear { Value = 0.9f, HasFrightFrom = 1, FrightFrom = new WorldPoint(92f, 40f, 0f) });
            w.AddComponent(cow, new Utterance { Kind = UtteranceKind.AnimalAlarm, Until = (SimInstant)5.0 });
            Assert.Equal(heard ? 1 : 0, Solve(w, Vector3.Zero, cow));
        }

        /// <summary>⭐ <c>CE-4871</c> — a FRIGHTENED animal's movement is news (a herd stampeding, a flock lifting off betrays what frightened it —
        /// 📌 ua-animal-flock-flush, the patrol's warning of the ambush), unless the listener frightened it himself.</summary>
        [Theory]
        [InlineData(100f, true)]    // frightened by something else: heard
        [InlineData(5f,   false)]   // frightened by him: no news
        public void CE4871_AFrightenedAnimalsSteps_AreNews_UnlessHeFrightenedIt(float frightFromX, bool heard)
        {
            using var w = World(house: false);
            if (!w.IsComponentTypeRegistered<Fdp.Toolkit.Animals.AnimalState>()) w.RegisterComponent<Fdp.Toolkit.Animals.AnimalState>();
            if (!w.IsComponentTypeRegistered<Fdp.Toolkit.Creatures.Fear>()) w.RegisterComponent<Fdp.Toolkit.Creatures.Fear>();
            var cow = Man(w, new Vector3(20f, 0f, 0f), ForceId.Neutral);
            w.AddComponent(cow, new AcousticEmitter { CurrentMovingRange = 25f, MovingClass = (byte)SoundSourceClass.Footsteps });
            w.AddComponent(cow, new Fdp.Toolkit.Animals.AnimalState { FearBand = 3 });
            w.AddComponent(cow, new Fdp.Toolkit.Creatures.Fear { Value = 0.9f, HasFrightFrom = 1, FrightFrom = new WorldPoint(frightFromX, 0f, 0f) });
            Assert.Equal(heard ? 1 : 0, Solve(w, Vector3.Zero, cow));
        }

        // ⭐ CE-2583 — bt-range's house-2f at the origin: two ground rooms (west x < 5, east x > 5) joined by the hall door, one upper room, the
        //   stair from the EAST room up (📐 measured by this rail; AQ106_StepsUpstairs_ComeDownTheStair hears it at (9, 2)); every door shut
        //   (the 6th sense ignores door state)
        private static EntityRepository House2f()
        {
            var folder = System.IO.Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "bt-range");
            string json = "{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[-50,-50,50,50],\"groundZ\":0},\"features\":[" +
                          "{\"type\":\"Feature\",\"properties\":{\"kind\":\"building\",\"template\":\"house-2f\",\"label\":\"H\",\"baseZ\":0," +
                          "\"rotation\":0},\"geometry\":{\"type\":\"Point\",\"coordinates\":[0,0]}}]}";
            var w = World(house: false);
            w.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            w.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(json, "h", Fdp.Toolkit.Terrain.TerrainAssets.ForFolder(folder)));
            return w;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2583</c> (the "6th sense", Sensing §8.8b) — a SILENT enemy (no emitter, no shot) COMING INTO a man's room, or a room one WALKABLE
        /// portal away — through a shut door, up the stair — is heard CLEARLY: ONE answer at his true position, the smallest radius, not flagged
        /// "heard through". ⛔ Two portals away, outdoors, standing still, or walking about inside the set (not coming in): nothing — the man already
        /// there is alerted, the one walking in is not (🔒 user: "it was never meant for attackers"). ✅ Red-proof: <c>RoomAlert.Near</c> true only
        /// for the same room ⇒ the door and stair rows red; the look-back dropped (<c>Alerts</c> = <c>Near</c>) ⇒ the walking-about row red.
        /// </summary>
        [Theory]
        [InlineData(8f, 4f, 0f, 8.5f, 4f, 0f, -1.5f, 0f, true)]    // the east room: he comes in from outside
        [InlineData(8f, 4f, 0f, 2.5f, 6f, 0f, 1.5f, 0f, true)]     // east ear; he comes into the west room: the hall door (shut) between
        [InlineData(7f, 6f, 3f, 8.5f, 4f, 0f, -1.5f, 0f, true)]    // upstairs; he comes into the east room at the stair's foot
        [InlineData(7f, 6f, 3f, 2.5f, 6f, 0f, 1.5f, 0f, false)]    // upstairs; he comes into the west room: stair + door, two portals
        [InlineData(8f, 4f, 0f, 12f, 4f, 0f, -1.5f, 0f, false)]    // outdoors, walking up to the east window
        [InlineData(8f, 4f, 0f, 8.5f, 4f, 0f, 0f, 0f, false)]      // standing in the room: no longer news
        [InlineData(8f, 4f, 0f, 8.5f, 5f, 0f, 0f, 0.5f, false)]    // walking about inside the room: not coming in
        public void CE2583_AnEnemyComingIntoHisRoom_OrOnePortalAway_IsHeardClearly_AtHisTruePosition(float ex, float ey, float ez, float sx, float sy,
                                                                                               float sz, float vx, float vy, bool clear)
        {
            using var w = House2f();
            if (!w.IsComponentTypeRegistered<SimVelocity>()) w.RegisterComponent<SimVelocity>();
            var at = new Vector3(sx, sy, sz);
            var enemy = Man(w, at, ForceId.Hostile);   // silent: no emitter, nothing in the ring
            w.AddComponent(enemy, new SimVelocity { Linear = new Vector3(vx, vy, 0f) });
            var unit = Man(w, new Vector3(ex, ey, ez), ForceId.Friend);
            var s = w.CreateEntity();
            var entry = new SensorEntryDto { Acoustic = new AcousticSensorDto { Range = 100f } };
            w.SetManagedComponent(s, new SensorCapability { Default = entry, Current = entry });
            w.SetSingleton(new GlobalTime { TotalTime = 0.1 });
            var grid = SpatialHashGrid.Create(100, 100, 5f, 1000, Allocator.Persistent);
            try
            {
                grid.Add(enemy, new Vector2(sx, sy));
                var sensor = new EqsSensor { ContextSlot0 = unit };
                Span<EqsResult> c = stackalloc EqsResult[8];
                int n = new AcousticSensorGenerator(grid).Generate(s, ref sensor, w, c);
                Assert.Equal(clear ? 1 : 0, n);
                if (!clear) return;
                Assert.Equal(at, new Vector3(c[0].PositionX, c[0].PositionY, c[0].PositionZ));
                Assert.Equal(AcousticPerception.MinRadius, c[0].Score);
                Assert.True((c[0].Flags & AcousticPerception.ViaMask) == 0, "heard clearly: never flagged as heard through an opening");
                Assert.True(c[0].EntityId <= 0, "anonymous: never the source");
            }
            finally { grid.Dispose(); }
        }

        /// <summary>⭐ <c>CE-2583</c> — a man in the wall's band (room quads lie 0.4 m inside the walls; RESUME §2) is still in his room, and
        /// a listener OUTDOORS has no room: the rule is off. ✅ Red-proof: <c>RoomAlert.Margin</c> 0 ⇒ the first row red.</summary>
        [Theory]
        [InlineData(9.75f, 4f, 0f, true)]    // at the east wall's inner face
        [InlineData(-3f, 4f, 0f, false)]     // outdoors
        public void CE2583_TheWallsBand_IsHisRoom_OutdoorsHasNone(float x, float y, float z, bool active)
        {
            using var w = House2f();
            var terrain = w.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>();
            var alert = RoomAlert.At(terrain, new Vector3(x, y, z));
            Assert.Equal(active, alert.Active);
            if (active) Assert.True(alert.Near(new Vector3(8f, 4f, 0f)), "the same room");
        }

        /// <summary>⭐ AQ105 D — the shouted kinds: everything but talk, and nothing when silent.</summary>
        [Fact]
        public void AQ105D_EveryKindButTalk_IsShouted()
        {
            foreach (UtteranceKind k in Enum.GetValues(typeof(UtteranceKind)))
                Assert.Equal(k is not (UtteranceKind.UtterNone or UtteranceKind.Talk), Utterances.IsShouted(k));
        }
    }
}
