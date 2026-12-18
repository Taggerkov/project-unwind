using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Unwind.App;
using Unwind.Sim;

namespace Unwind.Tests
{
    /// <summary>A CPU against CPU match played to its end at a raised time scale, with the overlay followed on every frame.</summary>
    public sealed class MatchToEndTests : GameFixture
    {
        const float FastScale = 100f;
        const float MatchSeconds = 120f;

        /// <summary>
        /// The timer counts down, the health bars follow health, the round counters light, the game returns to
        /// the main menu with the session released, and a second match starts afterwards.
        /// </summary>
        [UnityTest]
        public IEnumerator CpuAgainstCpu_PlaysToTheEndAndReturnsToTheMenu()
        {
            yield return Session.BeginCombat();
            Game.Dev.SetControl(0, SlotControl.Cpu);
            Assert.That(Game.Dev.ControlOf(0), Is.EqualTo(SlotControl.Cpu));
            Assert.That(Game.Dev.ControlOf(1), Is.EqualTo(SlotControl.Cpu));

            var hud = new HudProbe(Game.Systems.Hud);
            var timerTexts = new List<string>();
            var roundsSeen = 0;
            var end = Time.realtimeSinceStartup + MatchSeconds;
            Game.Dev.TimeScale = FastScale;

            while (Game.Dev.InMatch)
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(end), "the match to end");
                var sim = Game.Sim;
                var state = sim.State;
                if (state.Phase == MatchPhase.Fighting)
                {
                    var seconds = (state.TimerTicks + MatchConfig.TicksPerSecond - 1) / MatchConfig.TicksPerSecond;
                    Assert.That(hud.TimerText, Is.EqualTo(seconds.ToString()), "timer at tick " + state.Tick);
                    if (timerTexts.Count == 0 || timerTexts[^1] != hud.TimerText) timerTexts.Add(hud.TimerText);
                    for (var slot = 0; slot < 2; slot++)
                        Assert.That(hud.Health(slot), Is.EqualTo(sim.Get<Health>(sim.Fighter(slot)).Fraction).Within(1e-4f),
                            $"health bar {slot} at tick {state.Tick}");
                }

                if (state.RoundsP1 + state.RoundsP2 > roundsSeen)
                {
                    roundsSeen = state.RoundsP1 + state.RoundsP2;
                    if (roundsSeen == 1) yield return CheckFirstRoundLights(hud, state.RoundsP1 == 1 ? 0 : 1);
                }
                if (state.Phase == MatchPhase.Over) break;
                yield return null;
            }

            Assert.That(timerTexts.Count, Is.GreaterThan(10), "distinct timer values shown");
            Assert.That(int.Parse(timerTexts[1]), Is.LessThan(int.Parse(timerTexts[0])), "the timer counts down");
            Assert.That(roundsSeen, Is.GreaterThanOrEqualTo(MatchRules.DefaultFirstTo), "rounds played");

            Assert.That(Game.Director.Session.IsOver, Is.True);
            var keys = InputSystem.AddDevice<Keyboard>();
            Game.Dev.TimeScale = 1;
            yield return Tap(keys.rKey);
            yield return Wait.Until(() => Game.Sim.State.Phase == MatchPhase.Fighting, 3f, "rematch");
            Assert.AreEqual(0, Game.Sim.State.RoundsP1 + Game.Sim.State.RoundsP2);
            yield return Tap(keys.escapeKey);
            var paused = Game.Sim.State.Tick;
            yield return Wait.Frames(8);
            Assert.AreEqual(paused, Game.Sim.State.Tick);
            yield return Tap(keys.qKey);
            yield return Wait.Until(() => Game.MainMenuShown, 15f, "the main menu after the match");
            yield return Session.AssertReleased();

            yield return Session.BeginCombat();
            var tick = Game.Sim.State.Tick;
            yield return Wait.Until(() => Game.Sim.State.Tick > tick + 10, 5f, "the second match to tick");
        }

        /// <summary>At real speed for a moment: the winner's first indicator fades in, the loser's stays dark.</summary>
        static IEnumerator CheckFirstRoundLights(HudProbe hud, int winner)
        {
            Game.Dev.TimeScale = 1f;
            yield return Wait.Seconds(0.8f);
            Assert.That(hud.RoundIndicator(winner, 1), Is.EqualTo(1f).Within(0.01f), "the round winner's indicator");
            Assert.That(hud.RoundIndicator(1 - winner, 1), Is.EqualTo(0f).Within(0.01f), "the round loser's indicator");
            Assert.That(hud.RoundIndicator(winner, 2), Is.EqualTo(0f).Within(0.01f), "the winner's second indicator");
            Game.Dev.TimeScale = FastScale;
        }
    }
}
