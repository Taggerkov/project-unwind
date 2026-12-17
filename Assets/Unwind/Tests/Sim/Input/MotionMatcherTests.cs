using NUnit.Framework;

namespace Unwind.Sim.Tests.Input
{
    /// <summary>
    /// <see cref="MotionMatcher.Matches"/> by motion family. Scripts are character space, oldest tick
    /// first; every case runs facing right and facing left.
    /// </summary>
    public class MotionMatcherTests
    {
        static void AssertMatch(Motion motion, Buttons buttons, string script, bool expected)
        {
            foreach (sbyte facing in new sbyte[] { 1, -1 })
            {
                using var history = History.Of(script, facing);
                Assert.AreEqual(expected, MotionMatcher.Matches(history.View, motion, buttons),
                    $"{motion} {buttons} over \"{script}\" facing {facing}");
            }
        }

        [TestCase(Motion.None, Buttons.None, "5", true)]
        [TestCase(Motion.None, Buttons.None, "", true)]
        [TestCase(Motion.None, Buttons.Light, "5+L", true)]
        [TestCase(Motion.None, Buttons.Light, "5", false)]
        [TestCase(Motion.None, Buttons.Light, "5+M", false)]
        public void None(Motion motion, Buttons buttons, string script, bool expected) =>
            AssertMatch(motion, buttons, script, expected);

        [TestCase(Motion.Held4, "4", true)]
        [TestCase(Motion.Held4, "1", false)]
        [TestCase(Motion.Held6, "6", true)]
        [TestCase(Motion.Held6, "9", false)]
        [TestCase(Motion.Held2, "2", true)]
        [TestCase(Motion.Held2, "3", false)]
        [TestCase(Motion.Held8, "8", true)]
        [TestCase(Motion.Held8, "5", false)]
        [TestCase(Motion.HeldAnyBack, "4", true)]
        [TestCase(Motion.HeldAnyBack, "1", true)]
        [TestCase(Motion.HeldAnyBack, "7", true)]
        [TestCase(Motion.HeldAnyBack, "6", false)]
        [TestCase(Motion.HeldAnyForward, "3", true)]
        [TestCase(Motion.HeldAnyForward, "9", true)]
        [TestCase(Motion.HeldAnyForward, "2", false)]
        [TestCase(Motion.HeldAnyDown, "1", true)]
        [TestCase(Motion.HeldAnyDown, "3", true)]
        [TestCase(Motion.HeldAnyDown, "4", false)]
        [TestCase(Motion.HeldAnyUp, "7", true)]
        [TestCase(Motion.HeldAnyUp, "8", true)]
        [TestCase(Motion.HeldAnyUp, "6", false)]
        [TestCase(Motion.Held6, "4 6", true)]
        [TestCase(Motion.Held6, "6 4", false)]
        public void HeldWithoutButton(Motion motion, string script, bool expected) =>
            AssertMatch(motion, Buttons.None, script, expected);

        [TestCase(Motion.Held2, Buttons.Light, "2+L", true)]
        [TestCase(Motion.Held2, Buttons.Light, "2+L 5+L", true)]
        [TestCase(Motion.Held2, Buttons.Light, "2 5+L", false)]
        [TestCase(Motion.HeldAnyForward, Buttons.Heavy, "3+H", true)]
        [TestCase(Motion.HeldAnyForward, Buttons.Heavy, "9+H 5+H*3", true)]
        [TestCase(Motion.HeldAnyForward, Buttons.Heavy, "9+H 5+H*4", false)]
        public void HeldAtThePress(Motion motion, Buttons buttons, string script, bool expected) =>
            AssertMatch(motion, buttons, script, expected);

        [TestCase(Motion.DisallowAnyBack, Buttons.None, "5", true)]
        [TestCase(Motion.DisallowAnyBack, Buttons.None, "1", false)]
        [TestCase(Motion.DisallowAnyBack, Buttons.None, "7", false)]
        [TestCase(Motion.DisallowAnyForward, Buttons.None, "4", true)]
        [TestCase(Motion.DisallowAnyForward, Buttons.None, "3", false)]
        [TestCase(Motion.DisallowAnyDown, Buttons.None, "6", true)]
        [TestCase(Motion.DisallowAnyDown, Buttons.None, "2", false)]
        [TestCase(Motion.DisallowAnyUp, Buttons.None, "6", true)]
        [TestCase(Motion.DisallowAnyUp, Buttons.None, "9", false)]
        [TestCase(Motion.DisallowAnyUp, Buttons.None, "8", false)]
        [TestCase(Motion.DisallowAnyUp, Buttons.Heavy, "6+H", true)]
        [TestCase(Motion.DisallowAnyUp, Buttons.Heavy, "9+H", false)]
        [TestCase(Motion.DisallowAnyUp, Buttons.Heavy, "9+H 6+H", false)]
        [TestCase(Motion.DisallowAnyUp, Buttons.Heavy, "6", false)]
        public void Disallow(Motion motion, Buttons buttons, string script, bool expected) =>
            AssertMatch(motion, buttons, script, expected);

        [TestCase("5+L", true)]
        [TestCase("5 5+L*2", true)]
        [TestCase("5 5+L*4", true)]
        [TestCase("5 5+L*5", false)]
        [TestCase("5+L 5*3", true)]
        [TestCase("5+L 5*4", false)]
        [TestCase("5+L 5 5+L", true)]
        public void ButtonLeniency(string script, bool expected) =>
            AssertMatch(Motion.None, Buttons.Light, script, expected);

        [TestCase("5+MH", true)]
        [TestCase("5+M 5+MH", true)]
        [TestCase("5+M 5+H", false)]
        [TestCase("5+MH*4", true)]
        [TestCase("5+MH*5", false)]
        [TestCase("5+M*10 5+MH 5+MH*3", true)]
        [TestCase("5+M*10 5+MH 5+MH*4", false)]
        public void ButtonCombinationCountsFromItsCompletion(string script, bool expected) =>
            AssertMatch(Motion.None, Buttons.Medium | Buttons.Heavy, script, expected);

        [TestCase(Motion.QuarterForward, "2 3 6+L", true)]
        [TestCase(Motion.QuarterForward, "1 3 6+L", true)]
        [TestCase(Motion.QuarterForward, "2 6+L", false)]
        [TestCase(Motion.QuarterForward, "2 3+L", false)]
        [TestCase(Motion.QuarterForward, "6 3 2+L", false)]
        [TestCase(Motion.QuarterForward, "2 3 6 5+L", true)]
        [TestCase(Motion.QuarterForward, "2 1 4+L", false)]
        [TestCase(Motion.QuarterBack, "2 1 4+L", true)]
        [TestCase(Motion.QuarterBack, "3 1 4+L", true)]
        [TestCase(Motion.QuarterBack, "2 3 6+L", false)]
        [TestCase(Motion.DragonPunch, "6 2 3+L", true)]
        [TestCase(Motion.DragonPunch, "6 2 6+L", true)]
        [TestCase(Motion.DragonPunch, "6 3 3+L", false)]
        [TestCase(Motion.DragonPunch, "4 2 1+L", false)]
        [TestCase(Motion.ReverseDragonPunch, "4 2 1+L", true)]
        [TestCase(Motion.ReverseDragonPunch, "4 2 4+L", true)]
        [TestCase(Motion.ReverseDragonPunch, "6 2 3+L", false)]
        [TestCase(Motion.HalfForward, "4 1 2 3 6+L", true)]
        [TestCase(Motion.HalfForward, "4 2 6+L", false)]
        [TestCase(Motion.HalfForward, "4 4 2 6+L", true)]
        [TestCase(Motion.HalfForward, "2 3 6+L", false)]
        [TestCase(Motion.HalfBack, "6 3 2 1 4+L", true)]
        [TestCase(Motion.HalfBack, "6 2 4+L", false)]
        [TestCase(Motion.HalfBack, "6 6 2 4+L", true)]
        [TestCase(Motion.HalfBack, "2 1 4+L", false)]
        public void Sequences(Motion motion, string script, bool expected) =>
            AssertMatch(motion, Buttons.Light, script, expected);

        [TestCase("2 3 6 5*17 5+L", true)]
        [TestCase("2 3 6 5*18 5+L", false)]
        [TestCase("2 3 6+L 5+L*3", true)]
        [TestCase("2 3 6+L 5+L*4", false)]
        public void SequenceWindow(string script, bool expected) =>
            AssertMatch(Motion.QuarterForward, Buttons.Light, script, expected);

        [TestCase(Motion.QuarterForward, "2 3 6", true)]
        [TestCase(Motion.QuarterForward, "2 3 6 5", true)]
        [TestCase(Motion.DragonPunch, "6 2 3", true)]
        [TestCase(Motion.HalfBack, "6 2 3", false)]
        public void SequencesWithoutButton(Motion motion, string script, bool expected) =>
            AssertMatch(motion, Buttons.None, script, expected);

        [TestCase(Motion.Charge46, "4*30 6+L", true)]
        [TestCase(Motion.Charge46, "4*29 6+L", false)]
        [TestCase(Motion.Charge46, "1*15 7*15 3+L", true)]
        [TestCase(Motion.Charge46, "4*30 5+L", false)]
        [TestCase(Motion.Charge46, "4*30 5*8 6+L", true)]
        [TestCase(Motion.Charge46, "4*30 5*9 6+L", false)]
        [TestCase(Motion.Charge46, "4*30 6 6+L", true)]
        [TestCase(Motion.Charge46, "4*30 6+L 5+L*3", true)]
        [TestCase(Motion.Charge46, "4*30 6+L 5+L*4", false)]
        [TestCase(Motion.Charge46, "4*15 5 4*15 6+L", false)]
        [TestCase(Motion.Charge64, "6*30 4+L", true)]
        [TestCase(Motion.Charge64, "4*30 6+L", false)]
        [TestCase(Motion.Charge28, "2*30 8+L", true)]
        [TestCase(Motion.Charge28, "1*30 9+L", true)]
        [TestCase(Motion.Charge28, "2*29 8+L", false)]
        [TestCase(Motion.Charge82, "8*30 2+L", true)]
        [TestCase(Motion.Charge82, "8*30 6+L", false)]
        public void Charge(Motion motion, string script, bool expected) =>
            AssertMatch(motion, Buttons.Light, script, expected);

        [TestCase("4*30 6", true)]
        [TestCase("4*29 6", false)]
        [TestCase("4*30 5*8 6", true)]
        [TestCase("4*30 5*9 6", false)]
        public void ChargeWithoutButton(string script, bool expected) =>
            AssertMatch(Motion.Charge46, Buttons.None, script, expected);

        [TestCase("6 3 2 1 4 7 8+L", true)]
        [TestCase("8 6 2 4+L", true)]
        [TestCase("9 1+L", true)]
        [TestCase("6 3 2 1 4+L", false)]
        [TestCase("8 5*17 6 2 4+L", true)]
        [TestCase("8 5*18 6 2 4+L", false)]
        public void FullCircle(string script, bool expected) =>
            AssertMatch(Motion.FullCircle, Buttons.Light, script, expected);

        [TestCase(Motion.DoubleTap6, "6 5 6", true)]
        [TestCase(Motion.DoubleTap6, "6*5 5*3 6", true)]
        [TestCase(Motion.DoubleTap6, "6 5 6 6", false)]
        [TestCase(Motion.DoubleTap6, "6 4 6", false)]
        [TestCase(Motion.DoubleTap6, "6 5 3", false)]
        [TestCase(Motion.DoubleTap6, "3 5 6", false)]
        [TestCase(Motion.DoubleTap6, "6", false)]
        [TestCase(Motion.DoubleTap6, "6 5*13 6", true)]
        [TestCase(Motion.DoubleTap6, "6 5*14 6", false)]
        [TestCase(Motion.DoubleTap4, "4 5 4", true)]
        [TestCase(Motion.DoubleTap4, "6 5 6", false)]
        [TestCase(Motion.DoubleTap2, "2 5 2", true)]
        [TestCase(Motion.DoubleTap8, "8 5 8", true)]
        [TestCase(Motion.DoubleTap8, "8 5 2", false)]
        public void DoubleTapWithoutButton(Motion motion, string script, bool expected) =>
            AssertMatch(motion, Buttons.None, script, expected);

        [TestCase("6 5 6+L", true)]
        [TestCase("6 5 6 5+L", true)]
        [TestCase("6 5 6*3 5+L", true)]
        [TestCase("6 5*10 6 5+L", true)]
        [TestCase("6 5*11 6 5+L", false)]
        [TestCase("6 4 6+L", false)]
        [TestCase("6+L", false)]
        public void DoubleTapWithButton(string script, bool expected) =>
            AssertMatch(Motion.DoubleTap6, Buttons.Light, script, expected);
    }
}
