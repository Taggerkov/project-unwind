using NUnit.Framework;
using Unity.Mathematics;
using Unwind.Sim.Tests.Match;

namespace Unwind.Sim.Tests.Kinematics
{
    public class BodyWorldTests
    {
        SimWorld _world;

        [SetUp]
        public void SetUp()
        {
            _world = SimFixtures.World()
                .Add<SimCombatGroup, FacingSystem>()
                .Add<SimMotionGroup, KinematicsSystem>();
            SimFixtures.Fight(_world);
        }

        [TearDown]
        public void TearDown() => _world.Dispose();

        Body BodyOf(int slot) => _world.Get<Body>(_world.Fighter(slot));

        void Push(int slot, float2 freeVelocity, byte ungroundTicks = 0)
        {
            var body = BodyOf(slot);
            body.FreeVelocity = freeVelocity;
            body.UngroundTicks = ungroundTicks;
            _world.Set(_world.Fighter(slot), body);
        }

        [Test]
        public void FightersTurnWhenTheyCross()
        {
            SimFixtures.Place(_world, 0, new float2(3, 0), 1);
            SimFixtures.Place(_world, 1, new float2(-3, 0), -1);
            _world.Step();
            Assert.AreEqual(-1, BodyOf(0).Facing);
            Assert.AreEqual(1, BodyOf(1).Facing);
        }

        [Test]
        public void FighterInAMoveDoesNotTurn()
        {
            SimFixtures.Place(_world, 0, new float2(3, 0), 1);
            _world.Set(_world.Fighter(0), new MoveState { MoveId = 2, Phase = CombatPhase.Startup, Flags = MoveFlags.TurningEnabled });
            _world.Step();
            Assert.AreEqual(1, BodyOf(0).Facing);
        }

        [Test]
        public void JumpLeavesTheGroundAndLandsStanding()
        {
            Push(0, new float2(0, 6.5f), 1);
            _world.Step();
            Assert.IsTrue(BodyOf(0).LeftGround);
            Assert.AreEqual(Posture.Airborne, _world.Get<MoveState>(_world.Fighter(0)).Posture);

            var landed = false;
            for (var i = 0; i < 200 && !landed; i++)
            {
                _world.Step();
                landed = BodyOf(0).Landed;
            }
            Assert.IsTrue(landed);
            Assert.AreEqual(Posture.Standing, _world.Get<MoveState>(_world.Fighter(0)).Posture);
            Assert.AreEqual(1, _world.Events.Length);
            Assert.AreEqual(SimEventKind.Landed, _world.Events[0].Kind);
            Assert.AreEqual(0, _world.Events[0].Slot);
        }

        [Test]
        public void FightersCannotWalkThroughEachOther()
        {
            SimFixtures.Place(_world, 0, new float2(-0.6f, 0), 1);
            SimFixtures.Place(_world, 1, new float2(0.6f, 0), -1);
            for (var i = 0; i < 30; i++)
            {
                var body = BodyOf(0);
                body.ConstantVelocityLocal = new float2(4.5f, 0);
                _world.Set(_world.Fighter(0), body);
                _world.Step();
            }
            Assert.AreEqual(1f, BodyOf(1).Position.x - BodyOf(0).Position.x, 1e-4f);
            Assert.AreEqual(0.6f, BodyOf(1).Position.x, 1e-4f, "the standing body is not pushed");
        }

        [Test]
        public void HighJumpPassesOverTheOpponent()
        {
            SimFixtures.Place(_world, 0, new float2(-1.2f, 2.2f), 1);
            SimFixtures.Place(_world, 1, new float2(0, 0), -1);
            var body = BodyOf(0);
            body.Grounded = false;
            body.IgnoreGravity = true;
            body.ConstantVelocityWorld = new float2(6, 0);
            _world.Set(_world.Fighter(0), body);
            for (var i = 0; i < 30; i++) _world.Step();
            Assert.Greater(BodyOf(0).Position.x, 1.5f);
            Assert.AreEqual(0f, BodyOf(1).Position.x, 1e-5f);
        }

        [Test]
        public void SeparationIsLimitedByTheWalls()
        {
            SimFixtures.Place(_world, 0, new float2(-5, 0), 1);
            SimFixtures.Place(_world, 1, new float2(5, 0), -1);
            for (var i = 0; i < 60; i++)
            {
                var body = BodyOf(1);
                body.ConstantVelocityWorld = new float2(4, 0);
                _world.Set(_world.Fighter(1), body);
                _world.Step();
            }
            var span = BodyOf(1).Position.x - BodyOf(0).Position.x + 1;
            Assert.AreEqual(StageDefaults.MaxSeparation, span, 1e-3f);
            Assert.AreEqual(-5f, BodyOf(0).Position.x, 1e-5f);
        }

        [Test]
        public void StageEdgeStopsTheBody()
        {
            SimFixtures.Place(_world, 0, new float2(-19.4f, 0), 1);
            SimFixtures.Place(_world, 1, new float2(-15, 0), -1);
            Push(0, new float2(-30, 0));
            _world.Step();
            Assert.AreEqual(-19.5f, BodyOf(0).Position.x, 1e-5f);
        }

        [Test]
        public void KnockoutTickStandsStill()
        {
            Push(0, new float2(3, 0));
            _world.Set(_world.Fighter(1), new Health { Current = 0, Max = 500 });
            var before = BodyOf(0).Position;
            _world.Step();
            Assert.AreEqual(before, BodyOf(0).Position);
        }
    }
}
