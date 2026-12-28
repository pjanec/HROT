using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Systems;
using Fdp.Toolkit.Perception.Signatures;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Terrain;
using Xunit;

namespace Fdp.Toolkit.Tests.Combat
{
    /// <summary>
    /// ⭐⭐ <c>CE-3900</c> (docs/designs/weapons/DESIGN_Flame_Weapons.md §9 W2, aero's water-jet handoff) — DOUSING: water landing on a fire cools the spots it reaches
    /// (intensity by the litres per m²), puts a spot OUT below 5 %, never shortens a spot's fuel while it burns, and is applied by ONE consumer to every holder kind —
    /// a ground record, a building record, a wreck — but only on the holder this node writes.
    /// </summary>
    public sealed class FireDouseTests
    {
        private readonly EntityRepository _w = new();
        private readonly FireDouseSystem _douse = new();

        public FireDouseTests()
        {
            _w.RegisterComponent<SimTransform>();
            _w.RegisterComponent<FireState>();
            _w.RegisterComponent<NetworkAuthority>();
            _w.RegisterEvent<FireDouseEvent>();
            At(100.0);
        }

        private void At(double t) => _w.SetSingletonUnmanaged(new GlobalTime { TotalTime = t, DeltaTime = 0.1f, TimeScale = 1f });

        private Entity Holder(Vector3 at, params FireSpot[] spots)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            var fire = new FireState();
            foreach (var s in spots) fire.TryAdd(in s, s.Since.Seconds);
            _w.AddComponent(e, fire);
            return e;
        }

        private static FireSpot Spot(float x, float y, float radius, float intensity = 1f, double since = 90.0, float seconds = 300f)
            => new(x, y, 0f, radius, (SimInstant)since, seconds, intensity);

        private void Water(float x, float y, float radius, float litres)
        {
            _w.Bus.Publish(new FireDouseEvent { X = x, Y = y, Z = 0f, Radius = radius, Litres = litres });
            _w.Bus.SwapBuffers();
            _douse.Execute(_w, 0.1f);
            _w.Bus.SwapBuffers();
        }

        /// <summary>
        /// ⭐ <c>CE-3909</c> (§9.8) — water reaches only the storey it landed on: a spot 3 m above the landing (the room upstairs) is not cooled, the one beside it is.
        /// 🔴 Red-proof: <see cref="FireDousing.Reaches(Vector3, float, in FireDouseEvent, bool)"/> without the vertical test ⇒ the upstairs spot cools too.
        /// </summary>
        [Fact]
        public void CE3909_Water_ReachesOnlyTheStoreyItLandedOn()
        {
            var below = Holder(new Vector3(0f, 0f, 0f), Spot(0f, 0f, 3f));
            var above = Holder(new Vector3(0f, 0f, 3f), Spot(0f, 0f, 3f));
            Water(0f, 0f, 1.5f, 20f);
            Assert.True(_w.GetComponentRO<FireState>(below).Get(0).Intensity < 1f);
            Assert.Equal(1f, _w.GetComponentRO<FireState>(above).Get(0).Intensity);
        }

        /// <summary>
        /// ⭐⭐ The law: a spot of radius 5 (78.5 m²) needs 2 L/m² ⇒ ~157 L to go out from intensity 1. 50 L cools it to ~0.68 and leaves its fuel (Seconds) alone; enough
        /// more puts it OUT now (its life ends this tick). 🔴 Red-proof: <c>Douse</c> also scaling Seconds by the intensity lost ⇒ the half-doused spot's seconds change.
        /// </summary>
        [Fact]
        public void CE3900_Water_CoolsASpot_ByTheLitresPerSquareMetre_AndPutsItOutBelowFivePercent_NeverShorteningItsFuel()
        {
            var s = Spot(0f, 0f, 5f);
            var cooled = FireDousing.Douse(in s, 50f, 100.0);
            Assert.Equal(1f - 50f / (FireDousing.DemandLitresPerM2 * MathF.PI * 25f), cooled.Intensity, 3);
            Assert.Equal(s.Seconds, cooled.Seconds);                   // the fuel is not burned by water
            Assert.True(cooled.IsBurning(100.0));

            var outSpot = FireDousing.Douse(in cooled, 200f, 100.0);
            Assert.False(outSpot.IsBurning(100.0));
            Assert.True(outSpot.IsOut(100.0));
            Assert.True(outSpot.Seconds > 0f, "it burned: a ground spot still leaves its scorch (Seconds > 0)");

            Assert.Equal(s, FireDousing.Douse(in s, 0f, 100.0));        // no water, no change
            var notLit = Spot(0f, 0f, 5f, since: 150.0);
            Assert.Equal(notLit, FireDousing.Douse(in notLit, 500f, 100.0));   // not burning yet: untouched
        }

        /// <summary>
        /// ⭐⭐ ONE consumer, every holder kind: a building record and a wreck (a holder with its spot in its own frame) are both cooled where the water lands; a spot the
        /// water does not reach is untouched; the water of one landing is SHARED between the two spots it reaches. 🔴 Red-proof: each reached spot taking the FULL
        /// litres ⇒ both go out from one landing that holds enough for one.
        /// </summary>
        [Fact]
        public void CE3900_OneLanding_IsSharedAmongTheSpotsItReaches_OnEveryHolderKind_AndMissesTheRest()
        {
            var building = Holder(new Vector3(100, 100, 0), Spot(2f, 0f, 5f));       // world centre (102, 100)
            var wreck = Holder(new Vector3(110, 100, 0), Spot(0f, 0f, 3f));          // world centre (110, 100)
            var far = Holder(new Vector3(300, 100, 0), Spot(0f, 0f, 5f));

            // a landing at (106, 100), radius 2, reaches both; litres enough to put out the WRECK alone (28.3 m² × 2 = 56.5 L) — shared, neither goes out
            Water(106f, 100f, 2f, 60f);
            var b = _w.GetComponentRO<FireState>(building).Get(0);
            var w = _w.GetComponentRO<FireState>(wreck).Get(0);
            Assert.True(b.IsBurning(100.0) && w.IsBurning(100.0), "the water was shared: 30 L each");
            Assert.Equal(1f - 30f / (FireDousing.DemandLitresPerM2 * MathF.PI * 25f), b.Intensity, 3);
            Assert.Equal(1f - 30f / (FireDousing.DemandLitresPerM2 * MathF.PI * 9f), w.Intensity, 3);
            Assert.Equal(1f, _w.GetComponentRO<FireState>(far).Get(0).Intensity);   // never reached

            Water(110f, 100f, 0.5f, 100f);                               // aimed at the wreck alone: out
            Assert.False(_w.GetComponentRO<FireState>(wreck).IsBurning(100.0));
            Assert.Equal(1, _douse.PutOut);
        }

        /// <summary>
        /// ⭐ The owner-local rule: a holder whose <c>dtFireState</c> another node owns (a replica) is never written here — its writer cools it on its own node.
        /// 🔴 Red-proof: <c>WritesHere</c> returning true ⇒ the replica's spot cools.
        /// </summary>
        [Fact]
        public void CE3900_AFireThisNodeDoesNotWrite_IsNeverCooledHere()
        {
            var replica = Holder(new Vector3(100, 100, 0), Spot(0f, 0f, 5f));
            _w.AddComponent(replica, new NetworkAuthority(primaryOwnerId: 1, localNodeId: 2));   // owned by node 1, this is node 2
            Water(100f, 100f, 2f, 500f);
            Assert.Equal(1f, _w.GetComponentRO<FireState>(replica).Get(0).Intensity);
        }

        /// <summary>⭐ R-2084 — a steady tick with water costs no allocation once the share buffer has grown.</summary>
        [Fact]
        public void CE3900_ASteadyTickWithWater_AllocatesNothing()
        {
            Holder(new Vector3(100, 100, 0), Spot(0f, 0f, 5f, intensity: 1f, seconds: 10_000f));
            for (int i = 0; i < 3; i++) Water(100f, 100f, 1f, 0.001f);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 10; i++) Water(100f, 100f, 1f, 0.001f);
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        }
    }
}
