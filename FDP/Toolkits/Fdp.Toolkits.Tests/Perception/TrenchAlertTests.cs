using System.Numerics;
using Fdp.Toolkit.Perception.Sensors;
using Fdp.Toolkit.Terrain;
using Xunit;

namespace Fdp.Toolkit.Perception.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-13358</c> (📄 docs/designs/modern-front/DESIGN_Trench_Fighting.md §9.3a) — the trench's sixth sense on a REAL trench (the CE-13043 fixture: the
    /// zig-zag (590,100) → (605,110) → (620,100) → (635,110) → (650,100), 2 m ground, with its branch). The listener stands on the boards of the leg
    /// (620,100) → (635,110), at its middle.
    /// </summary>
    public class TrenchAlertTests
    {
        private static Vector3 OnBoards(TerrainWorld w, float x, float y) => new(x, y, FightingPositions.BoardZ(w, new Vector2(x, y)));

        /// <summary>⛔ Trench only: a man on the boards is a listener; the same man beside the trench on the ground (its lip, 2 m off the line) is NOT, nor
        /// one in the open. ✅ Red-proof: the board-height test dropped ⇒ a man in the air above the line is a listener.</summary>
        [Fact]
        public void CE13358_OnlyAManOnTheBoards_IsAListener()
        {
            var w = Terrain.Tests.TrenchSectionsTests.World();
            var boards = OnBoards(w, 627.5f, 105f);
            Assert.True(boards.Z < 2f - 1f, $"the boards ({boards.Z}) lie below the ground round the trench (2 m)");
            Assert.True(TrenchAlert.At(w, boards).Active);
            Assert.False(TrenchAlert.At(w, new Vector3(626.4f, 106.7f, w.GroundHeightAt(626.4f, 106.7f))).Active, "on the ground at the lip");
            Assert.False(TrenchAlert.At(w, new Vector3(627.5f, 140f, 2f)).Active, "in the open");
            Assert.False(TrenchAlert.At(w, new Vector3(627.5f, 105f, 2.5f)).Active, "above the line, at the ground's height (jumping over it)");
            Assert.False(TrenchAlert.At(null, boards).Active);
        }

        /// <summary>B — an enemy who lands on the boards 3 m from him, standing still, BEHIND him: heard clearly at his true position. A man on the ground beside
        /// the trench is not. ✅ Red-proof: the feel radius dropped ⇒ the still man is not heard.</summary>
        [Fact]
        public void CE13358_B_AManWhoLandsBesideHim_IsFeltAtHisTruePosition()
        {
            var w = Terrain.Tests.TrenchSectionsTests.World();
            var alert = TrenchAlert.At(w, OnBoards(w, 627.5f, 105f));
            var him = OnBoards(w, 625f, 103.3f);
            Assert.True(alert.Alerts(him, Vector3.Zero, out var at, out bool corner));
            Assert.False(corner);
            Assert.Equal(him, at);
            Assert.False(alert.Alerts(new Vector3(626.4f, 106.7f, w.GroundHeightAt(626.4f, 106.7f)), new Vector3(1f, 0f, 0f), out _, out _), "on the ground beside it");
        }

        /// <summary>A — an enemy coming along the trench round a bend (on the middle leg (605,110) → (620,100), 15 m away along it): heard at the corner (620,100) at the end of
        /// the listener's own leg, the point he will come round, marked round a corner; standing still there he is not heard; past the reach (on the far end
        /// of the other side) not either. ✅ Red-proof: the corner replaced by his true position ⇒ the point is wrong.</summary>
        [Fact]
        public void CE13358_A_AManComingRoundABend_IsHeardAtTheCornerHeWillComeRound()
        {
            var w = Terrain.Tests.TrenchSectionsTests.World();
            var alert = TrenchAlert.At(w, OnBoards(w, 627.5f, 105f));
            var coming = OnBoards(w, 615f, 103.3f);   // on the middle leg, past the bend at (620,100): 9 m + 6 m along the trench
            Assert.True(alert.Alerts(coming, new Vector3(1.5f, 0f, 0f), out var at, out bool corner));
            Assert.True(corner);
            Assert.InRange(Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(620f, 100f)), 0f, 0.8f);
            Assert.False(alert.Alerts(coming, Vector3.Zero, out _, out _), "a man standing still round the bend makes no steps");
            Assert.False(alert.Alerts(OnBoards(w, 591f, 100.7f), new Vector3(1.5f, 0f, 0f), out _, out _), "past the reach along the trench");
        }
    }
}
