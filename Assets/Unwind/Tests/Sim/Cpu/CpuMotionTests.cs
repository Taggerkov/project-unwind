using System;
using System.Collections.Generic;
using NUnit.Framework;
using Unity.Collections;

namespace Unwind.Sim.Tests.Cpu
{
    /// <summary>Every motion the CPU plays, pushed through the input ring, is recognised by the motion matcher on its last tick.</summary>
    public class CpuMotionTests
    {
        static IEnumerable<Motion> PlayedMotions()
        {
            foreach (Motion motion in Enum.GetValues(typeof(Motion)))
                if (motion != Motion.None) yield return motion;
        }

        static readonly sbyte[] Facings = { 1, -1 };
        static readonly Buttons[] PressedButtons = { Buttons.None, Buttons.Light };

        [Test]
        public void MotionMatcherRecognisesThePlayedMotion(
            [ValueSource(nameof(PlayedMotions))] Motion motion,
            [ValueSource(nameof(Facings))] sbyte facing,
            [ValueSource(nameof(PressedButtons))] Buttons buttons)
        {
            using var ring = new NativeArray<InputSample>(InputView.Capacity, Allocator.Persistent);
            var cursor = default(InputCursor);
            for (var i = 0; i < 10; i++) cursor = InputRing.Push(ring, cursor, default);

            var playback = CpuMotionPlayer.Start(motion, facing);
            Assert.IsTrue(playback.Playing);
            var last = false;
            var ticks = 0;
            while (!last)
            {
                Assert.Less(ticks++, InputView.Capacity, "the motion ends");
                var direction = CpuMotionPlayer.Advance(ref playback, out last);
                cursor = InputRing.Push(ring, cursor, new InputCommand { Direction = direction, Buttons = last ? buttons : Buttons.None });
            }

            Assert.IsFalse(playback.Playing);
            Assert.IsTrue(MotionMatcher.Matches(new InputView(ring, cursor, facing), motion, buttons));
        }

        [Test]
        public void NothingPlaysForNoMotion()
        {
            var playback = CpuMotionPlayer.Start(Motion.None, 1);
            Assert.IsFalse(playback.Playing);
            Assert.AreEqual(Direction.Neutral, CpuMotionPlayer.Advance(ref playback, out var last));
            Assert.IsFalse(last);
        }

        [Test]
        public void DirectionsAreScreenSpaceForTheStartFacing()
        {
            var playback = CpuMotionPlayer.Start(Motion.Held6, -1);
            Assert.AreEqual(Direction.Back, CpuMotionPlayer.Advance(ref playback, out var last));
            Assert.IsTrue(last);
        }
    }
}
