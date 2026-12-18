using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Unwind.App;
using Unwind.Sim;

namespace Unwind.Tests
{
    /// <summary>What the development console does to a running match: the tick, the time scale, who drives each fighter, and the overlays.</summary>
    public sealed class DevControlsTests : GameFixture
    {
        /// <summary>Starts a match of the CPU against an idle player one, nobody joined.</summary>
        [UnitySetUp]
        public IEnumerator StartMatch() => Session.BeginCombat();

        /// <summary>With auto tick off the match stands still; a single step advances it by exactly one tick.</summary>
        [UnityTest]
        public IEnumerator AutoTickOff_FreezesAndStepOnceAdvancesOneTick()
        {
            Game.Dev.AutoTick = false;
            var tick = Game.Sim.State.Tick;
            yield return Wait.Frames(20);
            Assert.That(Game.Sim.State.Tick, Is.EqualTo(tick), "frozen");

            Game.Dev.StepOnce();
            Assert.That(Game.Sim.State.Tick, Is.EqualTo(tick + 1), "one step");
            yield return Wait.Frames(5);
            Assert.That(Game.Sim.State.Tick, Is.EqualTo(tick + 1), "frozen again");

            Game.Dev.AutoTick = true;
            Game.Dev.StepOnce();
            yield return Wait.Until(() => Game.Sim.State.Tick > tick + 5, 5f, "the match to run again");
        }

        /// <summary>The time scale sets the ticks per frame: none at 0, one at 1, two at 2, for frames of one tick.</summary>
        [UnityTest]
        public IEnumerator TimeScale_SetsTheTicksPerFrame()
        {
            Time.captureDeltaTime = MatchConfig.TickSeconds;
            yield return null;
            foreach (var (scale, perFrame) in new[] { (0f, 0), (1f, 1), (2f, 2) })
            {
                Game.Dev.TimeScale = scale;
                yield return null;
                var tick = Game.Sim.State.Tick;
                yield return Wait.Frames(30);
                Assert.That((int)(Game.Sim.State.Tick - tick), Is.InRange(30 * perFrame - 1, 30 * perFrame + 1), $"ticks in 30 frames at scale {scale}");
            }
        }

        /// <summary>A slot is handed to a joined player, to the CPU and to nobody; the simulation's controller follows.</summary>
        [UnityTest]
        public IEnumerator SetControl_SwapsBetweenPlayerCpuAndNone()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            yield return Tap(keyboard.lKey);
            yield return Wait.Until(() => Game.Players.Players.Count == 1, 5f, "a player to join during the match");

            foreach (var control in new[] { SlotControl.Of(0), SlotControl.Cpu, SlotControl.Idle, SlotControl.Of(0) })
            {
                Game.Dev.SetControl(0, control);
                Assert.That(Game.Dev.ControlOf(0), Is.EqualTo(control));
                Assert.That(Game.Sim.Get<Combatant>(Game.Sim.Fighter(0)).Controller, Is.EqualTo(control.Kind));
                yield return Wait.Frames(5);
            }

            Game.Dev.AutoTick = false;
            Input.Press(keyboard.dKey);
            yield return null;
            Game.Dev.StepOnce();
            Assert.That(Game.Sim.Get<InputCommand>(Game.Sim.Fighter(0)).Direction, Is.Not.EqualTo(Direction.Neutral), "the player drives slot 0");
            Input.Release(keyboard.dKey);

            Game.Dev.SetControl(0, SlotControl.Idle);
            Input.Press(keyboard.dKey);
            yield return null;
            Game.Dev.StepOnce();
            Assert.That(Game.Sim.Get<InputCommand>(Game.Sim.Fighter(0)).Direction, Is.EqualTo(Direction.Neutral), "nobody drives slot 0");
            Input.Release(keyboard.dKey);
            Game.Dev.AutoTick = true;
        }

        /// <summary>The overlay toggles show and hide the hitbox objects and the input history.</summary>
        [UnityTest]
        public IEnumerator OverlayToggles_ShowAndHideTheirObjects()
        {
            var boxes = Game.Systems.HitboxOverlay;
            var history = Game.Systems.InputHistoryOverlay;
            Assume.That(boxes, Is.Not.Null, "the scene has a hitbox overlay");
            Assume.That(history, Is.Not.Null, "the scene has an input history overlay");
            var historyRoot = history.GetComponent<UIDocument>().rootVisualElement;

            Assert.That(Game.Dev.BoxesShown || Game.Dev.InputHistoryShown, Is.False, "both hidden by default");
            Game.Dev.BoxesShown = true;
            Game.Dev.InputHistoryShown = true;
            yield return Wait.Until(() => ActiveBoxes(boxes.transform) > 0, 5f, "boxes drawn");
            Assert.That(historyRoot.style.display.value, Is.EqualTo(DisplayStyle.Flex), "history listed");

            Game.Dev.BoxesShown = false;
            Game.Dev.InputHistoryShown = false;
            yield return Wait.Frames(3);
            Assert.That(boxes.gameObject.activeSelf, Is.False, "boxes hidden");
            Assert.That(historyRoot.style.display.value, Is.EqualTo(DisplayStyle.None), "history hidden");

            Game.Dev.BoxesShown = true;
            Game.Dev.InputHistoryShown = true;
            yield return Wait.Until(() => ActiveBoxes(boxes.transform) > 0, 5f, "boxes drawn again");
            Assert.That(boxes.gameObject.activeSelf, Is.True, "boxes shown again");
            Assert.That(historyRoot.style.display.value, Is.EqualTo(DisplayStyle.Flex), "history listed again");
        }

        static int ActiveBoxes(Transform overlay)
        {
            var count = 0;
            foreach (Transform pool in overlay)
            foreach (Transform box in pool)
                if (box.gameObject.activeSelf) count++;
            return count;
        }
    }
}
