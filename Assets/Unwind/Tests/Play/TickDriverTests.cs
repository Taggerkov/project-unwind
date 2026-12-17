using System.Collections;
using System.Threading;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Unwind.App;
using Unwind.Sim;

namespace Unwind.Tests
{
    /// <summary>The tick driver under load: a long frame takes at most <see cref="TickClock.MaxStepsPerFrame"/> steps and owes nothing after.</summary>
    public sealed class TickDriverTests : GameFixture
    {
        /// <summary>Starts a match of the CPU against an idle player one.</summary>
        [UnitySetUp]
        public IEnumerator StartMatch() => Session.BeginCombat();

        /// <summary>A frame stalled for 0.4 s of real time takes exactly the cap of steps.</summary>
        [UnityTest]
        public IEnumerator StalledFrame_TakesTheCatchUpCap()
        {
            yield return Wait.Frames(5);
            var tick = Game.Sim.State.Tick;
            Thread.Sleep(400);
            yield return null;
            Assert.That((int)(Game.Sim.State.Tick - tick), Is.EqualTo(TickClock.MaxStepsPerFrame));
        }

        /// <summary>Frames of 0.3 s each (18 ticks) take the cap every frame, and the time dropped is not owed afterwards.</summary>
        [UnityTest]
        public IEnumerator LongFrames_NeverExceedTheCapAndDropTheRest()
        {
            Time.captureDeltaTime = 0.3f;
            yield return null;
            for (var frame = 0; frame < 10; frame++)
            {
                var tick = Game.Sim.State.Tick;
                yield return null;
                Assert.That((int)(Game.Sim.State.Tick - tick), Is.EqualTo(TickClock.MaxStepsPerFrame), "steps in long frame " + frame);
            }

            Time.captureDeltaTime = MatchConfig.TickSeconds;
            yield return null;
            for (var frame = 0; frame < 10; frame++)
            {
                var tick = Game.Sim.State.Tick;
                yield return null;
                Assert.That((int)(Game.Sim.State.Tick - tick), Is.InRange(0, 2), "steps in short frame " + frame);
            }
        }
    }
}
