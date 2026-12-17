using System;
using NUnit.Framework;
using Unity.Mathematics;
using Unwind.Content;

namespace Unwind.Sim.Tests.Moves
{
    /// <summary>The move interpreter, one instruction at a time, without a world.</summary>
    public class MoveProgramTests
    {
        const short Test = TestMoveSets.First;

        static MoveHarness Run(Action<MoveBuilder> script, string input = "5") => new MoveHarness(TestMoveSets.Script(script), input: input);

        [Test]
        public void PoseHoldsForItsTicksCountingTheStartTick()
        {
            using var h = Run(m => m.Pose(10, 3).Pose(11, 2));
            Assert.AreEqual("10Sx3 11Sx2", h.Trace(Test));
        }

        [Test]
        public void PoseOfZeroTicksStillShowsForOneTick()
        {
            using var h = Run(m => m.Pose(10, 0).Pose(11, 1));
            Assert.AreEqual("10Sx1 11Sx1", h.Trace(Test));
        }

        [Test]
        public void MoveEndsWhenTheScriptRunsOut()
        {
            using var h = Run(m => m.Pose(10, 2));
            h.Start(Test);
            Assert.IsFalse(h.Tick());
            Assert.IsTrue(h.Tick());
            Assert.AreEqual(-1, h.A.State.MoveId);
            Assert.AreEqual(Test, h.A.State.LastMoveId);
            Assert.AreEqual(CombatPhase.Neutral, h.A.State.Phase);
        }

        [Test]
        public void LoopRepeatsForever()
        {
            using var h = Run(m => m.Loop(l => l.Pose(1, 2).Pose(2, 1)));
            Assert.AreEqual("1Sx2 2Sx1 1Sx2 2Sx1 1Sx2", h.Trace(Test, 8));
        }

        [Test]
        public void LoopWithoutAPoseEndsTheMove()
        {
            using var h = Run(m => m.Loop(l => l.HaltMomentum()));
            h.Start(Test);
            Assert.AreEqual(-1, h.A.State.MoveId);
        }

        [Test]
        public void PoseLengthFromAStat()
        {
            using var h = Run(m => m.Pose(5, MoveStat.AirBackDashTicks));
            Assert.AreEqual($"5Sx{Redeemer.Stats.AirBackDashTicks}", h.Trace(Test));
        }

        [Test]
        public void PoseLengthFromThePendingStun()
        {
            using var h = Run(m => m.Pose(5, MoveOperand.StunTicks(-4)));
            h.Env.Stun.Ticks = 11;
            Assert.AreEqual("5Sx7", h.Trace(Test));
        }

        [Test]
        public void PoseByHitLevelMovesOneCollectionPerLevel()
        {
            using var h = Run(m => m.Pose(PoseRef.Damage(1), 1).Pose(PoseRef.Block(), 1));
            h.Env.Stun.Level = HitLevel.Three;
            Assert.AreEqual("5201Sx1 5700Sx1", h.Trace(Test));
        }

        [Test]
        public void PoseFromTheStunOverride()
        {
            using var h = Run(m => m.Pose(PoseRef.StunOverride, 2));
            h.Env.Stun.PoseOverride = 1234;
            Assert.AreEqual("1234Sx2", h.Trace(Test));
        }

        [TestCase(false, 3, 3u)]
        [TestCase(true, 3, 1u)]
        [TestCase(false, 2, 2u)]
        public void BranchesOnTheStun(bool overridePose, int stunTicks, uint expectedPose)
        {
            using var h = Run(m => m
                .BranchIf(MoveCondition.StunPoseOverride, "override")
                .BranchIf(MoveCondition.StunTicksAtMost, "short", 2)
                .Pose(3, 1).End()
                .Label("override").Pose(1, 1).End()
                .Label("short").Pose(2, 1));
            h.Env.Stun.OverridePose = overridePose;
            h.Env.Stun.Ticks = stunTicks;
            h.Start(Test);
            Assert.AreEqual(expectedPose, h.A.State.PoseId);
        }

        [Test]
        public void StunTicksAtMostIsInclusive()
        {
            using var h = Run(m => m.BranchIf(MoveCondition.StunTicksAtMost, "short", 4).Pose(1, 1).End().Label("short").Pose(2, 1));
            h.Env.Stun.Ticks = 4;
            h.Start(Test);
            Assert.AreEqual(2u, h.A.State.PoseId);
        }

        [Test]
        public void PhasesFollowTheScriptFromStartup()
        {
            using var h = Run(m => m.Pose(1, 1).BeginActive().Pose(2, 1).BeginRecovery().Pose(3, 1));
            Assert.AreEqual("1Sx1 2Ax1 3Rx1", h.Trace(Test));
        }

        [Test]
        public void NeutralCommitStartsInNeutral()
        {
            using var h = new MoveHarness(TestMoveSets.Build(s => s.Move(Test, "T", MoveCategory.Movement).NeutralCommit().Pose(1, 1)));
            Assert.AreEqual("1Nx1", h.Trace(Test));
        }

        [Test]
        public void SetHitOffersTheSpecUnderANewIdAndClearHitWithdrawsIt()
        {
            var spec = new HitSpec { Damage = 12, Level = HitLevel.Two };
            using var h = Run(m => m.Hit(spec).Pose(1, 1).ClearHit().Pose(2, 1).Hit(spec).Pose(3, 1));
            h.Start(Test);
            Assert.IsTrue(h.A.Hit.Enabled);
            Assert.AreEqual(1u, h.A.Hit.HitId);
            Assert.AreEqual(12f, h.A.Hit.Spec.Damage);
            h.Tick();
            Assert.IsFalse(h.A.Hit.Enabled);
            h.Tick();
            Assert.AreEqual(2u, h.A.Hit.HitId);
        }

        [TestCase(1)]
        [TestCase(-1)]
        public void AddVelocityIsForwardInCharacterSpace(int facing)
        {
            using var h = Run(m => m.AddVelocity(2, 3).Pose(1, 1));
            h.A.Body.Facing = (sbyte)facing;
            h.A.Body.FreeVelocity = new float2(1, 1);
            h.Start(Test);
            Assert.AreEqual(new float2(1 + 2 * facing, 4), h.A.Body.FreeVelocity);
        }

        [TestCase("9", JumpKind.Forward, 4.65f)]
        [TestCase("7", JumpKind.Backward, -3.5f)]
        [TestCase("8", JumpKind.Neutral, 0f)]
        [TestCase("3", JumpKind.Neutral, 0f)]
        public void JumpKindFromTheEntryStickSetsTheJumpVelocity(string stick, JumpKind kind, float x)
        {
            using var h = Run(m => m.JumpKindFromEntry().AddJumpVelocity().Pose(1, 1), stick);
            h.Start(Test);
            Assert.AreEqual(kind, h.A.State.Jump);
            Assert.AreEqual(new float2(x, 6.5f), h.A.Body.FreeVelocity);
        }

        [Test]
        public void DriveStartsOnTheNextTickAndApproachesTheSpeed()
        {
            using var h = Run(m => m.Drive(4.5f, 120).Loop(l => l.Pose(1, 1)));
            h.Start(Test);
            Assert.AreEqual(0f, h.A.Body.FreeVelocity.x);
            h.Tick();
            Assert.AreEqual(2f, h.A.Body.FreeVelocity.x, 1e-5f);
            h.Tick();
            h.Tick();
            Assert.AreEqual(4.5f, h.A.Body.FreeVelocity.x, 1e-5f);
        }

        [Test]
        public void DriveIsMirroredByFacing()
        {
            using var h = Run(m => m.Drive(-3, 1000).Loop(l => l.Pose(1, 1)));
            h.A.Body.Facing = -1;
            h.Start(Test);
            h.Tick();
            Assert.AreEqual(3f, h.A.Body.FreeVelocity.x, 1e-5f);
        }

        [Test]
        public void ScaleVelocityEachTickFromTheNextTick()
        {
            using var h = Run(m => m.ScaleVelocityEachTick(0.5f).Pose(1, 3));
            h.A.Body.FreeVelocity = new float2(8, 1);
            h.Start(Test);
            h.Tick();
            h.Tick();
            Assert.AreEqual(new float2(2, 1), h.A.Body.FreeVelocity);
        }

        [Test]
        public void HaltMomentumZeroesFreeVelocity()
        {
            using var h = Run(m => m.HaltMomentum().Pose(1, 1));
            h.A.Body.FreeVelocity = new float2(3, -2);
            h.Start(Test);
            Assert.AreEqual(float2.zero, h.A.Body.FreeVelocity);
        }

        [Test]
        public void PhysicsOverridesHoldDuringTheMoveAndResetWhenItEnds()
        {
            using var h = Run(m => m.FrictionScale(2.8f).DisableGravity().Pose(1, 1).DisableFriction().Pose(2, 1).RestoreGravity().RestoreFriction().DisableGravity().Pose(3, 1));
            h.Start(Test);
            Assert.AreEqual(2.8f, h.A.Body.FrictionScale);
            Assert.IsTrue(h.A.Body.IgnoreGravity);
            h.Tick();
            Assert.IsTrue(h.A.Body.IgnoreFriction);
            h.Tick();
            Assert.IsFalse(h.A.Body.IgnoreFriction);
            Assert.AreEqual(1f, h.A.Body.FrictionScale);
            Assert.IsTrue(h.A.Body.IgnoreGravity);
            Assert.IsTrue(h.Tick());
            Assert.IsFalse(h.A.Body.IgnoreGravity, "a move that ends resets the overrides");
        }

        [Test]
        public void ForceUngroundAndPosture()
        {
            using var h = Run(m => m.ForceUnground(2).Become(Posture.Airborne).Pose(1, 1));
            h.Start(Test);
            Assert.AreEqual(2, h.A.Body.UngroundTicks);
            Assert.AreEqual(Posture.Airborne, h.A.State.Posture);
        }

        [Test]
        public void KaraWindowClosesOnTheThirdTickOrWhenTheScriptSaysSo()
        {
            using var h = Run(m => m.Pose(1, 10));
            h.Start(Test);
            Assert.IsTrue(h.A.State.Has(MoveFlags.KaraWindowOpen));
            h.Tick();
            h.Tick();
            Assert.IsTrue(h.A.State.Has(MoveFlags.KaraWindowOpen));
            h.Tick();
            Assert.IsFalse(h.A.State.Has(MoveFlags.KaraWindowOpen));

            using var closed = Run(m => m.CloseKaraWindow().Pose(1, 10));
            closed.Start(Test);
            Assert.IsFalse(closed.A.State.Has(MoveFlags.KaraWindowOpen));
        }

        [Test]
        public void StartResetsTheMoveFlagsButKeepsTurning()
        {
            using var h = Run(m => m.EnableIasa().Pose(1, 1));
            h.A.State.Flags = MoveFlags.HitConfirmed | MoveFlags.TurningEnabled;
            h.A.Hit.Enabled = true;
            h.Start(Test);
            Assert.AreEqual(MoveFlags.TurningEnabled | MoveFlags.KaraWindowOpen | MoveFlags.Iasa, h.A.State.Flags);
        }

        [Test]
        public void AirActionsAreUsedAndReset()
        {
            using var h = Run(m => m.UseAirAction().Pose(1, 1).ResetAirActions().Pose(2, 1));
            h.Start(Test);
            Assert.AreEqual(1, h.A.State.AirActionsUsed);
            h.Tick();
            Assert.AreEqual(0, h.A.State.AirActionsUsed);
        }

        [Test]
        public void SoundOnHitPlaysOnlyForAHitDealt()
        {
            using var h = Run(m => m.SoundOnHit(3).Pose(1, 5));
            h.Start(Test);
            Assert.AreEqual(-1, MoveReactions.OnHitConnected(ref h.A, new HitSignals { WasBlocked = true }));
            Assert.IsTrue(h.A.State.Has(MoveFlags.HitConfirmed));
            Assert.AreEqual(3, MoveReactions.OnHitConnected(ref h.A, new HitSignals { DealtHit = true }));
        }

        [Test]
        public void LandingStartsTheLandMove()
        {
            using var h = Run(m => m.OnLandStart((short)CommonMove.JumpLand).Pose(1, 5));
            h.Start(Test);
            Assert.IsTrue(MoveReactions.OnLanded(ref h.A, ref h.Set, h.Env));
            Assert.AreEqual((int)CommonMove.JumpLand, h.A.State.MoveId);
        }

        [Test]
        public void LandingWithoutALandMoveOnlyRecordsIt()
        {
            using var h = Run(m => m.WaitForLanding(7).Pose(8, 1));
            h.Start(Test);
            h.Tick();
            Assert.AreEqual(7u, h.A.State.PoseId);
            Assert.IsFalse(MoveReactions.OnLanded(ref h.A, ref h.Set, h.Env));
            h.Tick();
            Assert.AreEqual(8u, h.A.State.PoseId);
        }

        [Test]
        public void EndOnReleaseOfTheEntryButton()
        {
            using var h = Run(m => m.EndOnRelease().Loop(l => l.Pose(1, 1)), "5+L");
            MoveLifecycle.Start(ref h.A, ref h.Set, new MoveChoice { MoveId = Test, EntryButtons = Buttons.Light }, h.Env);
            Assert.IsFalse(h.Tick());
            h.Input("5+L 5");
            Assert.IsTrue(h.Tick());
        }

        [Test]
        public void EndOnLeavingTheEntryDirection()
        {
            using var h = Run(m => m.EndOnRelease().Loop(l => l.Pose(1, 1)), "6 6");
            MoveLifecycle.Start(ref h.A, ref h.Set, new MoveChoice { MoveId = Test, EntryDirection = Direction.Forward }, h.Env);
            Assert.IsFalse(h.Tick());
            h.Input("6 3");
            Assert.IsTrue(h.Tick());
        }
    }
}
