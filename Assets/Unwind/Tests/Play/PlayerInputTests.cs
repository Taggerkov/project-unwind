using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Unwind.App;
using Unwind.Presentation;
using Unwind.Sim;

namespace Unwind.Tests
{
    /// <summary>A keyboard player's presses reach the simulation and show on the fighter's view; the CPU opponent stands idle.</summary>
    public sealed class PlayerInputTests : GameFixture
    {
        const float MoveSeconds = 3f;

        Keyboard _keyboard;

        /// <summary>Joins a keyboard player and starts a match of that player against an idle opponent.</summary>
        [UnitySetUp]
        public IEnumerator StartMatch()
        {
            yield return JoinKeyboard(k => _keyboard = k);
            yield return Session.BeginCombat();
            Game.Dev.SetControl(1, SlotControl.Idle);
            Assert.That(Game.Dev.ControlOf(0), Is.EqualTo(SlotControl.Of(0)));
            yield return Wait.Until(() => Body.Grounded && Move.Phase == CombatPhase.Neutral, MoveSeconds, "player one to stand");
        }

        /// <summary>Holding forward walks the fighter forward, in the simulation and on screen.</summary>
        [UnityTest]
        public IEnumerator HoldingForward_Walks()
        {
            var x = Body.Position.x;
            var view = Session.ViewOf(0);
            var viewX = view.transform.position.x;

            Input.Press(_keyboard.dKey);
            yield return Wait.Until(() => Body.Position.x > x + 0.2f, MoveSeconds, "the fighter to walk forward");
            Input.Release(_keyboard.dKey);
            yield return null;

            Assert.That(view.transform.position.x, Is.GreaterThan(viewX + 0.1f), "the view follows");
        }

        /// <summary>Pressing up jumps: the fighter leaves the ground and its view rises.</summary>
        [UnityTest]
        public IEnumerator PressingUp_Jumps()
        {
            var view = Session.ViewOf(0);
            var groundY = view.transform.position.y;

            Input.Press(_keyboard.wKey);
            yield return Wait.Until(() => !Body.Grounded && Move.Posture == Posture.Airborne, MoveSeconds, "the fighter to leave the ground");
            Input.Release(_keyboard.wKey);
            yield return Wait.Until(() => view.transform.position.y > groundY + 0.1f, MoveSeconds, "the view to rise");
            yield return Wait.Until(() => Body.Grounded, MoveSeconds, "the fighter to land");
        }

        /// <summary>Pressing light attack starts a move, and the view takes the move's pose.</summary>
        [UnityTest]
        public IEnumerator PressingLight_Attacks()
        {
            var view = Session.ViewOf(0);
            var idle = Pose(view);
            var idlePose = Move.PoseId;
            var standing = Move.MoveId;

            Input.Press(_keyboard.uKey);
            yield return Wait.Until(() => Move.MoveId != standing && Move.Phase is CombatPhase.Startup or CombatPhase.Active, MoveSeconds, "the attack to start");
            Input.Release(_keyboard.uKey);
            yield return Wait.Until(() => Move.PoseId != idlePose, MoveSeconds, "the attack's pose");
            // The first sample is the neutral grip. A render frame can pass without a simulation tick.
            yield return Wait.Until(() => Move.MoveId != standing && Move.Frame >= 2 &&
                Changed(idle, Pose(view)) > 0, MoveSeconds, "the jab to leave the neutral grip");
        }

        /// <summary>A press and release between two steps still reaches the next step.</summary>
        [UnityTest]
        public IEnumerator TapShorterThanATick_IsNotLost()
        {
            Game.Dev.AutoTick = false;
            var sim = Game.Sim;
            var tick = sim.State.Tick;

            Input.PressAndRelease(_keyboard.uKey);
            yield return null;
            Assert.That(_keyboard.uKey.isPressed, Is.False, "released before the step");
            Game.Dev.StepOnce();

            Assert.That(sim.State.Tick, Is.EqualTo(tick + 1));
            var fighter = sim.Fighter(0);
            var cursor = sim.Get<InputCursor>(fighter);
            var sample = sim.Entities.GetBuffer<InputSample>(fighter, true)[cursor.Head];
            Assert.That(sample.Pressed & Buttons.Light, Is.EqualTo(Buttons.Light), "the tap in the step's input");
            Game.Dev.AutoTick = true;
        }

        static Body Body => Game.Sim.Get<Body>(Game.Sim.Fighter(0));

        static MoveState Move => Game.Sim.Get<MoveState>(Game.Sim.Fighter(0));

        static List<Quaternion> Pose(FighterView view)
        {
            var pose = new List<Quaternion>();
            foreach (var bone in view.GetComponentsInChildren<Transform>()) pose.Add(bone.localRotation);
            return pose;
        }

        static int Changed(List<Quaternion> before, List<Quaternion> after)
        {
            var changed = 0;
            for (var i = 0; i < before.Count; i++)
                if (Quaternion.Angle(before[i], after[i]) > 0.5f) changed++;
            return changed;
        }
    }
}
