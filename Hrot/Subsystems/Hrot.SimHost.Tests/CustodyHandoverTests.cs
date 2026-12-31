using System.Numerics;
using Fbt;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Civilians;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Replication.Components;
using Hrot.AI.Behaviors.Brains;
using Hrot.Map.Common;
using Hrot.Map.Definitions.Behavior;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>⭐⭐ <c>CE-13375</c> (D5) — the hand-over at a police station, the hospital admission's shape.</summary>
    public sealed class CustodyHandoverTests
    {
        private const long PoliceStationType = 9111, FireStationType = 9112, ManType = 9102, CarType = 9113;

        private static EntityRepository World()
        {
            var w = new EntityRepository();
            HrotSharedComponentRegistry.RegisterAll(w);
            Hrot.CGF.CgfComponentRegistry.RegisterAll(w);
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            foreach (var (type, service) in new[] { (PoliceStationType, Fdp.Toolkit.Tkb.Domain.EmergencyService.Police), (FireStationType, Fdp.Toolkit.Tkb.Domain.EmergencyService.Fire) })
            {
                var t = new Fdp.Interfaces.TkbTemplate("station " + type, type);
                t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.StationDto { Service = service });
                db.Register(t);
            }
            db.Register(new Fdp.Interfaces.TkbTemplate("test man", ManType));
            db.Register(new Fdp.Interfaces.TkbTemplate("test car", CarType));
            w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            return w;
        }

        private static Entity At(EntityRepository w, long type, float x)
        {
            var e = w.CreateEntity();
            w.AddComponent(e, new SimTransform { Position = new Vector3(x, 0f, 0f), Rotation = Quaternion.Identity });
            w.AddComponent(e, new TkbIdentity { TkbType = (TkbTypeId)type });
            return e;
        }

        private static (Entity Car, Entity Officer, Entity Prisoner) Arrest(EntityRepository w, float x)
        {
            var car = At(w, CarType, x);
            var officer = At(w, ManType, x);
            var prisoner = At(w, ManType, x);
            w.AddComponent(prisoner, new Custody { Restrained = 1 });
            var buffer = new PassengerBuffer { Count = 2 };
            buffer.Passengers[0] = officer;
            buffer.Passengers[1] = prisoner;
            w.AddComponent(car, buffer);
            return (car, officer, prisoner);
        }

        private static int Taken(EntityRepository w, Entity station)
            => w.HasComponent<DroneStock>(station) ? DroneStocks.CountOf(w.GetComponentRO<DroneStock>(station), CustodyHandover.HeldKey) : 0;

        private static void DriveHome(EntityRepository w, Entity car)
        {
            w.AddComponent(car, new LocomotionChannel());
            w.AddComponent(car, new BehaviorState { ActiveBehaviorHash = BehaviorHash.FromName(BehaviorNames.EmergencyRun), Origin = BehaviorOrigin.Operator });
            var p = new EmergencyRunBehavior.EmergencyRunParams { Home = w.GetComponentRO<SimTransform>(car).Position.AsVector3, Speed = 12f, CalledIn = 1 };
            var s = new EmergencyRunBehavior.EmergencyRunState { Leg = (byte)EmergencyRunBehavior.Leg.Home };
            EmergencyRunBehavior.Tick(ref p, ref s, car, w);
        }

        /// <summary>⭐ Home at the police station: the man in custody leaves the scene and is tallied; the officer stays aboard. 🔴 Red-proofs: the Home leg not calling the
        /// hand-over; <c>InCustody</c> dropped from the loop ⇒ the officer goes too.</summary>
        [Fact]
        public void CE13375_HomeAtAPoliceStation_TheManInCustodyIsHandedOver_TheCrewIsNot()
        {
            var w = World();
            var station = At(w, PoliceStationType, 100f);
            var (car, officer, prisoner) = Arrest(w, 105f);
            DriveHome(w, car);
            Assert.False(w.IsAlive(prisoner));
            Assert.True(w.IsAlive(officer));
            Assert.Equal(1, w.GetComponentRO<PassengerBuffer>(car).Count);
            Assert.Equal(1, Taken(w, station));
        }

        /// <summary>⭐ No police station near (a fire station is none): nobody leaves the car. 🔴 Red-proof: the service test dropped.</summary>
        [Fact]
        public void CE13375_WithNoPoliceStation_NobodyIsHandedOver()
        {
            var w = World();
            var fire = At(w, FireStationType, 100f);
            var far = At(w, PoliceStationType, 200f);
            var (car, _, prisoner) = Arrest(w, 105f);
            DriveHome(w, car);
            Assert.True(w.IsAlive(prisoner));
            Assert.Equal(2, w.GetComponentRO<PassengerBuffer>(car).Count);
            Assert.Equal((0, 0), (Taken(w, fire), Taken(w, far)));
        }
    }
}
