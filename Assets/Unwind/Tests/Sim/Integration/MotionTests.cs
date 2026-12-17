using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Unwind.Content;

namespace Unwind.Sim.Tests.Integration
{
    /// <summary>
    /// Every motion no other full-simulation test uses, charge inputs among them, recognised from
    /// controller input in both facings: a test move bound to the motion with Unique starts on the tick
    /// of the press for player one (facing right) and for player two (facing left, mirrored input), and
    /// near misses do not start it. Scripts are written for player one: 6 is forward.
    /// </summary>
    public class MotionTests
    {
        const short Probe = TestFighter.First;

        /// <summary>
        /// A motion, an input that gives it, and inputs that come close but do not; for a motion that names
        /// a side, those include the input of the other facing.
        /// </summary>
        public readonly struct Case
        {
            public readonly Motion Motion;
            public readonly string Given;
            public readonly string[] Missed;

            public Case(Motion motion, string given, params string[] missed)
            {
                Motion = motion;
                Given = given;
                Missed = missed;
            }

            public override string ToString() => Motion.ToString();
        }

        static readonly Case[] Cases =
        {
            new(Motion.Held2, "2 2+U", "1+U", "3+U"),
            new(Motion.Held8, "8+U", "9+U"),
            new(Motion.HeldAnyBack, "1+U", "2+U", "3+U"),
            new(Motion.HeldAnyForward, "3+U", "2+U", "1+U"),
            new(Motion.DisallowAnyBack, "6+U", "4+U", "1+U"),
            new(Motion.DisallowAnyForward, "4+U", "6+U", "3+U"),
            new(Motion.Charge46, "4*30 6+U", "4*29 6+U", "4*30 5 4+U", "6*30 4+U"),
            new(Motion.Charge64, "6*30 4+U", "6*29 4+U", "4*30 6+U"),
            new(Motion.Charge28, "2*30 8+U", "2*29 8+U"),
            new(Motion.Charge82, "8*30 2+U", "8*29 2+U"),
            new(Motion.QuarterForward, "2 3 6+U", "2 6+U", "2 1 4+U"),
            new(Motion.DragonPunch, "6 2 3+U", "2 3 6+U", "4 2 1+U"),
            new(Motion.ReverseDragonPunch, "4 2 1+U", "2 1 4+U", "6 2 3+U"),
            new(Motion.HalfForward, "4 1 2 3 6+U", "2 3 6+U", "6 3 2 1 4+U"),
            new(Motion.HalfBack, "6 3 2 1 4+U", "2 1 4+U", "4 1 2 3 6+U"),
            new(Motion.FullCircle, "6 2 4 8+U", "6 2 4+U"),
            new(Motion.DoubleTap2, "2 5 2+U", "2 2+U"),
            new(Motion.DoubleTap8, "8 5 8+U", "8 8+U"),
        };

        static IEnumerable<Case> AllCases() => Cases;

        /// <summary>Charge timing at its bounds: 30 ticks of charge, then at most eight ticks of other directions before the release.</summary>
        static IEnumerable<TestCaseData> ChargeBounds()
        {
            yield return new TestCaseData("4*30 5*8 6+U", true).SetName("ChargeReleasedEightTicksLate");
            yield return new TestCaseData("4*30 5*9 6+U", false).SetName("ChargeReleasedNineTicksLate");
            yield return new TestCaseData("4*30 2*8 6+U", true).SetName("ChargeThenDownForEightTicks");
            yield return new TestCaseData("4*15 5 4*15 6+U", false).SetName("ChargeBrokenInTheMiddle");
        }

        [Test]
        public void EveryMotionWithoutAFullSimulationTestIsCovered()
        {
            var covered = new HashSet<Motion>(Cases.Select(c => c.Motion))
            {
                // Used by the Redeemer's moves and the common moves in the other full-simulation tests.
                Motion.None, Motion.Held4, Motion.Held6, Motion.HeldAnyDown, Motion.HeldAnyUp,
                Motion.DisallowAnyDown, Motion.DisallowAnyUp, Motion.QuarterBack, Motion.DoubleTap4, Motion.DoubleTap6,
            };
            foreach (Motion motion in System.Enum.GetValues(typeof(Motion))) Assert.IsTrue(covered.Contains(motion), motion.ToString());
        }

        [TestCaseSource(nameof(AllCases))]
        public void MotionStartsItsMoveOnThePressInBothFacings(Case c)
        {
            using var fighter = Fighter(c.Motion);
            using var f = Started(fighter);
            var first = f.Play(c.Given, TestMoves.Mirror(c.Given));
            var press = f.State.Tick;
            CollectionAssert.Contains(f.EventsAt(press), Ev.Move(0, Probe), "player one, facing right");
            CollectionAssert.Contains(f.EventsAt(press), Ev.Move(1, Probe), "player two, facing left");
            CollectionAssert.IsEmpty(f.TicksWith(Ev.Move(0, Probe), first, press - 1));
            Assert.AreEqual((sbyte)1, f.Get<Body>(0).Facing);
            Assert.AreEqual((sbyte)-1, f.Get<Body>(1).Facing);
        }

        [TestCaseSource(nameof(AllCases))]
        public void NearMissesDoNotStartIt(Case c)
        {
            using var fighter = Fighter(c.Motion);
            foreach (var script in c.Missed)
            {
                using var f = Started(fighter);
                var first = f.Play(script + " 5*4", TestMoves.Mirror(script) + " 5*4");
                CollectionAssert.IsEmpty(f.TicksWith(Ev.Move(0, Probe), first, f.State.Tick), $"player one: {script}");
                CollectionAssert.IsEmpty(f.TicksWith(Ev.Move(1, Probe), first, f.State.Tick), $"player two: {TestMoves.Mirror(script)}");
            }
        }

        [TestCaseSource(nameof(ChargeBounds))]
        public void ChargeHoldsThirtyTicksAndSurvivesEightTicksBeforeRelease(string script, bool given)
        {
            using var fighter = Fighter(Motion.Charge46);
            using var f = Started(fighter);
            var first = f.Play(script + " 5", TestMoves.Mirror(script) + " 5");
            for (var slot = 0; slot < 2; slot++)
                Assert.AreEqual(given ? 1 : 0, f.TicksWith(Ev.Move(slot, Probe), first, f.State.Tick).Count, $"p{slot + 1}");
        }

        static TestFighter Fighter(Motion motion) => new(set =>
            set.Move(Probe, "Probe", MoveCategory.Special).From(Posture.Any).Input(motion, Buttons.Unique).Pose(0, 20));

        static ScriptedFight Started(TestFighter fighter)
        {
            var f = fighter.Fight();
            f.Sim.StartMatch();
            f.Idle(1);
            return f;
        }
    }
}
