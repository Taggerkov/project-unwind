using NUnit.Framework;
using Unwind.Sim;

namespace Unwind.App.Tests
{
    public class TickClockTests
    {
        const float Tick = MatchConfig.TickSeconds;
        const float Tolerance = 1e-5f;

        [Test]
        public void OneTickOfTime_TakesOneStep()
        {
            var advance = TickClock.Advance(0f, Tick, 1f);
            Assert.That(advance.Steps, Is.EqualTo(1));
            Assert.That(advance.Accumulator, Is.EqualTo(0f).Within(Tolerance));
        }

        [Test]
        public void HalfATick_TakesNoStepAndRendersHalfway()
        {
            var advance = TickClock.Advance(0f, Tick / 2, 1f);
            Assert.That(advance.Steps, Is.Zero);
            Assert.That(advance.Accumulator, Is.EqualTo(Tick / 2).Within(Tolerance));
            Assert.That(advance.Alpha, Is.EqualTo(0.5f).Within(Tolerance));
        }

        [Test]
        public void Remainders_AddUpAcrossFrames()
        {
            var first = TickClock.Advance(0f, Tick * 0.6f, 1f);
            var second = TickClock.Advance(first.Accumulator, Tick * 0.6f, 1f);
            Assert.That(first.Steps, Is.Zero);
            Assert.That(second.Steps, Is.EqualTo(1));
            Assert.That(second.Accumulator, Is.EqualTo(Tick * 0.2f).Within(Tolerance));
        }

        [Test]
        public void TimeScale_ScalesTheFrame()
        {
            Assert.That(TickClock.Advance(0f, Tick / 2, 2f).Steps, Is.EqualTo(1));
            Assert.That(TickClock.Advance(0f, Tick * 2, 0.5f).Steps, Is.EqualTo(1));
        }

        [Test]
        public void ZeroTimeScale_StandsStill()
        {
            var advance = TickClock.Advance(Tick / 4, 1f, 0f);
            Assert.That(advance.Steps, Is.Zero);
            Assert.That(advance.Accumulator, Is.EqualTo(Tick / 4).Within(Tolerance));
        }

        [Test]
        public void LongFrame_IsCappedAndTheOwedTicksDropped()
        {
            var advance = TickClock.Advance(0f, Tick * 10.5f, 1f);
            Assert.That(advance.Steps, Is.EqualTo(TickClock.MaxStepsPerFrame));
            Assert.That(advance.Accumulator, Is.EqualTo(Tick / 2).Within(Tolerance));
        }

        [Test]
        public void Alpha_StaysBelowOne()
        {
            for (var frame = 1; frame <= 100; frame++)
            {
                var advance = TickClock.Advance(0f, frame * 0.0037f, 1f);
                Assert.That(advance.Alpha, Is.InRange(0f, 1f));
                Assert.That(advance.Accumulator, Is.LessThan(Tick));
            }
        }
    }
}
