using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Toolkit.Physics.BodyParts;
using Fdp.Toolkit.Terrain;
using Xunit;

namespace Fdp.Toolkits.Tests.Physics
{
    /// <summary>
    /// ⭐⭐ <c>CE-3568</c> (docs/designs/behaviours/DESIGN_Prone_Clearance.md §5) — the pure rails of <see cref="ProneClearance"/>: a man lying down at a wall is
    /// PUSHED back, TURNED along it, or BLOCKED. The footprint is the Prone box table's (the hit model's own), never a copy. Walls are 2 m high prisms from
    /// <see cref="TerrainObstacles.PrismOf"/>; the man faces +X (yaw 0) toward the wall whose near face is x = 0.
    /// </summary>
    public sealed class ProneClearanceTests
    {
        private static readonly ProneClearanceParams P = ProneClearanceParams.Default;

        /// <summary>A wall (length along its own x) centred at (cx, cy), thickness t, 2 m high, yaw 0 or π/2 for a wall running along Y.</summary>
        private static TerrainPrism Wall(float cx, float cy, float length, float t, float yaw = 0f)
            => TerrainObstacles.PrismOf(new Vector3(cx, cy, 0f), yaw, new ObstacleShape { Length = length, Width = t, Height = 2f },
                TerrainMaterialLibrary.Shared.Get("concrete", "test"));

        /// <summary>A wall whose near face (toward −X) is at x = <paramref name="faceX"/>, running along Y.</summary>
        private static TerrainPrism WallAlongY(float faceX, float t = 0.3f) => Wall(faceX + t / 2f, 0f, 20f, t, MathF.PI / 2f);

        private static TerrainWorld World(params TerrainPrism[] prisms)
            => new() { BoundsMin = new Vector2(-30, -30), BoundsMax = new Vector2(30, 30), Prisms = new List<TerrainPrism>(prisms) };

        private static ProneFit Resolve(TerrainWorld w, Vector3 at, bool aiming, bool armed = true, float yaw = 0f)
            => ProneClearance.Resolve(w, at, 0f, yaw, aiming, armed, in P);

        [Fact]
        public void Fits_InTheOpen()
        {
            var fit = Resolve(World(), new Vector3(5f, 3f, 0f), aiming: false);
            Assert.Equal(ProneFitKind.Fits, fit.Kind);
            Assert.Equal(new Vector3(5f, 3f, 0f), fit.Position);
            Assert.Equal(0f, fit.Shift);
        }

        [Fact]
        public void PushesBack_ByTheOverlap_AtAWall()
        {
            // 📐 crouched 0.3 m off a wall's face: his head, arms and rifle reach 0.92..1.2 m ahead — through it
            var w = World(WallAlongY(0f));
            var at = new Vector3(-0.3f, 0f, 0f);
            var extent = ProneClearance.Footprint(armed: true);
            Assert.False(ProneClearance.Clear(w, at, 0f, 0f, in extent, in P));

            var fit = Resolve(w, at, aiming: true);   // aiming: never turned, so it can only be pushed

            Assert.Equal(ProneFitKind.Pushed, fit.Kind);
            Assert.Equal(0f, fit.Yaw);                                            // keeps watching the threat
            Assert.Equal(at.Y, fit.Position.Y, 3);
            Assert.True(ProneClearance.Clear(w, fit.Position, 0f, 0f, in extent, in P));
            float needed = extent.Front - 0.3f;                                   // the front must stop at the face (x = 0)
            Assert.InRange(fit.Shift, needed - 0.001f, needed + P.Step + 0.001f);   // the SMALLEST shift on the step grid
            Assert.True(fit.Position.X < at.X);
        }

        [Fact]
        public void NeverPushesThroughAWallBehind()
        {
            // a wall 0.2 m behind his feet's reach: the push-back lands in it ⇒ no spot. (A trench 0.75 m wide, 2 m long walls.)
            var w = World(WallAlongY(0f), WallAlongY(-1.05f));
            var at = new Vector3(-0.375f, 0f, 0f);
            var extent = ProneClearance.Footprint(armed: true);
            Assert.False(ProneClearance.TryPush(w, at, 0f, 0f, in extent, in P, out _, out _));
            Assert.NotEqual(ProneFitKind.Pushed, Resolve(w, at, aiming: true).Kind);
        }

        [Fact]
        public void Turns_WhenNoRoomBehind_NotAiming()
        {
            var w = World(WallAlongY(0f), WallAlongY(-1.05f));   // the alley: faces at x = 0 and x = −0.75
            var at = new Vector3(-0.375f, 0f, 0f);

            var fit = Resolve(w, at, aiming: false);

            Assert.Equal(ProneFitKind.Turned, fit.Kind);
            float turn = MathF.Abs(MathF.IEEERemainder(fit.Yaw, MathF.PI));
            Assert.InRange(turn, MathF.PI / 2f - 0.5f, MathF.PI / 2f);   // along the alley (Y), within the ±60..120° candidates
            var extent = ProneClearance.Footprint(armed: true);
            Assert.True(ProneClearance.Clear(w, fit.Position, 0f, fit.Yaw, in extent, in P));
        }

        [Fact]
        public void NeverTurns_WhenAiming()
        {
            var w = World(WallAlongY(0f), WallAlongY(-1.05f));
            var fit = Resolve(w, new Vector3(-0.375f, 0f, 0f), aiming: true);
            Assert.Equal(ProneFitKind.Blocked, fit.Kind);   // an aiming man faces his aim: he does not lie along the wall
            Assert.Equal(0f, fit.Yaw);
        }

        [Fact]
        public void Blocked_InAnAlcove()
        {
            // 0.8 m deep, 0.9 m wide: front wall x ≥ 0, back wall face at x = −0.8, side walls at y = ±0.45
            var w = World(WallAlongY(0f), WallAlongY(-1.1f),
                Wall(-0.4f, 0.6f, 2.0f, 0.3f), Wall(-0.4f, -0.6f, 2.0f, 0.3f));
            var fit = Resolve(w, new Vector3(-0.4f, 0f, 0f), aiming: false);
            Assert.Equal(ProneFitKind.Blocked, fit.Kind);
            Assert.Equal(new Vector3(-0.4f, 0f, 0f), fit.Position);
        }

        [Fact]
        public void FootprintIsThePersonBodyTable()
        {
            var civ = ProneClearance.Footprint(armed: false);
            var (front, back, half) = PersonBody.Extent(PersonPose.CivilianProne);
            Assert.Equal((front, back, half), (civ.Front, civ.Back, civ.HalfWidth));   // the unarmed man's lie IS the table's extent

            var armed = ProneClearance.Footprint(armed: true);
            var (pf, pb, ph) = PersonBody.Extent(PersonPose.Prone);
            Assert.Equal(pb, armed.Back);
            Assert.Equal(ph, armed.HalfWidth);
            Assert.InRange(pf, 0.85f, 1.0f);   // 📐 forearm front ≈ +0.88 from the rotated boxes (the design said ~0.92 unrotated)
            Assert.InRange(pb, 1.0f, 1.1f);   // 📐 legs back −1.06
        }

        [Fact]
        public void RifleLengthAddsToTheFront()
        {
            var bare = PersonBody.Extent(PersonPose.Prone);
            var armed = ProneClearance.Footprint(armed: true);
            Assert.True(armed.Front > bare.Front + 0.2f, $"the rifle's muzzle lies beyond the forearms: {armed.Front} vs {bare.Front}");
            Assert.InRange(armed.Front, 1.1f, 1.3f);   // ≈ 1.2 m ahead (the design's estimate, from the constant)

            // and it matters: a man whose body fits but whose rifle does not
            var w = World(WallAlongY(0f));
            var at = new Vector3(-(bare.Front + 0.1f), 0f, 0f);
            Assert.True(ProneClearance.Clear(w, at, 0f, 0f, ProneClearance.Footprint(false) with { Front = bare.Front }, in P));
            Assert.False(ProneClearance.Clear(w, at, 0f, 0f, in armed, in P));
        }

        [Fact]
        public void AWallBetweenTheSamples_IsSeen_ByTheCentrelineSegment()
        {
            // a 3 cm sheet standing across the lie, thinner than the 0.15 m sample spacing
            var w = World(WallAlongY(0.4f, 0.03f));
            var extent = ProneClearance.Footprint(armed: true);
            Assert.False(ProneClearance.Clear(w, new Vector3(0f, 0f, 0f), 0f, 0f, in extent, in P));
        }

        private static TerrainWorld WorldWithBerm(float height)
            => World(TerrainObstacles.PrismOf(new Vector3(0.3f, 0f, 0f), MathF.PI / 2f, new ObstacleShape { Length = 20f, Width = 0.6f, Height = height },
                TerrainMaterialLibrary.Shared.Get("concrete", "test")));

        /// <summary>
        /// ⭐ <c>CE-3568</c> PC-3 / PC-12 (the rest rule, design §7 A-16) — a prone firing post 0.75 m behind a berm lower than his eye (0.35 m): his forearms and rifle
        /// REST on it and he aims over it, so only that part of the footprint overlaps it and he FITS, unshifted. ✅ Red-proof: the rest band removed ⇒ pushed back 0.5 m.
        /// </summary>
        [Theory]
        [InlineData(0.10f)]
        [InlineData(0.25f)]
        public void RestsOnABermBelowHisEye_Fits(float height)
        {
            var at = new Vector3(-0.75f, 0f, 0f);
            var fit = Resolve(WorldWithBerm(height), at, aiming: true);
            Assert.Equal(ProneFitKind.Fits, fit.Kind);
            Assert.Equal(at, fit.Position);
        }

        /// <summary>⭐ <c>CE-3568</c> — a berm ABOVE his eye (0.45 m) is where the rifle would lie INSIDE it: pushed back, as before the rest rule.</summary>
        [Fact]
        public void ABermAboveHisEye_PushesBack()
        {
            var fit = Resolve(WorldWithBerm(0.45f), new Vector3(-0.75f, 0f, 0f), aiming: true);
            Assert.Equal(ProneFitKind.Pushed, fit.Kind);
            Assert.True(fit.Shift > 0.3f);
        }
    }
}
