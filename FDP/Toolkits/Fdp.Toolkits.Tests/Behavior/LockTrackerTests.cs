using System;
using System.Numerics;
using Fdp.Toolkit.Behavior.Devices;
using Xunit;

namespace Fdp.Toolkit.Behavior.Tests
{
    /// <summary>
    /// Simulated devices SD-S4d (docs/designs/devices/DESIGN_Simulated_Devices.md sec 3.13g D-174 / D-180) - THE LOCK TRACKER, pure: a target is SEEN inside the sight's field (half the field either side of
    /// the line), a held lock is lost only after the type's seconds unseen on SIM time (a pause, dt 0, stands the clock still), and the sight head follows its lock at a fixed rate.
    /// </summary>
    public sealed class LockTrackerTests
    {
        private const float Deg = MathF.PI / 180f;

        /// <summary>The field is the half-angle test: 5 deg off a 12.5 deg field is in, 8 deg is out; a target on the sight is always in; no line, nothing seen.</summary>
        [Fact]
        public void SDS4d_Sees_IsTheFieldsHalfAngle()
        {
            var eye = Vector3.Zero;
            var along = Vector3.UnitX;
            Vector3 At(float degrees) => new(MathF.Cos(degrees * Deg) * 100f, MathF.Sin(degrees * Deg) * 100f, 0f);
            Assert.True(LockTracker.Sees(eye, along, 12.5f, At(0f), null));
            Assert.True(LockTracker.Sees(eye, along, 12.5f, At(5f), null));
            Assert.True(LockTracker.Sees(eye, along, 12.5f, At(-5f), null));
            Assert.False(LockTracker.Sees(eye, along, 12.5f, At(8f), null));
            Assert.False(LockTracker.Sees(eye, along, 12.5f, At(180f), null));
            Assert.True(LockTracker.Sees(eye, along, 12.5f, new Vector3(0.2f, 0f, 0f), null));   // on top of the sight
            Assert.False(LockTracker.Sees(eye, Vector3.Zero, 12.5f, At(0f), null));                // no line of sight at all
        }

        /// <summary>The loss clock: cleared by every sighting, grows only by sim dt, a pause (dt 0) leaves it, and the lock is LOST exactly when it reaches the type's seconds.</summary>
        [Fact]
        public void SDS4d_Step_LosesTheLockOnlyAfterTheTypesSecondsUnseen_AndAPauseStandsStill()
        {
            float unseen = 0f;
            Assert.Equal(LockTracker.Tracking, LockTracker.Step(ref unseen, seen: false, dt: 1f, lossSeconds: 3f));
            Assert.Equal(LockTracker.Tracking, LockTracker.Step(ref unseen, seen: false, dt: 0f, lossSeconds: 3f));   // a pause
            Assert.Equal(1f, unseen);
            Assert.Equal(LockTracker.Tracking, LockTracker.Step(ref unseen, seen: false, dt: 1.9f, lossSeconds: 3f));
            Assert.Equal(LockTracker.Lost, LockTracker.Step(ref unseen, seen: false, dt: 0.1f, lossSeconds: 3f));
            unseen = 2.9f;
            Assert.Equal(LockTracker.Tracking, LockTracker.Step(ref unseen, seen: true, dt: 1f, lossSeconds: 3f));   // a sighting clears it
            Assert.Equal(0f, unseen);
        }

        /// <summary>The sight head follows at <c>SlewDegPerSec</c> on each axis, the short way round, and says when it is on: 90 deg takes 1.5 s, a target across the wrap goes the near side.</summary>
        [Fact]
        public void SDS4d_Slew_FollowsAtTheFixedRate_TheShortWayRound()
        {
            float az = 0f, el = 0f;
            Assert.False(LockTracker.Slew(ref az, ref el, Vector3.UnitY, 1f / 60f));
            Assert.Equal(LockTracker.SlewDegPerSec * Deg / 60f, az, 5);
            for (int i = 0; i < 89; i++) LockTracker.Slew(ref az, ref el, Vector3.UnitY, 1f / 60f);
            Assert.True(LockTracker.Slew(ref az, ref el, Vector3.UnitY, 1f / 60f));
            Assert.Equal(MathF.PI / 2f, az, 3);

            az = 170f * Deg; el = 0f;                                                   // 170 deg, the target at -170: 20 deg the near way (through 180), not 340
            LockTracker.Slew(ref az, ref el, new Vector3(MathF.Cos(-170f * Deg), MathF.Sin(-170f * Deg), 0f), 0.1f);
            Assert.True(az > 170f * Deg || az < -170f * Deg, $"went the long way: {az / Deg}");

            az = 0f; el = 0f;
            LockTracker.Slew(ref az, ref el, new Vector3(1f, 0f, 1f), 0.1f);            // up 45 deg: elevation rises 6 deg in 0.1 s
            Assert.Equal(LockTracker.SlewDegPerSec * Deg * 0.1f, el, 5);
            LockTracker.Slew(ref az, ref el, Vector3.UnitX, 0f);                         // dt 0 (a pause): it stays
            Assert.Equal(LockTracker.SlewDegPerSec * Deg * 0.1f, el, 5);
        }
    }
}
