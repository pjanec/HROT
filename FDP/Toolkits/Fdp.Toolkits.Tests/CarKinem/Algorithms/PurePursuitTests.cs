using System;
using System.Numerics;
using CarKinem.Controllers;
using Xunit;

namespace CarKinem.Tests.Algorithms
{
    public class PurePursuitTests
    {
        /// <summary>
        /// ⭐⭐ CE-3877 (ui's NOTE_Ui_To_Backend_Truck_Move_Blocked_In_Verify) — a point DEAD ASTERN, or anywhere behind, is turned toward at full lock, never with 0
        /// steer (📌 tut-15-the-sortie: a truck facing north, ordered due south, drove straight north until it was FailedBlocked). A point behind on the left steers
        /// left, behind on the right steers right. 🔴 Red-proof: back to sin(alpha) ⇒ dead astern steers 0.
        /// </summary>
        [Theory]
        [InlineData(0f, -10f, 0)]     // dead astern: full lock (either side), never 0
        [InlineData(-3f, -10f, 1)]    // behind, on the left (y left of +x forward is +y; here forward is +y, left is -x)
        [InlineData(3f, -10f, -1)]    // behind, on the right
        public void CE3877_APointBehind_IsTurnedTowardAtFullLock_NeverDrivenAwayFrom(float x, float y, int side)
        {
            float steer = PurePursuitController.CalculateSteering(
                Vector2.Zero, new Vector2(0, 1), new Vector2(x, y),
                currentSpeed: 0f, wheelBase: 6.96f, lookaheadMin: 2f, lookaheadMax: 10f, maxSteerAngle: 0.6f, isReversing: false);
            Assert.Equal(0.6f, MathF.Abs(steer), precision: 3);
            if (side != 0) Assert.Equal(side, Math.Sign(steer));
        }

        [Fact]
        public void PurePursuit_StraightPath_ReturnsZeroSteering()
        {
            Vector2 pos = Vector2.Zero;
            Vector2 forward = new Vector2(1, 0);
            Vector2 desiredVel = new Vector2(10, 0); // Straight ahead
            
            float steer = PurePursuitController.CalculateSteering(
                pos, forward, desiredVel,
                currentSpeed: 10f,
                wheelBase: 2.7f,
                lookaheadMin: 2f,
                lookaheadMax: 10f,
                maxSteerAngle: 0.6f,
                isReversing: false
            );
            
            Assert.Equal(0f, steer, precision: 3);
        }

        [Fact]
        public void PurePursuit_LeftTurn_ReturnsPositiveSteering()
        {
            Vector2 pos = Vector2.Zero;
            Vector2 forward = new Vector2(1, 0);
            Vector2 desiredVel = new Vector2(10, 10); // 45° left
            
            float steer = PurePursuitController.CalculateSteering(
                pos, forward, desiredVel,
                currentSpeed: 10f,
                wheelBase: 2.7f,
                lookaheadMin: 2f,
                lookaheadMax: 10f,
                maxSteerAngle: 0.6f,
                isReversing: false
            );
            
            Assert.True(steer > 0f, "Left turn should produce positive steering");
        }

        [Fact]
        public void PurePursuit_ClampsSteering_ToMaxAngle()
        {
            Vector2 pos = Vector2.Zero;
            Vector2 forward = new Vector2(1, 0);
            Vector2 desiredVel = new Vector2(0, 10); // 90° left (extreme)
            
            float maxSteer = 0.6f;
            float steer = PurePursuitController.CalculateSteering(
                pos, forward, desiredVel,
                currentSpeed: 10f,
                wheelBase: 2.7f,
                lookaheadMin: 2f,
                lookaheadMax: 10f,
                maxSteerAngle: maxSteer,
                isReversing: false
            );
            
            Assert.InRange(steer, -maxSteer, maxSteer);
        }

        [Fact]
        public void PurePursuit_RightTurn_ReturnsNegativeSteering()
        {
            Vector2 pos = Vector2.Zero;
            Vector2 forward = new Vector2(1, 0);
            Vector2 desiredVel = new Vector2(10, -10); // 45° right
            
            float steer = PurePursuitController.CalculateSteering(
                pos, forward, desiredVel,
                currentSpeed: 10f,
                wheelBase: 2.7f,
                lookaheadMin: 2f,
                lookaheadMax: 10f,
                maxSteerAngle: 0.6f,
                isReversing: false
            );
             Assert.True(steer < 0f, "Right turn should produce negative steering");
        }
        
        [Fact]
        public void PurePursuit_Stopped_MaintainsZeroIter()
        {
            // If desired velocity is zero, it should just maintain heading
            // lookahead point becomes directly in front
            Vector2 pos = Vector2.Zero;
            Vector2 forward = new Vector2(1, 0);
            Vector2 desiredVel = Vector2.Zero; 
            
            float steer = PurePursuitController.CalculateSteering(
                pos, forward, desiredVel,
                currentSpeed: 0f,
                wheelBase: 2.7f,
                lookaheadMin: 2f,
                lookaheadMax: 10f,
                maxSteerAngle: 0.6f,
                isReversing: false
            );

             Assert.Equal(0f, steer, precision: 3);
        }
    }
}
