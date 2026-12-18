using NUnit.Framework;

namespace Unwind.Sim.Tests.Input
{
    /// <summary>The queries of <see cref="MotionMatcher"/> other than Matches.</summary>
    public class MotionQueryTests
    {
        [TestCase(Buttons.Light, "5+L 5", true)]
        [TestCase(Buttons.Light, "5+L 5+L", false)]
        [TestCase(Buttons.Light, "5+L 5 5", false)]
        [TestCase(Buttons.Light, "5 5", false)]
        [TestCase(Buttons.Light, "5+LM 5+M", true)]
        [TestCase(Buttons.Guard, "5+G 5", true)]
        [TestCase(Buttons.Medium | Buttons.Heavy, "5+MH 5", true)]
        [TestCase(Buttons.Medium | Buttons.Heavy, "5+MH 5+H", false)]
        [TestCase(Buttons.None, "5+L 5", false)]
        public void Released(Buttons buttons, string script, bool expected)
        {
            using var history = History.Of(script);
            Assert.AreEqual(expected, MotionMatcher.Released(history.View, buttons));
        }

        [TestCase(Direction.Forward, "6 5", true)]
        [TestCase(Direction.Forward, "6 3", true)]
        [TestCase(Direction.Forward, "6 6", false)]
        [TestCase(Direction.Forward, "5 6", false)]
        [TestCase(Direction.Back, "4 5", true)]
        [TestCase(Direction.Down, "2", false)]
        public void Left(Direction direction, string script, bool expected)
        {
            foreach (sbyte facing in new sbyte[] { 1, -1 })
            {
                using var history = History.Of(script, facing);
                Assert.AreEqual(expected, MotionMatcher.Left(history.View, direction), $"facing {facing}");
            }
        }

        [TestCase(Motion.None, Buttons.None, 0)]
        [TestCase(Motion.None, Buttons.Light, 1)]
        [TestCase(Motion.Held6, Buttons.None, 10)]
        [TestCase(Motion.HeldAnyDown, Buttons.Heavy, 11)]
        [TestCase(Motion.DisallowAnyUp, Buttons.None, 5)]
        [TestCase(Motion.DoubleTap4, Buttons.None, 15)]
        [TestCase(Motion.QuarterForward, Buttons.Light, 21)]
        [TestCase(Motion.ReverseDragonPunch, Buttons.Unique, 21)]
        [TestCase(Motion.Charge28, Buttons.Medium, 26)]
        [TestCase(Motion.HalfBack, Buttons.Light | Buttons.Medium, 32)]
        [TestCase(Motion.FullCircle, Buttons.Medium | Buttons.Heavy | Buttons.Ability, 43)]
        public void Specificity(Motion motion, Buttons buttons, int expected) =>
            Assert.AreEqual(expected, MotionMatcher.Specificity(motion, buttons));

        [TestCase(Motion.None, Direction.Neutral)]
        [TestCase(Motion.Held4, Direction.Back)]
        [TestCase(Motion.Held8, Direction.Up)]
        [TestCase(Motion.HeldAnyBack, Direction.Neutral)]
        [TestCase(Motion.DisallowAnyUp, Direction.Neutral)]
        [TestCase(Motion.QuarterForward, Direction.Forward)]
        [TestCase(Motion.QuarterBack, Direction.Back)]
        [TestCase(Motion.DragonPunch, Direction.DownForward)]
        [TestCase(Motion.ReverseDragonPunch, Direction.DownBack)]
        [TestCase(Motion.HalfForward, Direction.Forward)]
        [TestCase(Motion.HalfBack, Direction.Back)]
        [TestCase(Motion.Charge46, Direction.Forward)]
        [TestCase(Motion.Charge64, Direction.Back)]
        [TestCase(Motion.Charge28, Direction.Up)]
        [TestCase(Motion.Charge82, Direction.Down)]
        [TestCase(Motion.DoubleTap2, Direction.Down)]
        [TestCase(Motion.DoubleTap6, Direction.Forward)]
        [TestCase(Motion.FullCircle, Direction.UpBack)]
        public void EntryDirection(Motion motion, Direction expected)
        {
            foreach (sbyte facing in new sbyte[] { 1, -1 })
            {
                using var history = History.Of("7", facing);
                Assert.AreEqual(expected, MotionMatcher.EntryDirection(history.View, motion), $"facing {facing}");
            }
        }

        [TestCase(Motion.None, false)]
        [TestCase(Motion.DisallowAnyBack, false)]
        [TestCase(Motion.DisallowAnyUp, false)]
        [TestCase(Motion.Held2, true)]
        [TestCase(Motion.HeldAnyUp, true)]
        [TestCase(Motion.Charge46, true)]
        [TestCase(Motion.FullCircle, true)]
        [TestCase(Motion.DoubleTap8, true)]
        public void IsPositive(Motion motion, bool expected) =>
            Assert.AreEqual(expected, MotionMatcher.IsPositive(motion));
    }
}
