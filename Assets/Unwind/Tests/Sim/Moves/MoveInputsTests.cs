using NUnit.Framework;
using Unity.Entities;
using Unwind.Sim.Tests.Input;

namespace Unwind.Sim.Tests.Moves
{
    /// <summary>Input entries: OR of AND, specificity, anchors.</summary>
    public class MoveInputsTests
    {
        const short Move = TestMoveSets.First;

        BlobAssetReference<MoveSetBlob> _set;

        [OneTimeSetUp]
        public void Build() => _set = TestMoveSets.Build(set => set.Move(Move, "M", MoveCategory.Normal)
            .Input(Motion.None, Buttons.Heavy)
            .Input((Motion.HeldAnyForward, Buttons.Heavy), (Motion.DisallowAnyUp, Buttons.None))
            .Input(Motion.QuarterForward, Buttons.Heavy)
            .Pose(1, 1));

        [OneTimeTearDown]
        public void Dispose() => _set.Dispose();

        ref MoveDef Def => ref _set.Value.Moves[Move];

        int Best(string input)
        {
            using var history = History.Of(input);
            return MoveInputs.BestEntry(ref Def, history.View);
        }

        [Test]
        public void ScoresAndAnchorsAreComputedWhenBuilt()
        {
            Assert.AreEqual((1, Buttons.Heavy, Motion.None), (Def.Inputs[0].Score, Def.Inputs[0].AnchorButtons, Def.Inputs[0].AnchorMotion));
            Assert.AreEqual((16, Buttons.Heavy, Motion.HeldAnyForward), (Def.Inputs[1].Score, Def.Inputs[1].AnchorButtons, Def.Inputs[1].AnchorMotion));
            Assert.AreEqual(21, Def.Inputs[2].Score);
        }

        [TestCase("5+H", 0)]
        [TestCase("6+H", 1)]
        [TestCase("9+H", 0)]
        [TestCase("2 3 6+H", 2)]
        [TestCase("5", -1)]
        public void TheMostSpecificMatchingEntryWins(string input, int entry) => Assert.AreEqual(entry, Best(input));

        [Test]
        public void ConstrainedEntryNeedsEveryCondition()
        {
            using var history = History.Of("9+H");
            Assert.IsFalse(MoveInputs.Matches(ref Def.Inputs[1], history.View));
        }

        [Test]
        public void AMoveWithoutInputsNeverMatches()
        {
            using var history = History.Of("5");
            Assert.AreEqual(-1, MoveInputs.BestEntry(ref _set.Value.Moves[(int)CommonMove.Hitstun], history.View));
        }
    }
}
