using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Unwind.App;
using Unwind.Sim;

namespace Unwind.Tests
{
    public sealed class DuelTests : GameFixture
    {
        static IEnumerator Capture(string path)
        {
            var camera = Game.Systems.Camera.Camera;
            var target = RenderTexture.GetTemporary(960, 540, 24);
            var original = camera.targetTexture;
            camera.targetTexture = target;
            yield return Wait.Frames(4);
            var old = RenderTexture.active;
            RenderTexture.active = target;
            var width = path.Contains("portrait") ? 540 : 960;
            var frame = new Texture2D(width, 540, TextureFormat.RGB24, false);
            frame.ReadPixels(new Rect((960-width)/2,0,width,540),0,0);
            System.IO.File.WriteAllBytes(path, frame.EncodeToPNG());
            Object.Destroy(frame);
            RenderTexture.active = old;
            camera.targetTexture = original;
            RenderTexture.ReleaseTemporary(target);
        }

        [UnityTest]
        public IEnumerator GuardAndThrowUseLiveContacts()
        {
            yield return Session.BeginCombat();
            Game.Dev.AutoTick = false;
            Game.Dev.SetControl(0, SlotControl.Idle);
            Game.Dev.SetControl(1, SlotControl.Idle);
            var sim = Game.Sim;
            foreach (var (direction, attack, crouch, damage) in new[] {
                (Direction.Neutral, Buttons.Light, false, 0),
                (Direction.Down, Buttons.Light, false, 16),
                (Direction.Down, Buttons.Medium, false, 32),
                (Direction.Down, Buttons.Medium, true, 0),
                (Direction.Forward, Buttons.Heavy, true, 48),
                (Direction.Forward, Buttons.Heavy, false, 0),
                (Direction.Neutral, Buttons.Ability, false, 46) })
            {
                sim.StartMatch();
                sim.SetInput(0, Direction.Neutral, Buttons.None);
                sim.SetInput(1, Direction.Neutral, Buttons.None);
                sim.Step();
                var defender = sim.Fighter(1);
                var guard = Endurance.Fresh;
                guard.Guarded = true;
                sim.Set(defender, guard);
                for (int i = 0; i < 2; i++)
                {
                    var body = sim.Get<Body>(sim.Fighter(i));
                    body.Position.x = i - .5f;
                    sim.Set(sim.Fighter(i), body);
                }
                for (int tick = 0; tick < 24; tick++)
                {
                    sim.SetInput(0, tick == 0 ? direction : Direction.Neutral, tick == 0 ? attack : Buttons.None);
                    sim.SetInput(1, crouch ? Direction.Down : Direction.Neutral, Buttons.None);
                    sim.Step();
                }
                Assert.AreEqual(500 - damage, sim.Get<Health>(defender).Current, $"{direction} {attack} crouching {crouch}");
            }
            Game.Dev.AutoTick = true;
        }

        [UnityTest]
        public IEnumerator LiveContactsTrackBothWeapons()
        {
            yield return Session.BeginCombat();
            Game.Dev.AutoTick = false;
            var sim = Game.Sim;
            var mesh = new Mesh();
            var vertices = new System.Collections.Generic.List<Vector3>();
            var build = sim.World.Unmanaged.GetExistingUnmanagedSystem<BoxBuildSystem>();
            for (int slot = 0; slot < 2; slot++)
            {
                var fighter = sim.Fighter(slot);
                var view = Session.ViewOf(slot);
                var renderers = view.GetComponentsInChildren<SkinnedMeshRenderer>();
                var body = sim.Get<Body>(fighter);
                for (int stance = 0; stance < 2; stance++)
                {
                    var meter = Endurance.Fresh;
                    meter.Guarded = stance == 1;
                    sim.Set(fighter, meter);
                    sim.Set(fighter, new MoveState { Phase = CombatPhase.Neutral });
                    var record = sim.World.Unmanaged.GetExistingUnmanagedSystem<InputRecordSystem>();
                    sim.SetInput(slot, Direction.Neutral, Buttons.None);
                    record.Update(sim.World.Unmanaged);
                    build.Update(sim.World.Unmanaged);
                    int exposed = sim.Entities.GetBuffer<Hurtbox>(fighter).Length - (meter.Guarded ? 8 : 0);
                    Assert.Greater(exposed, 0);
                    sim.SetInput(slot, body.Facing > 0 ? Direction.Back : Direction.Forward, Buttons.None);
                    record.Update(sim.World.Unmanaged);
                    build.Update(sim.World.Unmanaged);
                    Assert.AreEqual(exposed + 8, sim.Entities.GetBuffer<Hurtbox>(fighter).Length);
                    foreach (var (id, first, last) in new[] {
                        (11,6,8), (13,6,8), (14,6,8), (15,6,8), (19,8,11), (20,14,18), (21,6,9), (23,6,11),
                        (24,5,7), (25,11,14), (26,16,19), (27,5,9), (28,12,16), (29,9,13), (30,10,13),
                        (32,5,8), (33,5,7), (38,9,12), (40,8,8) })
                    {
                        var weapon = System.Array.Find(renderers, r => r.name == (id is 21 or 27 or 29 or 38 ? "Shield" : "Morning_Star"));
                        for (int tick = first; tick <= last + 1; tick++)
                        {
                            var move = new MoveState { MoveId = id, Frame = tick,
                                Phase = tick <= last ? CombatPhase.Active : CombatPhase.Recovery };
                            sim.Set(fighter, move);
                            sim.Set(fighter, new ActiveHit { Enabled = true });
                            build.Update(sim.World.Unmanaged);
                            var boxes = sim.Entities.GetBuffer<Hitbox>(fighter);
                            Assert.AreEqual(exposed, sim.Entities.GetBuffer<Hurtbox>(fighter).Length);
                            if (tick > last) { Assert.Zero(boxes.Length); continue; }
                            Assert.Greater(boxes.Length, 0);
                            if (id is 11 or 24 or 33 or 40) { Assert.AreEqual(1, boxes.Length); continue; }
                            view.Capture(body, move, meter.Guarded);
                            view.Render(1f);
                            // Compensate for the original FBX object scales before TransformPoint.
                            weapon.BakeMesh(mesh, true);
                            mesh.GetVertices(vertices);
                            int missed = 0;
                            foreach (var vertex in vertices)
                            {
                                var p = weapon.transform.TransformPoint(vertex);
                                bool covered = false;
                                for (int j = 0; j < boxes.Length; j++)
                                {
                                    var box = boxes[j].World;
                                    if (p.x < box.Min.x-.01f || p.y < box.Min.y-.01f ||
                                        p.x > box.Max.x+.01f || p.y > box.Max.y+.01f) continue;
                                    covered = true;
                                    break;
                                }
                                if (!covered) missed++;
                            }
                            Assert.Less(missed, vertices.Count*.02f,
                                $"slot {slot}, stance {stance}, move {id}, frame {tick}, missed {missed}/{vertices.Count}");
                        }
                    }
                }
            }
            Object.Destroy(mesh);
            Game.Dev.AutoTick = true;
        }

        [UnityTest]
        public IEnumerator EveryMoveHasTwoAnimatedTakes()
        {
            yield return Session.BeginCombat();
            Game.Dev.AutoTick = false;
            var sim = Game.Sim;
            var fighter = sim.Fighter(0);
            var view = Session.ViewOf(0);
            var body = sim.Get<Body>(fighter);
            var count = sim.Get<MoveSet>(fighter).Value.Value.Moves.Length;
            var bones = view.GetComponentsInChildren<Transform>();
            var shield = System.Array.Find(bones, b => b.name == "SHIELD_ROOT");
            var idle = new MoveState();
            view.Capture(body, idle, false);
            var low = shield.position;
            view.Capture(body, idle, true);
            Assert.Greater(shield.position.y, low.y + .15f);
            for (int id = 0; id < count; id++)
            for (int stance = 0; stance < 2; stance++)
            {
                var move = new MoveState { MoveId = id };
                view.Capture(body, move, stance == 1);
                var start = System.Array.ConvertAll(bones, bone => bone.localRotation);
                var changed = false;
                for (int tick = 1; tick <= 16; tick++)
                {
                    move.Frame = tick;
                    view.Capture(body, move, stance == 1);
                    for (int j = 0; j < bones.Length; j++)
                        changed |= Quaternion.Angle(start[j], bones[j].localRotation) > .25f;
                }
                Assert.IsTrue(changed, $"Static animation for move {id}, stance {stance}");
            }
            Game.Dev.AutoTick = true;
        }

        [UnityTest]
        public IEnumerator ShiftAndSweep()
        {
            Keyboard keyboard = null;
            yield return JoinKeyboard(k => keyboard = k);
            yield return Session.BeginCombat();
            Game.Dev.SetControl(1, SlotControl.Idle);
            Game.Dev.BoxesShown = Game.Dev.InputHistoryShown = false;
            yield return Wait.Until(() => Game.Settled, 10, "fade");
            var sim = Game.Sim;
            var fighter = sim.Fighter(0);
            yield return Tap(keyboard.jKey);
            yield return Wait.Until(() => sim.Get<Endurance>(fighter).Guarded, 3, "guarded");
            yield return Wait.Seconds(.4f);
            Assert.IsTrue(sim.Get<Endurance>(fighter).Guarded);
            yield return Tap(keyboard.iKey);
            yield return Wait.Until(() => sim.Get<Endurance>(fighter).Reserve < Endurance.Full, 3, "sweep cost");
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-duelCapture") < 0) yield break;
            yield return Wait.Seconds(.6f);
            yield return Capture("/tmp/unwind-wide.png");
            yield return Wait.Seconds(.4f);
            Input.Press(keyboard.dKey);
            yield return Wait.Until(() => sim.Get<Body>(fighter).Position.x > 3.4f, 6, "close range");
            Input.Release(keyboard.dKey);
            yield return Wait.Seconds(.5f);
            yield return Capture("/tmp/unwind-close.png");
            Game.Dev.AutoTick = false;
            var camera = Game.Systems.Camera.Camera;
            var hero = Session.ViewOf(0);
            var rival = Session.ViewOf(1);
            // The camera target normally excludes the screen overlay.
            var canvas = Game.Systems.Hud.GetComponent<Canvas>();
            var mode = canvas.renderMode;
            var oldCamera = canvas.worldCamera;
            var distance = canvas.planeDistance;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1;
            yield return Capture("/tmp/unwind-hud.png");
            var left = sim.Get<Body>(fighter);
            var right = sim.Get<Body>(sim.Fighter(1));
            var center = (left.Position.x + right.Position.x) * .5f;
            foreach (var (attack, tick, reaction, otherTick, gap) in new[] {
                (25, 11, 0, 0, 2.58f), (29, 10, 10, 3, 1.49f), (31, 4, 30, 10, 2.92f),
                (38, 9, 35, 18, 1.94f) })
            {
                left.Position.x = center - gap * .5f;
                right.Position.x = center + gap * .5f;
                hero.Capture(left, new MoveState { MoveId = attack, Frame = tick }, true);
                rival.Capture(right, new MoveState { MoveId = reaction, Frame = otherTick }, false);
                hero.Render(1f);
                rival.Render(1f);
                yield return Capture($"/tmp/unwind-action-{attack}.png");
            }
            hero.Capture(sim.Get<Body>(fighter), sim.Get<MoveState>(fighter), true);
            hero.Render(1f);
            canvas.renderMode = mode;
            canvas.worldCamera = oldCamera;
            canvas.planeDistance = distance;
            rival.gameObject.SetActive(false);
            camera.transform.position = hero.transform.position + new Vector3(.66f,1.34f,-1.27f);
            camera.transform.LookAt(hero.transform.position + new Vector3(0,1.26f,0));
            yield return Capture("/tmp/unwind-portrait.png");
            hero.gameObject.SetActive(false);
            camera.transform.position = new Vector3(-2,3.2f,-10);
            camera.transform.LookAt(new Vector3(0,4.35f,1));
            yield return Capture("/tmp/unwind-stage.png");
            hero.gameObject.SetActive(true);
            rival.gameObject.SetActive(true);
            Game.Dev.AutoTick = true;
            yield return Wait.Seconds(.5f);
        }
    }
}
