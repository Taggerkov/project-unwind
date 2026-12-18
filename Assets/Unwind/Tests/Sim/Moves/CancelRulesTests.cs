using NUnit.Framework;
using Unity.Entities;
using Unwind.Content;

namespace Unwind.Sim.Tests.Moves
{
    /// <summary>Move entry and the cancel rules, one by one.</summary>
    public class CancelRulesTests
    {
        const short Jab = TestMoveSets.First;
        const short Special = Jab + 1;
        const short FollowUp = Jab + 2;
        const short Run = Jab + 3;
        const short Super = Jab + 4;
        const short AirDash = Jab + 5;
        const short Heavy = Jab + 6;
        const short LowJab = Jab + 7;

        BlobAssetReference<MoveSetBlob> _set;
        MoveHarness _h;

        [OneTimeSetUp]
        public void BuildSet() => _set = TestMoveSets.Build(set =>
        {
            set.Move(Jab, "Jab", MoveCategory.Normal).Input(Motion.None, Buttons.Light).GatlingInto(FollowUp, Jab).Pose(1, 20);
            set.Move(Special, "Special", MoveCategory.Special).Input(Motion.QuarterBack, Buttons.Light).Pose(2, 20);
            set.Move(FollowUp, "FollowUp", MoveCategory.Special).FollowUp().Input(Motion.None, Buttons.Medium).Pose(3, 20);
            set.Move(Run, "Run", MoveCategory.Movement).Input(Motion.DoubleTap6).Pose(4, 20);
            set.Move(Super, "Super", MoveCategory.Overdrive).Input(Motion.None, Buttons.Unique).Pose(5, 20);
            set.Move(AirDash, "AirDash", MoveCategory.Movement).From(Posture.Airborne).RequiresAirAction().Input(Motion.DoubleTap6).Pose(6, 20);
            set.Move(Heavy, "Heavy", MoveCategory.Normal).Input(Motion.None, Buttons.Heavy).WhiffCancelInto(Run).Pose(7, 20);
            set.Move(LowJab, "LowJab", MoveCategory.Normal).From(Posture.Crouching).Input(Motion.None, Buttons.Light).Pose(8, 20);
        });

        [OneTimeTearDown]
        public void DisposeSet() => _set.Dispose();

        [SetUp]
        public void SetUp() => _h = new MoveHarness(_set, ownsSet: false);

        [TearDown]
        public void TearDown() => _h.Dispose();

        int Choose(string input)
        {
            _h.Input(input);
            return _h.Choose().MoveId;
        }

        /// <summary>Starts <paramref name="move"/> and lets it run past the kara window.</summary>
        void Running(short move, int ticks = 3)
        {
            _h.Start(move);
            for (var i = 0; i < ticks; i++) _h.Tick();
        }

        [Test]
        public void EntryPrefersCombatMovesOverCommonMoves() => Assert.AreEqual(Jab, Choose("5+L"));

        [Test]
        public void EntryFallsBackToCommonMoves()
        {
            Assert.AreEqual((int)CommonMove.Stand, Choose("5"));
            Assert.AreEqual((int)CommonMove.ForwardWalk, Choose("6"));
        }

        [Test]
        public void HigherSpecificityWins() => Assert.AreEqual(Special, Choose("2 1 4+L"));

        [Test]
        public void EqualScoresGoToTheLowerId() => Assert.AreEqual(Jab, Choose("5+LH"));

        [Test]
        public void FollowUpsAreNotEnteredFromInput() => Assert.AreEqual((int)CommonMove.Stand, Choose("5+M"));

        [Test]
        public void PostureGatesEntry()
        {
            _h.A.State.Posture = Posture.Crouching;
            Assert.AreEqual(LowJab, Choose("5+L"));
        }

        [Test]
        public void AirActionGatesEntry()
        {
            _h.A.State.Posture = Posture.Airborne;
            Assert.AreEqual(AirDash, Choose("6 5 6"));
            _h.A.State.AirActionsUsed = 1;
            Assert.AreNotEqual(AirDash, Choose("6 5 6"));
        }

        [Test]
        public void StunGatesEntry()
        {
            _h.A.State.Phase = CombatPhase.Hitstun;
            Assert.AreEqual(-1, Choose("5+L"));
        }

        [Test]
        public void NeutralCommitGivesWayToAnotherCommonMoveButDoesNotRestart()
        {
            _h.Start((short)CommonMove.Stand);
            Assert.AreEqual((int)CommonMove.ForwardWalk, Choose("6"));
            Assert.AreEqual(-1, Choose("5"));
        }

        [Test]
        public void NeutralCommitGivesWayToCombatMoves()
        {
            _h.Start((short)CommonMove.ForwardWalk);
            Assert.AreEqual(Jab, Choose("6+L"));
        }

        [Test]
        public void ActiveCommitHoldsWithoutACancelRule()
        {
            Running(Jab);
            Assert.AreEqual(-1, Choose("2 1 4+L"));
        }

        [Test]
        public void KaraCancelIntoAHigherCategoryInsideTheWindow()
        {
            Running(Jab, 1);
            Assert.AreEqual(Special, Choose("2 1 4+L"));
            _h.Tick();
            _h.Tick();
            Assert.AreEqual(-1, Choose("2 1 4+L"), "the window closed on the third tick");
        }

        [Test]
        public void KaraCancelIntoTheSameCategory()
        {
            Running(Jab, 1);
            Assert.AreEqual(Heavy, Choose("5+H"));
        }

        [Test]
        public void KaraCancelIsRefusedWhenTheRunningMoveWinsTheInput()
        {
            Running(Jab, 1);
            Assert.AreEqual(-1, Choose("5+LH"), "Jab ties with Heavy and comes first, so nothing replaces it");
        }

        [Test]
        public void OverdriveDoesNotKaraIntoOverdrive()
        {
            Running(Super, 1);
            Assert.AreEqual(-1, Choose("5+U"));
        }

        [Test]
        public void IasaCancelsIntoAnyCombatMove()
        {
            Running(Jab);
            _h.A.State.Set(MoveFlags.Iasa, true);
            Assert.AreEqual(Heavy, Choose("5+H"));
        }

        [Test]
        public void GatlingNeedsAConnectedHit()
        {
            Running(Jab);
            Assert.AreEqual(-1, Choose("5+M"));
            _h.A.State.Set(MoveFlags.HitConfirmed, true);
            Assert.AreEqual(FollowUp, Choose("5+M"), "the whitelist allows follow-ups");
        }

        [Test]
        public void GatlingIntoItself()
        {
            Running(Jab);
            _h.A.State.Set(MoveFlags.HitConfirmed, true);
            Assert.AreEqual(Jab, Choose("5+L"));
        }

        [Test]
        public void GatlingLadderReachesHigherCategoriesOnly()
        {
            Running(Jab);
            _h.A.State.Set(MoveFlags.HitConfirmed, true);
            Assert.AreEqual(Special, Choose("2 1 4+L"));
            Assert.AreEqual(Super, Choose("5+U"));
            Assert.AreEqual(-1, Choose("5+H"), "same category, not whitelisted");
        }

        [Test]
        public void WhiffCancelOnlyFromRecoveryWithoutAConnection()
        {
            Running(Heavy);
            Assert.AreEqual(-1, Choose("6 5 6"), "startup");
            _h.A.State.Phase = CombatPhase.Recovery;
            Assert.AreEqual(Run, Choose("6 5 6"));
            _h.A.State.Set(MoveFlags.HitConfirmed, true);
            Assert.AreEqual(-1, Choose("6 5 6"), "a connected hit uses gatlings instead");
        }

        [Test]
        public void LadderMasks()
        {
            Assert.AreEqual(0u, CancelRules.Ladder(MoveCategory.Neutral));
            Assert.AreEqual(MoveCandidates.Mask(MoveCategory.Normal) | MoveCandidates.Mask(MoveCategory.Special) | MoveCandidates.Mask(MoveCategory.Overdrive),
                CancelRules.Ladder(MoveCategory.Movement));
            Assert.AreEqual(MoveCandidates.Mask(MoveCategory.Overdrive), CancelRules.Ladder(MoveCategory.Special));
            Assert.AreEqual(0u, CancelRules.Ladder(MoveCategory.Overdrive));
        }
    }
}
