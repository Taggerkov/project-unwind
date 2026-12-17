using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;

namespace Unwind.Tests
{
    /// <summary>Waits measured in real time, so they hold at any time scale; each fails the test when it runs out.</summary>
    public static class Wait
    {
        /// <summary>Yields frames until <paramref name="condition"/> holds; fails after <paramref name="seconds"/> of real time.</summary>
        /// <param name="condition">What to wait for.</param>
        /// <param name="seconds">Real seconds to wait at most.</param>
        /// <param name="what">What is awaited, for the failure message.</param>
        public static IEnumerator Until(Func<bool> condition, float seconds, string what)
        {
            var end = Time.realtimeSinceStartup + seconds;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > end) Assert.Fail($"Timed out after {seconds} s waiting for {what}.");
                yield return null;
            }
        }

        /// <summary>Yields <paramref name="count"/> frames.</summary>
        public static IEnumerator Frames(int count)
        {
            for (var i = 0; i < count; i++) yield return null;
        }

        /// <summary>Yields frames for <paramref name="seconds"/> of real time.</summary>
        public static IEnumerator Seconds(float seconds)
        {
            var end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }
    }
}
