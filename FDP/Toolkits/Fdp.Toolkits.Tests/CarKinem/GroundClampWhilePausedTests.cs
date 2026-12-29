using System.Numerics;
using CarKinem.Core;
using Fdp.Core;
using global::CarKinem.Systems;
using Xunit;

namespace Fdp.Toolkit.Tests.CarKinemRails
{
    /// <summary>
    /// ⭐ CE-1480 G4 — the paused ground clamp reads first and takes the write reference only when the height differs: a body already on the surface
    /// stamps no <see cref="SimTransform"/> chunk (it used to, every paused frame, which kept every change gate downstream — map culling, the
    /// recorder, the view copy — permanently "changed"); a body off the surface is still put back on it.
    /// </summary>
    public sealed class GroundClampWhilePausedTests
    {
        [Fact]
        public void ABodyOnTheSurface_StampsNoChunk_AndABodyOffItIsClamped()
        {
            using var w = new EntityRepository();
            w.RegisterComponent<SimTransform>(); w.RegisterComponent<SimVelocity>(); w.RegisterComponent<VehicleState>();
            w.RegisterComponent<VehicleParams>(); w.RegisterComponent<NavState>();
            w.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            w.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(
                "{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[-100,-100,600,100],\"groundZ\":0},\"features\":[]}"));

            Entity Body(float z)
            {
                var e = w.CreateEntity();
                w.AddComponent(e, new SimTransform { Position = new Vector3(10, 10, z), Rotation = Quaternion.Identity });
                w.AddComponent(e, new SimVelocity()); w.AddComponent(e, new VehicleState());
                w.AddComponent(e, new VehicleParams()); w.AddComponent(e, new NavState());
                w.SetAuthority<SimTransform>(e, true);
                return e;
            }
            var onGround = Body(0f);
            var system = new GroundClampWhilePausedSystem();

            w.Tick(); system.Execute(w, 0f);
            uint v = w.GlobalVersion;
            for (int i = 0; i < 5; i++) { w.Tick(); system.Execute(w, 0f); }
            Assert.False(w.HasComponentChanged(typeof(SimTransform), v), "a body already on the surface must not stamp its chunk");

            var floating = Body(5f);
            w.Tick(); system.Execute(w, 0f);
            Assert.Equal(0f, w.GetComponentRO<SimTransform>(floating).Position.Z);
            Assert.Equal(0f, w.GetComponentRO<SimTransform>(onGround).Position.Z);
        }

        /// <summary>⭐ <c>CE-6707</c> — a man out of his depth stays on the water's surface in a paused world; a vehicle there still goes to the bed.
        /// 🔴 Red-proof: <c>SwimmersSurface</c> not applied ⇒ the man lies on the bed.</summary>
        [Fact]
        public void CE6707_APersonOutOfHisDepth_StaysOnTheSurface_WhilePaused()
        {
            using var w = new EntityRepository();
            w.RegisterComponent<SimTransform>(); w.RegisterComponent<SimVelocity>(); w.RegisterComponent<VehicleState>();
            w.RegisterComponent<VehicleParams>(); w.RegisterComponent<NavState>();
            w.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            w.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(
                "{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[-100,-100,100,100],\"groundZ\":-15},\"features\":["
                + "{\"type\":\"Feature\",\"properties\":{\"kind\":\"surface\",\"surface\":\"water\",\"water\":\"sea\",\"level\":0,\"label\":\"sea\"},"
                + "\"geometry\":{\"type\":\"Polygon\",\"coordinates\":[[[-90,-90],[90,-90],[90,90],[-90,90],[-90,-90]]]}}]}", "sea"));

            Entity Body(VehicleClass c)
            {
                var e = w.CreateEntity();
                w.AddComponent(e, new SimTransform { Position = new Vector3(10, 10, 0f), Rotation = Quaternion.Identity });
                w.AddComponent(e, new SimVelocity()); w.AddComponent(e, new VehicleState());
                w.AddComponent(e, new VehicleParams { Class = c }); w.AddComponent(e, new NavState());
                w.SetAuthority<SimTransform>(e, true);
                return e;
            }
            var man = Body(VehicleClass.Pedestrian);
            var car = Body(VehicleClass.PersonalCar);
            var system = new GroundClampWhilePausedSystem();
            w.Tick(); system.Execute(w, 0f);
            Assert.Equal(0f, w.GetComponentRO<SimTransform>(man).Position.Z);
            Assert.Equal(-15f, w.GetComponentRO<SimTransform>(car).Position.Z);
        }

        /// <summary>
        /// ⭐ <c>CE-3702</c> — while the world's terrain is SETTLING (the predicate answers true) a body below the surface is NOT moved on a paused frame (a man authored in a room that is not baked yet keeps his z); with it false the clamp lands him
        /// as ever (CE-3293 S5). 🔴 Red-proof: the predicate not consulted ⇒ he is lifted to the ground.
        /// </summary>
        [Fact]
        public void CE3702_WhileTheTerrainSettles_ABodyUnderTheGroundIsNotLifted_Afterwards_ItLands()
        {
            using var w = new EntityRepository();
            w.RegisterComponent<SimTransform>(); w.RegisterComponent<SimVelocity>(); w.RegisterComponent<VehicleState>();
            w.RegisterComponent<VehicleParams>(); w.RegisterComponent<NavState>();
            w.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            w.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(
                "{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[-100,-100,600,100],\"groundZ\":2},\"features\":[]}"));
            var e = w.CreateEntity();
            w.AddComponent(e, new SimTransform { Position = new Vector3(10, 10, -1.5f), Rotation = Quaternion.Identity });
            w.AddComponent(e, new SimVelocity()); w.AddComponent(e, new VehicleState());
            w.AddComponent(e, new VehicleParams()); w.AddComponent(e, new NavState());
            w.SetAuthority<SimTransform>(e, true);
            bool settling = true;
            var system = new GroundClampWhilePausedSystem(_ => settling);
            w.Tick(); system.Execute(w, 0f);
            Assert.Equal(-1.5f, w.GetComponentRO<SimTransform>(e).Position.Z);   // settling: untouched
            settling = false;
            w.Tick(); system.Execute(w, 0f);
            Assert.Equal(2f, w.GetComponentRO<SimTransform>(e).Position.Z);       // settled: the clamp as ever
        }
    }
}
