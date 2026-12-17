using NUnit.Framework;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unwind.Sim.Tests.Match;

namespace Unwind.Sim.Tests.Hit
{
    public class HitWorldTests
    {
        const uint IdlePose = 100;
        const uint PunchPose = 200;
        static readonly Box Torso = new() { Min = new float2(-0.25f, 0), Max = new float2(0.25f, 1.8f) };
        static readonly Box Fist = new() { Min = new float2(0.3f, 1), Max = new float2(1.2f, 1.4f) };
        static readonly Box Fallback = new() { Min = new float2(-0.4f, 0), Max = new float2(0.4f, 1.8f) };

        SimWorld _world;
        BlobAssetReference<PoseBoxBlob> _poses;

        static BlobAssetReference<PoseBoxBlob> BuildPoses()
        {
            using var builder = new BlobBuilder(Allocator.Temp);
            ref var root = ref builder.ConstructRoot<PoseBoxBlob>();
            var ids = builder.Allocate(ref root.PoseIds, 2);
            ids[0] = IdlePose;
            ids[1] = PunchPose;
            var hurt = builder.Allocate(ref root.Hurt, 2);
            hurt[0] = new int2(0, 1);
            hurt[1] = new int2(0, 1);
            var hit = builder.Allocate(ref root.Hit, 2);
            hit[0] = new int2(0, 0);
            hit[1] = new int2(1, 1);
            var boxes = builder.Allocate(ref root.Boxes, 3);
            boxes[0] = Torso;
            boxes[1] = Fist;
            boxes[2] = Fallback;
            root.DefaultHurt = new int2(2, 1);
            root.DefaultHit = new int2(0, 0);
            return builder.CreateBlobAssetReference<PoseBoxBlob>(Allocator.Persistent);
        }

        static HitSpec Spec() => new()
        {
            Level = HitLevel.Two,
            Damage = 40,
            Hitstun = 12,
            Blockstun = 8,
            HitstopOnHit = 6,
            HitstopOnBlock = 4,
            HitKnockback = new float2(0.5f, 0),
            BlockKnockback = new float2(1, 0),
            BlockSelfKnockback = new float2(-3, 0),
        };

        [SetUp]
        public void SetUp()
        {
            _poses = BuildPoses();
            _world = SimFixtures.World()
                .Add<SimCombatGroup, BoxBuildSystem>()
                .Add<SimCombatGroup, HitResolveSystem>();
            SimFixtures.Fight(_world);
            for (var slot = 0; slot < 2; slot++)
            {
                _world.Set(_world.Fighter(slot), new PoseBoxes { Value = _poses });
                _world.Set(_world.Fighter(slot), new MoveState { MoveId = -1, PoseId = IdlePose, Flags = MoveFlags.TurningEnabled });
            }
            SimFixtures.Place(_world, 0, new float2(-0.6f, 0), 1);
            SimFixtures.Place(_world, 1, new float2(0.6f, 0), -1);
        }

        [TearDown]
        public void TearDown()
        {
            _world.Dispose();
            _poses.Dispose();
        }

        void Punch(int slot, uint hitId = 1)
        {
            _world.Set(_world.Fighter(slot), new MoveState { MoveId = 3, PoseId = PunchPose, Phase = CombatPhase.Active });
            _world.Set(_world.Fighter(slot), new ActiveHit { Enabled = true, HitId = hitId, Spec = Spec() });
        }

        void Hold(int slot, Direction screenDirection)
        {
            var fighter = _world.Fighter(slot);
            var samples = _world.Entities.GetBuffer<InputSample>(fighter);
            samples[0] = new InputSample { Direction = screenDirection };
            _world.Set(fighter, new InputCursor { Head = 0, Count = 1 });
        }

        void Unfreeze()
        {
            var state = _world.State;
            state.HitstopTicks = 0;
            _world.Set(_world.Match, state);
        }

        Box HurtboxOf(int slot) => _world.Entities.GetBuffer<Hurtbox>(_world.Fighter(slot))[0].World;

        int HitboxCount(int slot) => _world.Entities.GetBuffer<Hitbox>(_world.Fighter(slot)).Length;

        [Test]
        public void BoxesFollowPoseBodyAndFacing()
        {
            Punch(1);
            _world.Set(_world.Fighter(1), new ActiveHit());
            _world.Step();
            var hurt = HurtboxOf(1);
            Assert.AreEqual(0.35f, hurt.Min.x, 1e-5f);
            Assert.AreEqual(0.85f, hurt.Max.x, 1e-5f);
            Assert.AreEqual(0, HitboxCount(1), "no hitboxes without a live hit");
        }

        [Test]
        public void UnknownPoseUsesTheDefaultPose()
        {
            _world.Set(_world.Fighter(0), new MoveState { MoveId = 4, PoseId = 999 });
            _world.Step();
            var hurt = HurtboxOf(0);
            Assert.AreEqual(-1f, hurt.Min.x, 1e-5f);
            Assert.AreEqual(-0.2f, hurt.Max.x, 1e-5f);
        }

        [Test]
        public void HitLandsOnceAndFreezes()
        {
            Punch(0);
            _world.Step();

            Assert.AreEqual(1, HitboxCount(0));
            var victim = _world.Fighter(1);
            Assert.AreEqual(460f, _world.Get<Health>(victim).Current);
            Assert.IsTrue(_world.Get<Stun>(victim).PendingHit);
            Assert.AreEqual(0.5f, _world.Get<Body>(victim).FreeVelocity.x);
            Assert.AreEqual(6, _world.State.HitstopTicks);
            Assert.IsTrue(_world.Get<HitSignals>(_world.Fighter(0)).DealtHit);
            Assert.IsTrue(_world.Get<MoveState>(_world.Fighter(0)).Has(MoveFlags.HitConfirmed));
            Assert.AreEqual(1, _world.Entities.GetBuffer<HitMemory>(_world.Fighter(0)).Length);
            Assert.AreEqual(1, _world.Events.Length);
            Assert.AreEqual(SimEventKind.Hit, _world.Events[0].Kind);
            Assert.AreEqual(40f, _world.Events[0].X);

            Unfreeze();
            _world.Step();
            Assert.AreEqual(460f, _world.Get<Health>(victim).Current, "the same hit id strikes once");

            Unfreeze();
            Punch(0, 2);
            _world.Step();
            Assert.AreEqual(420f, _world.Get<Health>(victim).Current, "a new hit id strikes again");
        }

        [Test]
        public void HoldingBackBlocks()
        {
            Punch(0);
            Hold(1, Direction.Forward);
            _world.Step();

            var victim = _world.Fighter(1);
            Assert.AreEqual(500f, _world.Get<Health>(victim).Current);
            Assert.IsTrue(_world.Get<Stun>(victim).PendingBlock);
            Assert.IsTrue(_world.Get<HitSignals>(victim).BlockedHit);
            Assert.AreEqual(1f, _world.Get<Body>(victim).FreeVelocity.x, "pushed along the facing of the attacker, who faces right");
            Assert.AreEqual(-3f, _world.Get<Body>(_world.Fighter(0)).FreeVelocity.x);
            Assert.AreEqual(4, _world.State.HitstopTicks);
            Assert.AreEqual(SimEventKind.Blocked, _world.Events[0].Kind);
        }

        [Test]
        public void HoldingTowardTheAttackerDoesNotBlock()
        {
            Punch(0);
            Hold(1, Direction.Back);
            _world.Step();
            Assert.AreEqual(460f, _world.Get<Health>(_world.Fighter(1)).Current);
        }

        [Test]
        public void TradeResolvesPlayerOneFirst()
        {
            Punch(0);
            Punch(1);
            _world.Step();

            Assert.AreEqual(460f, _world.Get<Health>(_world.Fighter(0)).Current);
            Assert.AreEqual(460f, _world.Get<Health>(_world.Fighter(1)).Current);
            Assert.AreEqual(2, _world.Events.Length);
            Assert.AreEqual(0, _world.Events[0].Slot);
            Assert.AreEqual(1, _world.Events[1].Slot);
        }

        [Test]
        public void OutOfReachMisses()
        {
            SimFixtures.Place(_world, 1, new float2(2, 0), -1);
            Punch(0);
            _world.Step();
            Assert.AreEqual(500f, _world.Get<Health>(_world.Fighter(1)).Current);
            Assert.AreEqual(0, _world.Events.Length);
        }
    }
}
