using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Perception.Signatures;
using Hrot.AI.Behaviors.Brains;
using Hrot.Map.Common;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>⭐ <c>CE-2615</c> (📄 docs/designs/weapons/DESIGN_Water_Jets_And_Firefighting.md §6.6) — the fire engine's stand-off: <see cref="FirefightBehavior.StandOff"/>.</summary>
    public sealed class FirefightTests
    {
        /// <summary>
        /// ⭐ The engine stops 25 m short of the house on the line it comes from, as a 2-D point (z 0, sent on-surface); already nearer, it stops where it is.
        /// 📌 Measured on ff-crew-puts-out-house: the engine's own z (7.9 m on a slope) as the stand's height made the move unreachable and the engine never left.
        /// 🔒 Red-proof: the stand keeps the engine's z ⇒ the "2-D point" row fails.
        /// </summary>
        [Fact]
        public void CE2615_TheEngineStopsShortOfTheHouse_OnItsLine_AsA2DPoint()
        {
            var house = new Vector3(304f, 304f, 0f);
            var stand = FirefightBehavior.StandOff(new Vector3(304f, 385f, 7.9f), house, 25f);
            Assert.Equal(304f, stand.X, 3);
            Assert.Equal(329f, stand.Y, 3);
            Assert.Equal(0f, stand.Z);   // the 2-D point — never the engine's own height
            var near = new Vector3(310f, 315f, 2f);
            Assert.Equal(near, FirefightBehavior.StandOff(near, house, 25f));   // already within the stand-off: it stops where it is
            var diag = FirefightBehavior.StandOff(new Vector3(404f, 404f, 0f), house, 25f);
            Assert.Equal(25f, Vector2.Distance(new Vector2(diag.X, diag.Y), new Vector2(house.X, house.Y)), 3);
        }

        /// <summary>
        /// ⭐ <c>CE-18115</c> (R-4459) — the stand is clear of the EDGE of every fire of the house, on the line the engine comes by: a big room pushes it back by its radius, a second burning
        /// room on the near side pushes it further, one far off counts for nothing; no fire ⇒ the plain stand-off. 🔴 Red-proofs: the spot's radius dropped · only the first spot kept.
        /// </summary>
        [Fact]
        public void CE18115_TheEngineStandsClearOfTheEdgeOfEveryFireOfTheHouse()
        {
            using var w = FireWorld(out var house);   // (100, 100)
            var from = new Vector3(300f, 100f, 0f);
            float Back() => FirefightBehavior.ClearOfFires(w, 100.0, from, house, 25f, 15f);
            Assert.Equal(15f, Back(), 3);                                        // nothing burns

            void Fire(float x, float y, float radius)
            {
                var e = w.CreateEntity();
                w.AddComponent(e, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
                var f = new FireState();
                f.TryAdd(new FireSpot(x, y, 1f, radius, (SimInstant)90.0, 300f, 1f), 90.0);
                w.AddComponent(e, f);
            }
            Fire(100f, 100f, 14f);                                               // the market hall: half of its 24 x 16 m diagonal
            Assert.Equal(29f, Back(), 2);
            Fire(200f, 100f, 14f);                                               // another house, 100 m on
            Assert.Equal(29f, Back(), 2);
            Fire(112f, 104f, 5f);                                                // the next room, on the engine's side
            float back = Back();
            Assert.True(back > 30f, $"{back}");
            var stand = FirefightBehavior.StandOff(from, house, back);
            Assert.Equal(20f, Vector2.Distance(new Vector2(stand.X, stand.Y), new Vector2(112f, 104f)), 2);   // 5 m room + 15 m
        }

        /// <summary>
        /// ⭐ <c>CE-18115</c> ② — a driving engine stops the moment it is 15 m off the edge of a fire of the house, wherever its road brought it, and not before. 📌 ir-incident-fire: it missed its
        /// point, drove on along the burning wall and round again. 🔴 Red-proof: the check dropped ⇒ it is still driving 6 m from the fire.
        /// </summary>
        [Theory]
        [InlineData(135f, 1)]    // 21 m off the edge: drives on
        [InlineData(120f, 2)]    // 6 m off: stops, the crew gets out
        public void CE18115_ADrivingEngine_StopsAtTheFiresEdge(float x, int stage)
        {
            using var w = FireWorld(out var house);
            var holder = w.CreateEntity();
            w.AddComponent(holder, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            var f = new FireState();   // the behaviour reads world.SimulationTime (0 here)
            f.TryAdd(new FireSpot(100f, 100f, 1f, 14f, (SimInstant)0.0, 300f, 1f), 0.0);
            w.AddComponent(holder, f);
            var engine = w.CreateEntity();
            w.AddComponent(engine, new SimTransform { Position = new Vector3(x, 100f, 0f), Rotation = Quaternion.Identity });
            w.AddComponent(engine, new Fdp.Toolkit.Behavior.Components.LocomotionChannel { ActiveAction = 1, Status = Fbt.NodeStatus.Running });
            var p = new FirefightParams { Target = house, StandOffMetres = 15f, SearchMetres = 25f, Seconds = 900f };
            var s = new FirefightState { Started = 1, StartedAt = (SimInstant)0.0, Stage = 1 };
            FirefightBehavior.Run(ref p, ref s, engine, w);
            Assert.Equal(stage, s.Stage);
        }

        /// <summary>
        /// ⭐ <c>CE-18115</c> ③ — the monitor follows its fire: the first room out, the running order is given anew at the next room. 📌 ir-fire-response: it played on the first fire it
        /// picked for good. 🔴 Red-proof: the re-lay dropped ⇒ the order still holds the first room's point.
        /// </summary>
        [Fact]
        public void CE18115_TheMonitor_GoesOnToTheNextFire()
        {
            using var w = FireWorld(out var house);
            var holder = w.CreateEntity();
            w.AddComponent(holder, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            var first = new FireSpot(100f, 100f, 1f, 4f, (SimInstant)0.0, 300f, 1f);
            var next = new FireSpot(100f, 115f, 1f, 4f, (SimInstant)0.0, 300f, 1f);
            var f = new FireState(); f.TryAdd(first, 0.0); f.TryAdd(next, 0.0);
            w.AddComponent(holder, f);
            var engine = w.CreateEntity();
            w.AddComponent(engine, new SimTransform { Position = new Vector3(120f, 98f, 0f), Rotation = Quaternion.Identity });
            w.AddComponent(engine, new Fdp.Toolkit.Behavior.Components.WeaponChannel());
            var p = new FirefightParams { Target = house, StandOffMetres = 15f, SearchMetres = 25f, Seconds = 900f };
            var s = new FirefightState { Started = 1, StartedAt = (SimInstant)0.0, Stage = 3 };
            FirefightBehavior.Run(ref p, ref s, engine, w);
            Assert.True(OrderedPoint(w, engine).Y < 105f, "it begins with the nearest room");
            var left = new FireState(); left.TryAdd(next, 0.0);
            w.SetComponent(holder, left);
            FirefightBehavior.Run(ref p, ref s, engine, w);
            Assert.True(OrderedPoint(w, engine).Y > 108f, "and goes on to the one still burning");
        }

        private static unsafe Vector3 OrderedPoint(EntityRepository w, Entity e)
        {
            ref var ch = ref w.GetComponentRW<Fdp.Toolkit.Behavior.Components.WeaponChannel>(e);
            return (Vector3)System.Runtime.CompilerServices.Unsafe.As<byte, Fdp.Toolkit.Combat.Executors.FireAtPointParams>(ref ch.Params[0]).Point;
        }

        // ───────────────────────── CE-13331 FR-4 — the water order ─────────────────────────

        /// <summary>⭐ <c>CE-13364</c> — within its stand-off of the house the engine stops, though its move still runs. 🔴 Red-proof (compiles): the stop dropped ⇒ the first row
        /// stays on the drive (📐 <c>ir-incident-fire</c>: it circled for its point and ended beside the burning room).</summary>
        [Theory]
        [InlineData(16f, true)]
        [InlineData(30f, false)]
        public void CE13364_WithinItsStandOff_TheEngineStops(float metresOff, bool there)
        {
            var w = FireWorld(out var house);
            var e = w.CreateEntity();
            w.AddComponent(e, new SimTransform { Position = house + new Vector3(metresOff, 0, 0), Rotation = Quaternion.Identity });
            w.AddComponent(e, new Fdp.Toolkit.Behavior.Components.LocomotionChannel
                { ActiveAction = Fdp.Toolkit.Navigation.NavigationConstants.ActionIdMoveTo, Status = Fbt.NodeStatus.Running });
            var p = new FirefightParams { Target = house, StandOffMetres = 15f, SearchMetres = 25f, Seconds = 900f };
            var s = new FirefightState { Started = 1, Stage = 1, StartedAt = (SimInstant)99.0, Since = (SimInstant)99.0 };
            FirefightBehavior.Run(ref p, ref s, e, w);
            Assert.Equal(there ? 2 : 1, s.Stage);
            Assert.Equal(there, w.GetComponentRO<Fdp.Toolkit.Behavior.Components.LocomotionChannel>(e).ActiveAction == 0);
        }

        private static EntityRepository FireWorld(out Vector3 house)
        {
            var w = new EntityRepository();
            HrotSharedComponentRegistry.RegisterAll(w);
            Hrot.CGF.CgfComponentRegistry.RegisterAll(w);
            w.SetSingletonUnmanaged(new GlobalTime { TotalTime = 100.0, DeltaTime = 0.1f, TimeScale = 1f });
            house = new Vector3(100f, 100f, 0f);
            return w;
        }

        private static void Burning(EntityRepository w, params Vector3[] spots)
        {
            // ⚠ MEASURED: a FireState's spots are in the HOLDER's FRAME (FireZones.Centre), so the holder sits at the ORIGIN and the
            //   spots carry world coordinates. A first draft put the holder AT the first spot, which doubled every position and put
            //   them outside the house radius — PriorityFire then found no fire at all and the rails went red for the wrong reason.
            var e = w.CreateEntity();
            w.AddComponent(e, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            var fire = new FireState();
            foreach (var s in spots) fire.TryAdd(new FireSpot(s.X, s.Y, s.Z, 3f, (SimInstant)90.0, 300f, 1f), 90.0);
            w.AddComponent(e, fire);
        }

        private static Entity Man(EntityRepository w, Vector3 at, int hp)
        {
            var e = w.CreateEntity();
            w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            w.AddComponent(e, new Health { Current = hp, Max = 100 });
            // ⚠ InjuryState is DERIVED: Health against the type's InjuryThresholds, and WITHOUT thresholds a man is Ok until dead.
            //   A first draft staged the casualty with Health alone — he read Ok, so rank ② picked the same spot and the row proved nothing.
            w.AddComponent(e, new InjuryThresholds { WoundedBelow = 0.6f, IncapacitatedBelow = 0.3f });
            return e;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13331</c> <c>FR-4</c> (§16b) — 🔒 *"water first on the room nearest a casualty, then a room on a spread path toward people, then the
        /// rest."* ⭐ The rule lives in the ROOM PICK, so every firefighter follows it whoever ordered him, and the engine's monitor with them.
        /// 🔴 Red-proof: `PriorityFire` returning `NearestFire`'s answer ⇒ the casualty row and the people row both go red.
        /// </summary>
        [Fact]
        public void CE13331_TheWaterGoesFirstOnTheRoomNearestACasualty()
        {
            var w = FireWorld(out var house);
            var nearMan = new Vector3(95f, 100f, 0f);      // the spot a man stands beside
            var farFromAll = new Vector3(105f, 100f, 0f);  // the spot NEAREST the firefighter
            Burning(w, nearMan, farFromAll);
            var from = new Vector3(108f, 100f, 0f);        // he stands by the far spot — ⛔ the old rule would pick it
            Man(w, new Vector3(106f, 100f, 0f), hp: 100); // ⭐ a HALE person by the FAR spot: rank ② alone would choose THAT, so only rank ① can move the water

            // ⛔ nobody about: the old rule stands — the nearest spot to him
            Assert.True(ExtinguishBehavior.PriorityFire(w, 100.0, house, 25f, from, out var noFolk));
            Assert.Equal(farFromAll.X, noFolk.X, 1);

            // ⭐ a CASUALTY by the other spot ⇒ the water goes THERE, though it is further from the man
            var hurt = Man(w, new Vector3(94f, 100f, 0f), hp: 5);
            // ⛔⛔ THE GUARD THAT STOPS THIS ROW BEING VACUOUS: InjuryState is DERIVED from Health against the type's InjuryThresholds, and
            //   "an entity without thresholds is Ok until dead". If this man read as Ok he would be an ordinary PERSON, rank ② would pick the
            //   SAME spot, and the assertion below would pass whether or not the casualty rule works at all.
            Assert.True(Injury.StateOf(w, hurt) is InjuryState.Incapacitated or InjuryState.Wounded,
                $"the staged man must really be a casualty, else this row cannot tell rank ① from rank ② — he reads {Injury.StateOf(w, hurt)}");
            Assert.True(ExtinguishBehavior.PriorityFire(w, 100.0, house, 25f, from, out var withCasualty));
            Assert.Equal(nearMan.X, withCasualty.X, 1);
        }

        /// <summary>⭐ <c>FR-4</c> rank ② — with no casualty, the water still goes toward PEOPLE rather than to the firefighter's own feet.</summary>
        [Fact]
        public void CE13331_WithNoCasualty_TheWaterGoesTowardPeople()
        {
            var w = FireWorld(out var house);
            var byPeople = new Vector3(95f, 100f, 0f);
            var byHim = new Vector3(105f, 100f, 0f);
            Burning(w, byPeople, byHim);
            Man(w, new Vector3(93f, 100f, 0f), hp: 100);   // a hale person, not a casualty
            Assert.True(ExtinguishBehavior.PriorityFire(w, 100.0, house, 25f, new Vector3(108f, 100f, 0f), out var fire));
            Assert.Equal(byPeople.X, fire.X, 1);
        }

        /// <summary>⛔ A fire outside the house's radius is not this house's fire, whoever stands near it.</summary>
        [Fact]
        public void CE13331_AFireBeyondTheHouseRadius_IsNotPicked()
        {
            var w = FireWorld(out var house);
            Burning(w, new Vector3(400f, 400f, 0f));
            Man(w, new Vector3(399f, 400f, 0f), hp: 5);
            Assert.False(ExtinguishBehavior.PriorityFire(w, 100.0, house, 25f, new Vector3(100f, 100f, 0f), out _));
        }


        /// <summary>
        /// ⭐⭐ <c>CE-13350</c> (R-4460) — THE MONITOR PLAYS ON THE OUTSIDE OF THE BURNING ROOM, the face nearest the engine, never the centre deep
        /// inside it. 🔒 The user: <i>"Our goal is to show the rescue services in action and actually extinguishing the fire of the house."</i>
        /// <para>⭐ It still douses: <c>FireDousing.ExteriorShare</c> gives outside water half strength instead of blocking it (the pair of changes is
        /// the row — ⛔ aiming here WITHOUT that would have doused nothing).</para>
        /// 🔴 Red-proof (compiles): <c>OutsideFace</c> returning the centre ⇒ the aim point sits on the fire ⇒ both rows red.
        /// </summary>
        [Fact]
        public void CE13350_TheMonitor_PlaysOnTheRoomsOutsideFace_NearestTheEngine()
        {
            var fire = new System.Numerics.Vector4(100f, 100f, 1f, 4f);     // a burning room, radius 4
            var engine = new System.Numerics.Vector3(120f, 100f, 0f);       // 20 m east of it

            var aim = FirefightBehavior.OutsideFace(in fire, engine);

            // ⭐ it is ON the room's edge, not at its centre
            float fromCentre = System.Numerics.Vector2.Distance(new(aim.X, aim.Y), new(fire.X, fire.Y));
            Assert.Equal(fire.W, fromCentre, 2);
            // ⭐⭐ and on the side the ENGINE is on — the near face, so the stream visibly hits the house
            Assert.True(aim.X > fire.X, "the aim point faces the engine");
            Assert.True(System.Numerics.Vector2.Distance(new(aim.X, aim.Y), new(engine.X, engine.Y))
                      < System.Numerics.Vector2.Distance(new(fire.X, fire.Y), new(engine.X, engine.Y)),
                        "the near face is closer to the engine than the centre is");
            // ⚠ the engine standing ON the spot keeps the centre (no direction to step)
            Assert.Equal(new System.Numerics.Vector3(fire.X, fire.Y, fire.Z), FirefightBehavior.OutsideFace(in fire, new(fire.X, fire.Y, fire.Z)));
        }

    }
}
