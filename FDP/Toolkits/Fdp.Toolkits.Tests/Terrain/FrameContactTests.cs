using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using CarKinem.Core;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Combat.Events;
using Fdp.Toolkit.Orchestration;
using Fdp.Toolkit.Replication.Components;
using Xunit;

namespace Fdp.Toolkit.Terrain.Tests
{
    /// <summary>⭐ CE-3610 — a stand-in for the traffic lane's <c>TrafficCar</c> marker (this suite never registers the real one): an entity carrying it is a SUMO car.</summary>
    [ComponentId(GlobalComponentIds.TrafficCar)]
    public struct TestSumoCar { public uint VehicleIndex; }

    /// <summary>
    /// ⭐⭐ <c>CE-3610</c> (C6; 📄 docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.10a) — what a moving building does to what stands in its way, run by the carry.
    /// The frame is <c>assets/buildings/frame-platform</c> (a 10 × 6 m deck, its box x 0…10, y 0…6 from its origin), its deck 1 m over flat 0 m ground (a hull beside a quay); it is moved by hand between two carry ticks.
    /// </summary>
    public sealed class FrameContactTests : IDisposable
    {
        private const float Dt = 0.1f;
        /// <summary>The deck stands 1 m over the ground (a hull beside a quay): a man on the ground is UNDER its floor, in its solid — never on it.</summary>
        private const float DeckZ = 1.0f;
        private readonly EntityRepository _w = new();
        private readonly CarrySystem _carry = new();
        private readonly Entity _frame;

        public FrameContactTests()
        {
            _w.RegisterComponent<SimTransform>();
            _w.RegisterComponent<SimVelocity>();
            _w.RegisterComponent<FramedBuilding>();
            _w.RegisterComponent<Aboard>();
            _w.RegisterComponent<NetworkIdentity>();
            _w.RegisterComponent<VehicleParams>();
            _w.RegisterComponent<IsEmbarkedTag>();
            _w.RegisterComponent<Health>();
            _w.RegisterComponent<TestSumoCar>();
            _w.RegisterComponent<Hrot.MuscleCharacter.Animation.Components.StanceStatus>();
            _w.RegisterEvent<DamageAssessedEvent>();
            _w.SetSingletonManaged(TerrainWorldParser.Parse("""{"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-500,-500,500,500],"groundZ":0},"features":[]}""", "c6",
                TerrainAssets.ForFolder(Path.Combine(ContentLayout.TerrainAssets(ContentLayout.TryFindSourceTree()!), "bt-range"))));
            _frame = _w.CreateEntity();
            _w.AddComponent(_frame, new FramedBuilding { Template = new FixedString32("frame-platform") });
            _w.AddComponent(_frame, new SimTransform { Position = new Vector3(0f, 0f, DeckZ), Rotation = Quaternion.Identity });
            _w.AddComponent(_frame, new NetworkIdentity { Value = 900 });
            _w.AddComponent(_frame, new Health { Current = 1000f, Max = 1000f });
        }

        public void Dispose() => _w.Dispose();

        private readonly List<DamageAssessedEvent> _hits = new();

        private void Tick()
        {
            _carry.Execute(_w, Dt);
            _w.Bus.SwapBuffers();
            foreach (var e in _w.Bus.Read<DamageAssessedEvent>()) _hits.Add(e);
        }

        private void MoveFrameTo(float x) => _w.SetComponent(_frame, new SimTransform { Position = new Vector3(x, 0f, DeckZ), Rotation = Quaternion.Identity });

        private float FrameX => _w.GetComponentRO<SimTransform>(_frame).Position.X;

        private Entity Jeep(Vector3 at, float length = 4.5f, float width = 1.9f)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _w.AddComponent(e, new VehicleParams { Class = VehicleClass.PersonalCar, Length = length, Width = width });
            _w.AddComponent(e, new Health { Current = 300f, Max = 300f });
            return e;
        }

        private Entity Man(Vector3 at)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _w.AddComponent(e, new VehicleParams { Class = VehicleClass.Pedestrian });
            _w.AddComponent(e, new Health { Current = 100f, Max = 100f });
            return e;
        }

        private Vector3 At(Entity e) => _w.GetComponentRO<SimTransform>(e).Position.AsVector3;

        /// <summary>
        /// ⭐ ① (user <c>2026-12-23</c>: "the moving building should stop. And damage the vehicle") — the frame moved INTO a jeep's hull (its TKB size: 4.5 × 1.9 m) is put back where it
        /// stood (it stops), the jeep is NOT moved, and both take impact damage once. A move that does not reach it is kept. 🔴 Red-proof: the hold skipped ⇒ the frame stays in the jeep.
        /// </summary>
        [Fact]
        public void CE3610_AFrameMovingIntoAVehicle_StopsWhereItStood_AndBothAreHurt()
        {
            var jeep = Jeep(new Vector3(12.5f, 3f, 0f));   // its hull x 10.25 … 14.75
            Tick();                                       // the poses remembered
            MoveFrameTo(0.2f);                            // box to 10.2: not yet
            Tick();
            Assert.Equal(0.2f, FrameX, 3);
            Assert.Empty(_hits);
            MoveFrameTo(1.2f);                            // box to 11.2: into the jeep
            Tick();
            Assert.Equal(0.2f, FrameX, 3);               // put back
            Assert.Equal(new Vector3(12.5f, 3f, 0f), At(jeep));   // ⛔ never moved
            Assert.Contains(_hits, h => h.HitEntity == jeep && h.TotalDamage > 0f && h.Source == _frame);
            Assert.Equal(1, _carry.Contacts.Stops);
        }

        /// <summary>
        /// ⭐ ① — the hull is the TKB's: a short vehicle (1 m long at x 12.5: its hull 12 … 13) is not met by a box that reaches 11.2, so the frame moves on. And a SUMO car is not an HROT
        /// body: the frame passes through it. 🔴 Red-proof: a fixed hull size (the 4.5 m default) ⇒ the short one stops it; the SUMO check removed ⇒ the SUMO car stops it.
        /// </summary>
        [Fact]
        public void CE3610_TheHullIsTheTkbs_AndASumoCarIsNoHrotBody()
        {
            Jeep(new Vector3(12.5f, 3f, 0f), length: 1.0f, width: 1.0f);
            var sumo = Jeep(new Vector3(2.5f, 9.5f, 0f));   // north of the deck, in its way when it moves north
            _w.AddComponent(sumo, new TestSumoCar { VehicleIndex = 7 });
            Tick();
            MoveFrameTo(1.2f);
            Tick();
            Assert.Equal(1.2f, FrameX, 3);
            _w.SetComponent(_frame, new SimTransform { Position = new Vector3(1.2f, 5f, DeckZ), Rotation = Quaternion.Identity });   // the deck over the SUMO car
            Tick();
            Assert.Equal(5f, _w.GetComponentRO<SimTransform>(_frame).Position.Y, 3);
            Assert.Equal(0, _carry.Contacts.Stops);
        }

        /// <summary>
        /// ⭐ ② — a man the frame drifts into (0.3 m inside its edge) is put OUTSIDE it, never into it, and unhurt. 🔴 Red-proof: no push ⇒ he stays inside the deck's box.
        /// </summary>
        [Fact]
        public void CE3610_AManItDriftsInto_IsPutOutside_Unhurt()
        {
            var man = Man(new Vector3(11.0f, 3f, 0f));
            Tick();
            MoveFrameTo(1.0f);   // box to 11.0 (+ his 0.3 m): he is inside by 0.3 m
            Tick();
            Assert.True(At(man).X >= 11.3f, $"outside the box, on the far side from it: {At(man)}");
            Assert.DoesNotContain(_hits, h => h.HitEntity == man);
            Assert.Equal(1, _carry.Contacts.Pushed);
        }

        /// <summary>
        /// ⭐ ② (user: "Implement also the crash. By killing the guy") — a man with no room to get clear (the frame swept 2.8 m over him: further than 1 m to any edge) is CRUSHED: a lethal
        /// blow, the frame its source, raised once. 🔴 Red-proof: the push allowed any distance ⇒ he is thrown out, not crushed.
        /// </summary>
        [Fact]
        public void CE3610_AManWithNoRoom_IsCrushed()
        {
            var man = Man(new Vector3(10.5f, 3f, 0f));
            Tick();
            MoveFrameTo(3.0f);   // box 3 … 13: 2.8 m to its nearest edge
            Tick();
            Tick();
            var hit = Assert.Single(_hits, h => h.HitEntity == man);
            Assert.True(hit.TotalDamage >= 100f, "killed");
            Assert.Equal(_frame, hit.Source);
            Assert.Equal(1, _carry.Contacts.Crushed);
        }

        /// <summary>⭐⭐ CE-2606 — a man ALREADY inside the frame's box when it first runs (no passenger list, no embark tag: 📐 the C-130's paratroopers on the run's first
        /// tick, before the load boarded them — all nine were crushed at t 0) is not run over: only a NEW contact counts, the frame moving INTO him. 🔴 Red-proof: the
        /// new-contact check dropped ⇒ he is crushed.</summary>
        [Fact]
        public void CE2606_AManAlreadyInsideTheFrame_IsNotCrushed_OnlyAFrameMovingIntoHimCounts()
        {
            var man = Man(new Vector3(5f, 3f, 0f));   // inside the box from the start (it spans 0 … 10)
            Tick();
            Tick();
            MoveFrameTo(0.5f);                        // it moves on a little: he is still inside where it stood
            Tick();
            Assert.DoesNotContain(_hits, h => h.HitEntity == man);
            Assert.Equal(0, _carry.Contacts.Pushed + _carry.Contacts.Crushed);
        }

        /// <summary>⭐ CE-2606 — a PASSENGER of the frame (in its passenger list — a paratrooper in a C-130's hold) is never pushed or crushed, even before his embark tag is
        /// set (📐 ab-c130-heavy-drop-raid: all nine crushed at t 0, before the tag). 🔴 Red-proof: the list check dropped ⇒ he is crushed.</summary>
        [Fact]
        public void CE2606_APassengerOfTheFrame_IsNeverCrushed_EvenBeforeHisTag()
        {
            var man = Man(new Vector3(10.5f, 3f, 0f));
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.PassengerBuffer>()) _w.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
            var buffer = new Fdp.Toolkit.Behavior.Components.PassengerBuffer { Count = 1 };
            buffer.Passengers[0] = man;
            _w.AddComponent(_frame, buffer);
            Tick();
            MoveFrameTo(3.0f);   // as CE3610_AManWithNoRoom_IsCrushed: 2.8 m inside — a stander here is crushed
            Tick();
            Tick();
            Assert.DoesNotContain(_hits, h => h.HitEntity == man);
            Assert.Equal(0, _carry.Contacts.Pushed + _carry.Contacts.Crushed);
        }

        /// <summary>⭐ ② — a man RIDING the frame (Aboard) is never pushed: the carry places him — even off its floor (on a ledge 1 m over the deck, where the "standing on its floor" test
        /// cannot save him). 🔴 Red-proof: riders not excluded ⇒ he is thrown out of the box (📐 the first version stood him ON the deck and stayed green with the exclusion removed).</summary>
        [Fact]
        public void CE3610_ARider_IsNeverPushed()
        {
            var man = Man(new Vector3(5f, 3f, DeckZ + 1.0f));
            _w.AddComponent(man, new Aboard { Frame = Fdp.Toolkit.Replication.EntityRef.Of(_w, _frame), Local = new Vector3(5f, 3f, 1.0f), LocalYaw = 0f });
            Tick();
            MoveFrameTo(1.0f);
            Tick();
            Assert.Equal(6f, At(man).X, 2);   // carried with the deck, inside it
            Assert.Equal(0, _carry.Contacts.Pushed + _carry.Contacts.Crushed);
        }
    
        // ── ③ things at rest on a moving deck ─────────────────────────────────────────────────────

        private Entity Thing(Vector3 at)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            return e;
        }

        /// <summary>
        /// ⭐ ③ (the plan's "a rifle dropped on a moving deck stays on the deck") — a thing coming to rest ON the deck is marked aboard where it lies and the carry takes it along;
        /// one resting OFF the deck (on the ground beside it) is not. 🔴 Red-proof: no mark ⇒ the deck moves away and the thing stays in the air behind it.
        /// </summary>
        [Fact]
        public void CE3610_AThingResting_OnTheDeck_RidesWithIt_OneBesideItDoesNot()
        {
            var onDeck = Thing(new Vector3(5f, 3f, DeckZ));
            var beside = Thing(new Vector3(15f, 3f, 0f));
            Assert.True(RestAboard.Mark(_w, onDeck));
            Assert.False(RestAboard.Mark(_w, beside));
            Tick();
            MoveFrameTo(2.0f);
            Tick();
            Assert.Equal(7f, At(onDeck).X, 2);   // carried 2 m with the deck
            Assert.Equal(15f, At(beside).X, 2);
        }

        /// <summary>
        /// ⭐ ③ — a load SET DOWN on the deck (Embarkation.Leave — the one place anything carried is set down: a dropped load, a placed charge) rides with it; picked up again (embarked),
        /// its seat carries it and the deck's mark goes. 🔴 Red-proof: Leave without the mark ⇒ the load stays where it was set down as the deck moves.
        /// <summary>
        /// ⭐⭐⭐ <c>CE-13365</c> (user, `2026-12-30`: <i>"agreed, the crossing owns his position"</i>) — a man MID-CROSSING is not put anywhere by
        /// <see cref="Fdp.Toolkit.Behavior.Embarkation.Leave"/>: the `LinkTraversal` is carrying him (over the rail into the water), so Leave declines
        /// the MOVE while still doing its real work — the aboard tag goes.
        /// 🔴 Red-proof: without the crossing guard, Leave teleports him to the point it was handed and the crossing fights it.
        /// 📐 The defect it completes: a man who went over the rail kept `IsEmbarkedTag` 16 m out in the water, because nothing unseated him.
        /// </summary>
        [Fact]
        public void CE13365_AManMidCrossing_IsNotMovedByLeave_ButStillStopsBeingAboard()
        {
            var man = Thing(new Vector3(0f, 0f, 0f));
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>()) _w.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Navigation.LinkTraversal>()) _w.RegisterComponent<Fdp.Toolkit.Navigation.LinkTraversal>();
            _w.AddComponent(man, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag());
            var was = At(man);
            // the crossing that owns him: over the side, into the water
            _w.AddComponent(man, new Fdp.Toolkit.Navigation.LinkTraversal
            {
                Kind = Fdp.Toolkit.Navigation.TraversalKind.OverSide,
                From = was,
                To = was + new Vector3(0f, 6f, -2f),
            });

            Fdp.Toolkit.Behavior.Embarkation.Leave(_w, man, new Vector3(40f, 20f, DeckZ));   // a stand-at point far away

            Assert.Equal(was.X, At(man).X, 2);   // ⭐ the crossing owns his position: Leave did NOT move him
            Assert.Equal(was.Y, At(man).Y, 2);
            Assert.False(_w.HasComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(man), "⭐ and it still did its job: he is no longer tagged aboard");
        }

        /// </summary>
        [Fact]
        public void CE3610_ALoadSetDownOnTheDeck_RidesWithIt()
        {
            var load = Thing(new Vector3(0f, 0f, 0f));
            Fdp.Toolkit.Behavior.Embarkation.Leave(_w, load, new Vector3(4f, 2f, DeckZ));
            Assert.True(_w.HasComponent<Aboard>(load), "marked aboard where it was set down");
            Tick();
            MoveFrameTo(1.5f);
            Tick();
            Assert.Equal(5.5f, At(load).X, 2);
        }
    
        // ── CE-5078…5080 vehicle against vehicle ────────────────────────────────────────────────

        private static readonly Fdp.Core.DISEntityType DozerDis = new() { Kind = 1, Domain = 1, Country = 225, Category = 3, Subcategory = 22 };

        /// <summary>
        /// ⭐ CE-5079 / CE-5080 (DESIGN_Vehicle_Collisions §1, R-5072) — THE RULE, from the mover's contact-breach.json row: a tank (or IFV) drives over a WHEELED vehicle of at
        /// most 3.5 t; a bulldozer pushes a vehicle of at most 25 t; everything else stops. 🔴 Red-proof: the crush column ignored ⇒ the tank stops at the pickup.
        /// </summary>
        [Fact]
        public void CE5079_TheRule_TankCrushesALightCar_DozerPushes_TheRestStop()
        {
            var t = ContactBreachTable.Shared;
            Assert.Equal(FrameContacts.VehicleContact.Crush, FrameContacts.Decide(t, true, 41000f, default, false, otherWheeled: true, otherKg: 2100f));   // T-72 → pickup
            Assert.Equal(FrameContacts.VehicleContact.Crush, FrameContacts.Decide(t, true, 27000f, default, false, otherWheeled: true, otherKg: 2400f));   // Bradley → HMMWV
            Assert.Equal(FrameContacts.VehicleContact.Stop, FrameContacts.Decide(t, true, 41000f, default, false, otherWheeled: true, otherKg: 8000f));    // a lorry is too heavy
            Assert.Equal(FrameContacts.VehicleContact.Stop, FrameContacts.Decide(t, true, 41000f, default, false, otherWheeled: false, otherKg: 2000f));   // only a WHEELED one is flattened
            Assert.Equal(FrameContacts.VehicleContact.Push, FrameContacts.Decide(t, true, 49000f, DozerDis, false, otherWheeled: true, otherKg: 2100f));   // D9 → pickup
            Assert.Equal(FrameContacts.VehicleContact.Stop, FrameContacts.Decide(t, true, 49000f, DozerDis, false, otherWheeled: false, otherKg: 41000f)); // D9 → T-72
            Assert.Equal(FrameContacts.VehicleContact.Stop, FrameContacts.Decide(t, false, 2100f, default, true, otherWheeled: true, otherKg: 2400f));     // a ramming pickup
            Assert.Equal(FrameContacts.VehicleContact.Stop, FrameContacts.Decide(t, true, 41000f, default, false, otherWheeled: true, otherKg: 0f));       // mass unknown: never crushed
        }

        /// <summary>
        /// ⭐ <c>CE-3917</c> (behaviors' note: two T-72s touching lost 82 % of their health) — an ARMOURED hull keeps 1 / (1 + armour / 100 mm) of a contact's harm, by the
        /// face it was struck on: driven nose-first into an equal unarmoured hull, a 500 mm front loses a SIXTH of what the other loses. 🔴 Red-proof: the armour share removed
        /// from the hit ⇒ both lose the same.
        /// </summary>
        [Fact]
        public void CE3917_AnArmouredHull_KeepsOnlyItsArmoursShareOfAContactsHarm()
        {
            Assert.Equal(1f, FrameContacts.ArmourShare(0f));
            Assert.Equal(1f / 6f, FrameContacts.ArmourShare(500f), 4);
            _w.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var tank = new Fdp.Interfaces.TkbTemplate("armoured hull", 9711);
            tank.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.CombatPlatformDefDto { ArmorFront = 500f, ArmorSide = 80f, ArmorRear = 40f });
            db.Register(tank);
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            var a = Jeep(new Vector3(30f, 40f, 0f));   // faces +x: its FRONT meets b
            _w.AddComponent(a, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)9711 });
            var b = Jeep(new Vector3(36f, 40f, 0f));
            Tick();
            _w.SetComponent(a, new SimTransform { Position = new Vector3(32.5f, 40f, 0f), Rotation = Quaternion.Identity });   // into it
            Tick();
            float onA = _hits.Single(h => h.HitEntity == a).TotalDamage, onB = _hits.Single(h => h.HitEntity == b).TotalDamage;
            Assert.True(onB > 0f);
            Assert.Equal(onB / 6f, onA, 3);
        }

        /// <summary>
        /// ⭐ CE-5078 (VC-1) — a car driven INTO another HROT car is put back where it stood (it stops; its speed zeroed), both are hurt ONCE, the other is not moved; a car that
        /// already overlapped one (spawned so) is never frozen by it. 🔴 Red-proof: no put-back ⇒ the car ends inside the other.
        /// </summary>
        [Fact]
        public void CE5078_ACarDrivenIntoAnother_StopsWhereItStood_BothHurt()
        {
            var a = Jeep(new Vector3(30f, 20f, 0f));
            var b = Jeep(new Vector3(36f, 20f, 0f));
            Tick();
            _w.SetComponent(a, new SimTransform { Position = new Vector3(31f, 20f, 0f), Rotation = Quaternion.Identity });   // 31 + 2.25 < 36 − 2.25: clear
            Tick();
            Assert.Equal(31f, At(a).X, 3);
            _w.SetComponent(a, new SimTransform { Position = new Vector3(32.5f, 20f, 0f), Rotation = Quaternion.Identity });  // into it
            Tick();
            Assert.Equal(31f, At(a).X, 3);   // put back
            Assert.Equal(36f, At(b).X, 3);   // never moved
            Assert.Single(_hits, h => h.HitEntity == a && h.Source == b);
            Assert.Single(_hits, h => h.HitEntity == b && h.Source == a);
            Assert.Equal(1, _carry.Contacts.VehicleStops);
            // ⭐ CE-19052 — two equal hulls with no stated mass are hurt EQUALLY. 🔴 Red-proof: the mover weighed as a frame (20 t against 1.5 t) ⇒ the one it hit loses 13 times more
            Assert.Equal(_hits.Single(h => h.HitEntity == a).TotalDamage, _hits.Single(h => h.HitEntity == b).TotalDamage, 3);

            // ⭐ a car SUMO drives (NavState in Traffic mode) is SUMO's: driven into another, it is never put back (va-dozer-breach-wall)
            var sumo = Jeep(new Vector3(30f, 30f, 0f));
            var parked = Jeep(new Vector3(36f, 30f, 0f));
            _w.RegisterComponent<global::CarKinem.Core.NavState>();
            _w.AddComponent(sumo, new global::CarKinem.Core.NavState { Mode = global::CarKinem.Core.KinematicsMode.Traffic });
            Assert.True(FrameContacts.SumoDrives(_w, sumo), "SUMO drives it");
            Tick();
            _w.SetComponent(sumo, new SimTransform { Position = new Vector3(32.5f, 30f, 0f), Rotation = Quaternion.Identity });
            Tick();
            Assert.Equal(32.5f, At(sumo).X, 3);

            var c = Jeep(new Vector3(50f, 20f, 0f));
            var d = Jeep(new Vector3(52f, 20f, 0f));   // spawned overlapping
            Tick();
            _w.SetComponent(c, new SimTransform { Position = new Vector3(49f, 20f, 0f), Rotation = Quaternion.Identity });
            Tick();
            Assert.Equal(49f, At(c).X, 3);   // free to drive out of it
        }

        /// <summary>
        /// ⭐⭐ <c>CE-18118</c> — a car SUMO drove away and gave back beside another is never put back to where it stood BEFORE the traffic: it stays where it is, nobody is hurt; from the
        /// next tick on it is an ordinary car again. 🔴 Red-proof: the old pose believed ⇒ it jumps 400 m and both are destroyed.
        /// </summary>
        [Fact]
        public void CE18118_ACarGivenBackByTheTraffic_IsNeverPutBackToWhereItEnteredIt()
        {
            _w.RegisterComponent<global::CarKinem.Core.NavState>();
            var car = Jeep(new Vector3(30f, 20f, 0f));
            _w.AddComponent(car, new global::CarKinem.Core.NavState());
            var parked = Jeep(new Vector3(430f, 20f, 0f));
            Tick();                                                                     // it stands at 30, remembered
            _w.SetComponent(car, new global::CarKinem.Core.NavState { Mode = global::CarKinem.Core.KinematicsMode.Traffic });
            _w.SetComponent(car, new SimTransform { Position = new Vector3(429f, 20f, 0f), Rotation = Quaternion.Identity });   // SUMO drove it there: into the parked one
            Tick();
            _w.SetComponent(car, new global::CarKinem.Core.NavState());                 // called in: ours again
            Tick();
            Assert.Equal(429f, At(car).X, 3);
            Assert.Empty(_hits);
            _w.SetComponent(car, new SimTransform { Position = new Vector3(428f, 20f, 0f), Rotation = Quaternion.Identity });   // free to drive out of it
            Tick();
            Assert.Equal(428f, At(car).X, 3);
            _w.SetComponent(car, new SimTransform { Position = new Vector3(420f, 20f, 0f), Rotation = Quaternion.Identity });
            Tick();
            _w.SetComponent(car, new SimTransform { Position = new Vector3(426.5f, 20f, 0f), Rotation = Quaternion.Identity });  // and stopped when it drives into it again
            Tick();
            Assert.Equal(420f, At(car).X, 3);
        }

        /// <summary>⭐ <c>CE-19052</c> — a boat weighs the water it displaces (length × beam × draught × the block coefficient): no boat type states a mass. Anything without a hull: 0 (its default).
        /// 🔴 Red-proof: the draught left out ⇒ 10 t.</summary>
        [Fact]
        public void CE19052_ABoatWeighsTheWaterItDisplaces()
        {
            _w.RegisterComponent<TkbIdentity>();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var rhib = new Fdp.Interfaces.TkbTemplate("TestRhib", 7131);
            rhib.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.HullParamsDto { DraughtM = 0.4f });
            rhib.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.BodyGeometryDto { Length = 7.87f, Width = 2.68f });
            db.Register(rhib);
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            var boat = Jeep(new Vector3(30f, 20f, 0f));
            _w.AddComponent(boat, new TkbIdentity { TkbType = new TkbTypeId(7131) });
            Assert.Equal(4218f, FrameContacts.DisplacementKg(_w, boat), 0);
            Assert.Equal(0f, FrameContacts.DisplacementKg(_w, Jeep(new Vector3(60f, 20f, 0f))));
        }
    }
}
