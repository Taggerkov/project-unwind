using NUnit.Framework;
using Unity.Collections;
using Unity.Mathematics;

namespace Unwind.Sim.Tests.Hit
{
    public class HitRulesTests
    {
        static Box BoxAt(float x0, float y0, float x1, float y1) => new() { Min = new float2(x0, y0), Max = new float2(x1, y1) };

        static HitSpec Spec() => new()
        {
            Level = HitLevel.Three,
            Damage = 40,
            Hitstun = 14,
            Blockstun = 9,
            HitstopOnHit = 8,
            HitstopOnBlock = 5,
            Direction = AttackDirection.Attacker,
            HitKnockback = new float2(2, 7),
            HitSelfKnockback = new float2(-1, 0),
            BlockKnockback = new float2(1, 0),
            BlockSelfKnockback = new float2(-3, 0),
            OverridePose = true,
            PoseOverride = 5003,
        };

        static HitParty Party(byte slot, float x, sbyte facing, float health = 500) => new()
        {
            Slot = slot,
            Body = new Body { Position = new float2(x, 0), Facing = facing, Grounded = true },
            Health = new Health { Current = health, Max = 500 },
            Move = new MoveState { MoveId = 1, Phase = CombatPhase.Active },
        };

        [Test]
        public void DirectionSignFollowsTheAttackDirection()
        {
            Assert.AreEqual(1, Knockback.DirectionSign(AttackDirection.Attacker, 1, 1, 0, 1));
            Assert.AreEqual(-1, Knockback.DirectionSign(AttackDirection.Victim, 1, -1, 0, 1));
            Assert.AreEqual(1, Knockback.DirectionSign(AttackDirection.AttackerToVictim, -1, -1, 0, 1));
            Assert.AreEqual(-1, Knockback.DirectionSign(AttackDirection.AttackerToVictim, 1, 1, 1, 0));
            Assert.AreEqual(1, Knockback.DirectionSign(AttackDirection.AttackerToVictim, -1, -1, 0, 0), "level points right");
            Assert.AreEqual(-1, Knockback.DirectionSign(AttackDirection.VictimToAttacker, 1, 1, 0, 1));
            Assert.AreEqual(1, Knockback.DirectionSign(AttackDirection.VictimToAttacker, 1, 1, 0, 0));
        }

        [Test]
        public void KnockbackPicksHitOrBlockVectors()
        {
            var spec = Spec();
            Assert.AreEqual(new float2(-2, 7), Knockback.Victim(spec, false, -1));
            Assert.AreEqual(new float2(1, 0), Knockback.Victim(spec, true, 1));
            Assert.AreEqual(new float2(1, 0), Knockback.Attacker(spec, false, -1));
            Assert.AreEqual(new float2(-3, 0), Knockback.Attacker(spec, true, 1));
        }

        [Test]
        public void OverlapNeedsOneHitboxOnOneHurtbox()
        {
            using var hit = new NativeArray<Box>(new[] { BoxAt(5, 5, 6, 6), BoxAt(0, 0, 1, 1) }, Allocator.Temp);
            using var hurt = new NativeArray<Box>(new[] { BoxAt(1, 1, 2, 2) }, Allocator.Temp);
            using var far = new NativeArray<Box>(new[] { BoxAt(1.1f, 0, 2, 2) }, Allocator.Temp);
            using var none = new NativeArray<Box>(0, Allocator.Temp);
            Assert.IsTrue(HitRules.Overlaps(hit, hurt), "touching edges count");
            Assert.IsFalse(HitRules.Overlaps(hit, far));
            Assert.IsFalse(HitRules.Overlaps(none, hurt));
        }

        [Test]
        public void MemoryMatchesHitAndVictim()
        {
            using var memory = new NativeArray<HitMemory>(new[] { new HitMemory { HitId = 2, VictimSlot = 1 } }, Allocator.Temp);
            Assert.IsTrue(HitRules.AlreadyStruck(memory, 2, 1));
            Assert.IsFalse(HitRules.AlreadyStruck(memory, 3, 1));
            Assert.IsFalse(HitRules.AlreadyStruck(memory, 2, 0));
        }

        [Test]
        public void BlockingNeedsBackAndAStateThatCanBlock()
        {
            var neutral = new MoveState { Phase = CombatPhase.Neutral };
            Assert.IsTrue(HitRules.Blocks(neutral, Direction.Back));
            Assert.IsTrue(HitRules.Blocks(neutral, Direction.DownBack));
            Assert.IsTrue(HitRules.Blocks(neutral, Direction.UpBack));
            Assert.IsFalse(HitRules.Blocks(neutral, Direction.Neutral));
            Assert.IsFalse(HitRules.Blocks(neutral, Direction.Down));
            Assert.IsTrue(HitRules.Blocks(new MoveState { Phase = CombatPhase.Blockstun }, Direction.Back));
            Assert.IsFalse(HitRules.Blocks(new MoveState { Phase = CombatPhase.Recovery }, Direction.Back));
            Assert.IsFalse(HitRules.Blocks(new MoveState { Phase = CombatPhase.Hitstun }, Direction.Back));
        }

        [Test]
        public void DamageStopsAtZeroAndReportsWhatWasRemoved()
        {
            var health = HitRules.Damage(new Health { Current = 30, Max = 500 }, 40, out var dealt);
            Assert.AreEqual(0f, health.Current);
            Assert.AreEqual(30f, dealt);
        }

        [Test]
        public void HitDamagesStunsPushesAndLaunches()
        {
            var attacker = Party(0, 0, 1);
            var victim = Party(1, 1, -1);
            var spec = Spec();
            spec.Launcher = true;
            var hitstop = 3;
            var hit = HitRules.Apply(spec, false, ref attacker, ref victim, ref hitstop);

            Assert.AreEqual(SimEventKind.Hit, hit.Kind);
            Assert.AreEqual(0, hit.Slot);
            Assert.AreEqual(1, hit.Other);
            Assert.AreEqual(2, hit.A);
            Assert.AreEqual(1, hit.B);
            Assert.AreEqual(40f, hit.X);
            Assert.AreEqual(460f, hit.Y);

            Assert.AreEqual(460f, victim.Health.Current);
            Assert.IsTrue(victim.Stun.PendingHit);
            Assert.AreEqual(14, victim.Stun.Ticks);
            Assert.AreEqual(HitLevel.Three, victim.Stun.Level);
            Assert.IsTrue(victim.Stun.OverridePose);
            Assert.AreEqual(5003u, victim.Stun.PoseOverride);
            Assert.AreEqual(new float2(2, 7), victim.Body.FreeVelocity);
            Assert.AreEqual(1, victim.Body.UngroundTicks);
            Assert.IsTrue(victim.Signals.TookHit);
            Assert.AreEqual(40f, victim.Signals.DamageTaken);

            Assert.AreEqual(new float2(-1, 0), attacker.Body.FreeVelocity);
            Assert.IsTrue(attacker.Signals.DealtHit);
            Assert.IsTrue(attacker.Move.Has(MoveFlags.HitConfirmed));
            Assert.AreEqual(8, hitstop);
        }

        [Test]
        public void BlockStunsAndPushesWithoutDamage()
        {
            var attacker = Party(0, 0, 1);
            var victim = Party(1, 1, -1);
            victim.Stun = new Stun { OverridePose = true, PoseOverride = 9 };
            var hitstop = 10;
            var blocked = HitRules.Apply(Spec(), true, ref attacker, ref victim, ref hitstop);

            Assert.AreEqual(SimEventKind.Blocked, blocked.Kind);
            Assert.AreEqual(2, blocked.A);
            Assert.AreEqual(500f, victim.Health.Current);
            Assert.IsTrue(victim.Stun.PendingBlock);
            Assert.IsFalse(victim.Stun.PendingHit);
            Assert.AreEqual(9, victim.Stun.Ticks);
            Assert.IsFalse(victim.Stun.OverridePose);
            Assert.AreEqual(new float2(1, 0), victim.Body.FreeVelocity);
            Assert.AreEqual(0, victim.Body.UngroundTicks);
            Assert.IsTrue(victim.Signals.BlockedHit);
            Assert.AreEqual(new float2(-3, 0), attacker.Body.FreeVelocity);
            Assert.IsTrue(attacker.Signals.WasBlocked);
            Assert.IsTrue(attacker.Move.Has(MoveFlags.HitConfirmed));
            Assert.AreEqual(10, hitstop, "the longer hitstop stays");
        }

        [Test]
        public void HitboxesAreLiveOnlyWhenEnabledAndActive()
        {
            var active = new MoveState { Phase = CombatPhase.Active };
            Assert.IsTrue(PoseBoxRules.HitboxesLive(new ActiveHit { Enabled = true }, active));
            Assert.IsFalse(PoseBoxRules.HitboxesLive(new ActiveHit(), active));
            Assert.IsFalse(PoseBoxRules.HitboxesLive(new ActiveHit { Enabled = true }, new MoveState { Phase = CombatPhase.Recovery }));
        }
    }
}
