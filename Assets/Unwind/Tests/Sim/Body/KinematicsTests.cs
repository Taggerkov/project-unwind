using NUnit.Framework;
using Unity.Mathematics;
using Unwind.Sim.Tests.Match;

namespace Unwind.Sim.Tests.Kinematics
{
    public class KinematicsTests
    {
        const float Dt = MatchConfig.TickSeconds;

        static Body Standing(float x = 0)
        {
            var body = new Body { Position = new float2(x, 0), Grounded = true, Facing = 1 };
            body.ResetOverrides();
            return body;
        }

        static Body Airborne(float y, float2 velocity)
        {
            var body = Standing();
            body.Position.y = y;
            body.Grounded = false;
            body.FreeVelocity = velocity;
            return body;
        }

        [Test]
        public void FacingTurnsTowardTheOpponentOnlyWhenAllowed()
        {
            var free = new MoveState { Flags = MoveFlags.TurningEnabled };
            Assert.AreEqual(1, Facing.Auto(free, -1, 0, 2));
            Assert.AreEqual(-1, Facing.Auto(free, 1, 0, -2));
            Assert.AreEqual(-1, Facing.Auto(free, 1, 0, 0), "level counts as left");

            Assert.AreEqual(-1, Facing.Auto(new MoveState { Flags = MoveFlags.TurningEnabled, Phase = CombatPhase.Startup }, -1, 0, 2));
            Assert.AreEqual(-1, Facing.Auto(new MoveState { Flags = MoveFlags.TurningEnabled, Posture = Posture.Crouching }, -1, 0, 2));
            Assert.AreEqual(-1, Facing.Auto(new MoveState(), -1, 0, 2));
        }

        [Test]
        public void GroundContactIsFoundWithinTolerance()
        {
            var body = Sim.Kinematics.Ground(Airborne(0.004f, float2.zero), 0);
            Assert.IsTrue(body.Grounded);
            Assert.IsTrue(body.Landed);
            Assert.IsFalse(body.LeftGround);
            Assert.AreEqual(0f, body.Position.y);

            body = Sim.Kinematics.Ground(Airborne(0.01f, float2.zero), 0);
            Assert.IsFalse(body.Grounded);
            Assert.IsFalse(body.Landed);
        }

        [Test]
        public void UngroundTicksIgnoreTheGround()
        {
            var body = Standing();
            body.UngroundTicks = 1;
            body = Sim.Kinematics.Ground(body, 0);
            Assert.IsFalse(body.Grounded);
            Assert.IsTrue(body.LeftGround);
            Assert.AreEqual(0, body.UngroundTicks);
            body = Sim.Kinematics.Ground(body, 0);
            Assert.IsTrue(body.Grounded, "back on the ground once the ticks are used up");
        }

        [Test]
        public void GravityPullsOnlyInTheAir()
        {
            var stats = SimFixtures.Stats();
            Assert.AreEqual(-9.81f * Dt, Sim.Kinematics.ApplyForces(Airborne(1, float2.zero), stats, Dt).FreeVelocity.y, 1e-6f);
            Assert.AreEqual(0f, Sim.Kinematics.ApplyForces(Standing(), stats, Dt).FreeVelocity.y);

            var scaled = Airborne(1, float2.zero);
            scaled.GravityScale = 0.5f;
            Assert.AreEqual(-9.81f * 0.5f * Dt, Sim.Kinematics.ApplyForces(scaled, stats, Dt).FreeVelocity.y, 1e-6f);

            var ignored = Airborne(1, float2.zero);
            ignored.IgnoreGravity = true;
            Assert.AreEqual(0f, Sim.Kinematics.ApplyForces(ignored, stats, Dt).FreeVelocity.y);
        }

        [Test]
        public void FrictionSlowsTheFreeVelocityToZero()
        {
            var stats = SimFixtures.Stats();
            var body = Standing();
            body.FreeVelocity = new float2(-2, 0);
            Assert.AreEqual(-2 + 35 * Dt, Sim.Kinematics.ApplyForces(body, stats, Dt).FreeVelocity.x, 1e-5f);
            body.FreeVelocity = new float2(0.1f, 0);
            Assert.AreEqual(0f, Sim.Kinematics.ApplyForces(body, stats, Dt).FreeVelocity.x);

            var air = Airborne(1, new float2(3, 0));
            Assert.AreEqual(3 - 2 * Dt, Sim.Kinematics.ApplyForces(air, stats, Dt).FreeVelocity.x, 1e-5f);

            body.FreeVelocity = new float2(2, 0);
            body.IgnoreFriction = true;
            Assert.AreEqual(2f, Sim.Kinematics.ApplyForces(body, stats, Dt).FreeVelocity.x);
            body.IgnoreFriction = false;
            body.FrictionScale = 2;
            Assert.AreEqual(2 - 70 * Dt, Sim.Kinematics.ApplyForces(body, stats, Dt).FreeVelocity.x, 1e-5f);
        }

        [Test]
        public void GroundStopsDownwardFreeVelocity()
        {
            var body = Standing();
            body.FreeVelocity = new float2(0, -5);
            Assert.AreEqual(0f, Sim.Kinematics.ApplyForces(body, SimFixtures.Stats(), Dt).FreeVelocity.y);
        }

        [Test]
        public void VelocityComposesAllChannels()
        {
            var body = Standing();
            body.Facing = -1;
            body.ConstantVelocityLocal = new float2(2, 1);
            body.ConstantVelocityWorld = new float2(0.5f, 0);
            body.FreeVelocity = new float2(1, 1);
            Assert.AreEqual(new float2(-0.5f, 2), Sim.Kinematics.Velocity(body));
        }

        [Test]
        public void MoveKeepsGroundedBodiesOnTheGroundAndStopsFalls()
        {
            var body = Standing();
            body.FreeVelocity = new float2(6, 6);
            var moved = Sim.Kinematics.Move(body, 0, Dt);
            Assert.AreEqual(0.1f, moved.Position.x, 1e-6f);
            Assert.AreEqual(0f, moved.Position.y);

            moved = Sim.Kinematics.Move(Airborne(0.05f, new float2(0, -6)), 0, Dt);
            Assert.AreEqual(0f, moved.Position.y);
        }

        [Test]
        public void PostureFollowsGroundTransitions()
        {
            Assert.AreEqual(Posture.Standing, Sim.Kinematics.PostureAfter(new Body { Landed = true }, Posture.Airborne));
            Assert.AreEqual(Posture.Airborne, Sim.Kinematics.PostureAfter(new Body { LeftGround = true }, Posture.Crouching));
            Assert.AreEqual(Posture.Crouching, Sim.Kinematics.PostureAfter(new Body(), Posture.Crouching));
        }

        [Test]
        public void JumpArcLandsTheTickAfterTouchingDown()
        {
            var stats = SimFixtures.Stats();
            var body = Standing();
            body.FreeVelocity = new float2(0, stats.JumpHeight);
            body.UngroundTicks = 1;

            body = Sim.Kinematics.Step(body, stats, 0, Dt);
            Assert.IsTrue(body.LeftGround);
            var peak = 0f;
            var ticks = 1;
            while (!body.Landed && ticks < 200)
            {
                body = Sim.Kinematics.Step(body, stats, 0, Dt);
                peak = math.max(peak, body.Position.y);
                ticks++;
            }
            Assert.IsTrue(body.Landed);
            Assert.AreEqual(2.1f, peak, 0.06f, "close to v squared over 2g, stepped per tick");
            Assert.AreEqual(2 * 6.5f / 9.81f * 60, ticks, 3);
            Assert.AreEqual(0f, body.FreeVelocity.y);
        }
    }
}
