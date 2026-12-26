using System;
using System.Numerics;
using Fbt;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Navigation;
using Hrot.AI.Behaviors.Brains;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-13149</c> (📄 docs/designs/naval/DESIGN_Fighting_Aboard.md §7, §11e I) — how <c>BoatDuel</c> steers: the angle it keeps the enemy off its bow at each range, breaking off, working round a boat
    /// whose gun cannot fire astern, and that it always has a leg to run. The fight itself is <c>gb-duel</c> / <c>gb-duel-vs-rhib</c>.
    /// </summary>
    public class BoatDuelTests
    {
        private readonly EntityRepository _w = new();
        private BoatDuelBehavior.BoatDuelParams _p;
        private BoatDuelBehavior.BoatDuelState _s;
        private double _now = 1;

        public BoatDuelTests()
        {
            SimHostComponentRegistry.RegisterAll(_w);
            CognitiveComponentRegistry.RegisterAll(_w);
            _p = new() { NearM = BoatDuelBehavior.DefaultNearM, FarM = BoatDuelBehavior.DefaultFarM };
        }

        private Entity Boat(Vector2 at, float yawDeg, float health = 1f, float speed = 8f)
        {
            var b = _w.CreateEntity();
            var q = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yawDeg * MathF.PI / 180f);
            _w.AddComponent(b, new SimTransform { Position = new Vector3(at, 0f), Rotation = q });
            _w.AddComponent(b, new SimVelocity { Linear = Vector3.Transform(Vector3.UnitX, q) * speed });
            _w.AddComponent(b, new Health { Current = health * 700f, Max = 700f });
            _w.AddComponent(b, new LocomotionChannel());
            return b;
        }

        private NodeStatus Step(Entity me, double seconds = 2)
        {
            _now += seconds;
            _w.SetSimulationTime((float)_now);
            return BoatDuelBehavior.Run(ref _p, ref _s, me, _w);
        }

        /// <summary>The ordered leg's course against the bearing to the enemy, in degrees (0 = straight at him, 180 = straight away).</summary>
        private unsafe float OffHim(Entity me, Entity him)
        {
            ref readonly var ch = ref _w.GetComponentRO<LocomotionChannel>(me);
            Assert.Equal(NavigationConstants.ActionIdMoveTo, ch.ActiveAction);
            MoveToParams m; fixed (byte* src = ch.Params) m = *(MoveToParams*)src;
            Assert.True(m.Speed > 1f, "never told to stop");
            var a = _w.GetComponent<SimTransform>(me).Position.AsVector3; var b = _w.GetComponent<SimTransform>(him).Position.AsVector3;
            var leg = Vector2.Normalize(new Vector2(m.Destination.X - a.X, m.Destination.Y - a.Y)); var to = Vector2.Normalize(new Vector2(b.X - a.X, b.Y - a.Y));
            return MathF.Acos(Math.Clamp(Vector2.Dot(leg, to), -1f, 1f)) * 180f / MathF.PI;
        }

        /// <summary>Far off it closes at an angle (never straight at him), in the band he is on the beam, too close it opens the range, badly hurt it turns away — and once clear it is done.
        /// 🔴 Red-proofs: the band test dropped ⇒ the close row; <c>BreakOffHealth</c> never read ⇒ the last rows.</summary>
        [Theory]
        [InlineData(1400f, 1f, 40f, 85f)]
        [InlineData(750f, 1f, 55f, 125f)]
        [InlineData(300f, 1f, 90f, 140f)]
        [InlineData(700f, 0.3f, 140f, 180f)]
        public void CE13149_TheCourse_KeepsTheEnemyOffTheBow_ByRangeAndHealth(float range, float health, float min, float max)
        {
            var me = Boat(Vector2.Zero, 60f, health);
            var him = Boat(new Vector2(range, 0f), 180f);
            _p.Target = him;
            for (int i = 0; i < 40; i++)   // 80 s: across several jinks
            {
                Assert.Equal(NodeStatus.Running, Step(me));
                Assert.InRange(OffHim(me, him), min - 0.5f, max + 0.5f);
            }
        }

        [Fact]
        public void CE13149_BrokenOffAndClear_OrTheEnemyGone_IsDone()
        {
            var me = Boat(Vector2.Zero, 0f, health: 0.3f);
            var him = Boat(new Vector2(BoatDuelBehavior.ClearOfHimM + 50f, 0f), 180f);
            _p.Target = him;
            Assert.Equal(NodeStatus.Success, Step(me));

            _s = default;
            var fit = Boat(Vector2.Zero, 0f);
            var near = Boat(new Vector2(700f, 0f), 180f);
            _p.Target = near;
            Assert.Equal(NodeStatus.Running, Step(fit));
            _w.SetComponent(near, new Health { Current = 0f, Max = 700f });
            Assert.Equal(NodeStatus.Success, Step(fit));
        }

        /// <summary>⭐ The jink — over 3 minutes at one range the ordered course is not one course. 🔴 Red-proof: <c>JinkDeg</c> never set.</summary>
        [Fact]
        public void CE13149_ItJinks()
        {
            var me = Boat(Vector2.Zero, 60f);
            var him = Boat(new Vector2(750f, 0f), 180f);
            _p.Target = him;
            float lo = 999f, hi = 0f;
            for (int i = 0; i < 90; i++) { Step(me); float o = OffHim(me, him); lo = MathF.Min(lo, o); hi = MathF.Max(hi, o); }
            Assert.True(hi - lo > 15f, $"the enemy was kept {lo:F0}..{hi:F0} degrees off all the time");
        }

        /// <summary>⭐ An RHIB's bow gun does not bear astern: from ahead of its beam the boat passes it at full speed; once on its quarter it stays behind (follows him). A boat with a stern gun is not fought so.
        /// 🔴 Red-proof: <c>BlindAstern</c> answering false.</summary>
        [Fact]
        public void CE13149_ABoatWithNoGunAstern_IsWorkedRoundTo()
        {
            var him = Boat(new Vector2(700f, 0f), 180f);   // heading at me: I am dead ahead of him
            var stations = new CarrierStations { StationMask = 1 << 1 };
            stations.Seats[1] = new StationSeat { HasArc = 1, TraverseMin = (Angle)(-120f * MathF.PI / 180f), TraverseMax = (Angle)(120f * MathF.PI / 180f), ElevationMin = (Angle)(-1f), ElevationMax = (Angle)1f };
            _w.AddComponent(him, stations);
            Assert.True(BoatDuelBehavior.BlindAstern(_w, him));
            stations.StationMask |= 1 << 2; stations.Seats[2] = new StationSeat { HasArc = 1, TraverseMin = (Angle)(30f * MathF.PI / 180f), TraverseMax = (Angle)(330f * MathF.PI / 180f), ElevationMin = (Angle)(-1f), ElevationMax = (Angle)1f };
            var both = Boat(new Vector2(700f, 0f), 180f);
            _w.AddComponent(both, stations);
            Assert.False(BoatDuelBehavior.BlindAstern(_w, both));

            var astern = Boat(new Vector2(1400f, 60f), 180f);   // already behind him, 700 m: he runs away from me — I follow
            _p.Target = him;
            for (int i = 0; i < 60; i++) { Step(astern); Assert.InRange(OffHim(astern, him), 0f, BoatDuelBehavior.BeamDeg + BoatDuelBehavior.JinkMaxDeg); }   // never farther abaft the beam than a jink puts him

            // dead ahead of him, inside his arc: across his bow and round at full speed, never holding there
            _s = default;
            var ahead = Boat(Vector2.Zero, 90f);
            for (int i = 0; i < 20; i++) { Step(ahead); Assert.InRange(OffHim(ahead, him), BoatDuelBehavior.ClosingDeg - 1f, 101f); }
        }
    /// <summary>⭐⭐ <c>CE-16023</c> — ⛔ <b>BLOCKED ON BOTH SIDES MUST NOT BECOME A LIMIT CYCLE.</b> When the helm refuses the water that way
    /// (<c>LocomotionChannel.Status == Failure</c>: the shore, the edge of the map), the duel used to flip <c>ws.Side</c>, which swings the course by
    /// 2 × off — into water that is also refused — and flip back, every tick. 📐 Measured in <c>gb-duel-vs-rhib</c>: <c>spd 0.00</c>,
    /// <c>travelled 0.0</c>, course alternating 1.99 ↔ 3.81 from t 190 s to the end, breaking R1 (*"never stopped 10 s … fit to move"*).
    /// ⭐ The fix steers STRAIGHT AT HIM — he floats and we float, so that line is navigable by construction, and this behaviour's header
    /// promises *"It never stops"*. 🔴 Red-proof: drop the <c>if (blocked) course = bearing;</c> line ⇒ the ordered course keeps the ±off
    /// offset and this goes red on the first assert.</summary>
    [Fact]
    public void CE16023_WhenTheHelmRefusesTheWater_ItSteersStraightAtHim_AndNeverStops()
    {
        var me = Boat(new Vector2(0f, 0f), 0f);
        var him = Boat(new Vector2(390f, 0f), 180f);
        _p.Target = him;

        Step(me);                                    // a normal look: it closes at an angle, never straight at him
        Assert.True(OffHim(me, him) > 10f, "unblocked, the duel keeps him off the bow");

        // the helm now refuses every leg it is given — the shore, or the edge of the map
        for (int i = 0; i < 6; i++)
        {
            _w.GetComponentRW<LocomotionChannel>(me).Status = NodeStatus.Failure;
            Step(me);
            // ⭐ every blocked look must order a course STRAIGHT at him, not an alternating ±off
            Assert.True(OffHim(me, him) < 1f, $"blocked look {i}: ordered {OffHim(me, him):0.0}° off him — it is oscillating, not closing");
        }

        // ⭐ and it is never told to stop: OffHim already asserts Speed > 1, so the boat keeps way on throughout
    }

    private void SeaOf(string ring) => _w.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(
        "{\"type\":\"FeatureCollection\",\"features\":[{\"type\":\"Feature\",\"properties\":{\"kind\":\"surface\",\"surface\":\"water\",\"water\":\"sea\",\"level\":3,\"label\":\"sea\"},"
        + "\"geometry\":{\"type\":\"Polygon\",\"coordinates\":[[" + ring + "]]}}]}"));

    private Vector2 LegEnd(Entity me)
    {
        ref readonly var ch = ref _w.GetComponentRO<LocomotionChannel>(me);
        unsafe { MoveToParams m; fixed (byte* src = ch.Params) m = *(MoveToParams*)src; return new Vector2(m.Destination.X, m.Destination.Y); }
    }

    /// <summary>⭐⭐ <c>CE-3882</c> (zones' gb-duel handoff; R-3130 realism) — a boat that has BROKEN OFF and finds the water ahead refused runs along the shore,
    /// ⛔ never back at him: 📐 <c>gb-duel</c>'s Red, broken off with its engine whole, met refused water and was sent straight at Blue. Here the sea is a strip
    /// along the shore south of him: the way straight away (west, onto the land) is refused, so the course must open the range along the strip, at most 90° off
    /// him, its leg in the water. 🔴 Red-proof: <c>Escape(…)</c> replaced by CE-16023's <c>bearing</c> ⇒ 0° off him.</summary>
    [Fact]
    public void CE3882_BrokenOffAndBlocked_ItRunsAlongTheShore_NeverBackAtHim()
    {
        SeaOf("[-2000,-60],[2000,-60],[2000,60],[-2000,60],[-2000,-60]");     // a 120 m strip along x; land north and south
        var me = Boat(new Vector2(0f, 0f), 180f, health: 0.3f);             // badly hurt: below BreakOffHealth
        var him = Boat(new Vector2(600f, 0f), 180f);
        _p.Target = him;
        Step(me);
        for (int i = 0; i < 4; i++)
        {
            _w.GetComponentRW<LocomotionChannel>(me).Status = NodeStatus.Failure;   // the helm refuses the leg it had
            Step(me);
            float off = OffHim(me, him);
            Assert.True(off >= BoatDuelBehavior.BeamDeg - 1f, $"blocked look {i}: {off:0}° off him — it turned back toward the gun that hurt it");
            var end = LegEnd(me);
            Assert.True(Fdp.Toolkit.Motion.NavalMotionModel.Floats(_w.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>(), end.X, end.Y, 1f), $"blocked look {i}: its leg ends ashore at {end}");
        }
    }

    /// <summary>⭐ <c>CE-3882</c> keeps CE-16023's promise: a broken-off boat whose ONLY water is toward him still steers at him rather than lie stopped; and a
    /// boat still FIGHTING keeps CE-16023 as it was. 🔴 Red-proof: the final <c>return bearing</c> in <c>Escape</c> → a course away ⇒ a leg ashore.</summary>
    [Fact]
    public void CE3882_WhenTheOnlyWaterIsTowardHim_ItStillMoves_AndAFightingBoatIsAsBefore()
    {
        SeaOf("[-20,-20],[700,-20],[700,20],[-20,20],[-20,-20]");            // a channel that leads only to him
        var me = Boat(new Vector2(0f, 0f), 0f, health: 0.3f);
        var him = Boat(new Vector2(600f, 0f), 180f);
        _p.Target = him;
        Step(me);
        _w.GetComponentRW<LocomotionChannel>(me).Status = NodeStatus.Failure;
        Step(me);
        Assert.True(OffHim(me, him) < 1f, "no water but toward him: CE-16023's line, never stopped");

        _s = default;
        var fighter = Boat(new Vector2(0f, 0f), 0f);
        Step(fighter);
        _w.GetComponentRW<LocomotionChannel>(fighter).Status = NodeStatus.Failure;
        Step(fighter);
        Assert.True(OffHim(fighter, him) < 1f, "a fighting boat blocked: CE-16023 as before");
    }

    }
}
