using System;
using Unity.Entities;
using Unwind.Audio;
using Unwind.Sim;
using UnityEngine;

namespace Unwind.Presentation
{
    /// <summary>
    /// Shows a running <see cref="SimWorld"/>: fighters, camera, overlay, sounds and the optional
    /// development overlays. Reads the simulation and never writes to it. Built once with the scene's
    /// views; <see cref="Bind"/> starts showing a match, <see cref="AfterStep"/> follows each simulation
    /// step, <see cref="Render"/> draws each frame, <see cref="Unbind"/> stops. Holds no subscriptions
    /// and no static state.
    /// </summary>
    public sealed class CombatPresenter : IDisposable
    {
        readonly CombatCamera _camera;
        readonly CombatHud _hud;
        readonly CombatSounds _sounds;
        readonly HitboxOverlay _boxes;
        readonly InputHistoryOverlay _inputs;
        readonly Reliquary[] _armor = new Reliquary[2];
        readonly FighterView[] _fighters = new FighterView[2];
        SimWorld _sim;

        /// <summary>A presenter drawing with the given views. The development overlays may be null.</summary>
        /// <param name="camera">Fight camera.</param>
        /// <param name="hud">Timer, health bars and round counters.</param>
        /// <param name="audio">Player of the fighters' sounds.</param>
        /// <param name="boxes">Hitbox and hurtbox overlay, or null.</param>
        /// <param name="inputs">Input history overlay, or null.</param>
        public CombatPresenter(CombatCamera camera, CombatHud hud, IAudioPlayer audio, HitboxOverlay boxes = null,
            InputHistoryOverlay inputs = null)
        {
            _camera = camera ? camera : throw new ArgumentNullException(nameof(camera));
            _hud = hud ? hud : throw new ArgumentNullException(nameof(hud));
            _sounds = new CombatSounds(audio ?? throw new ArgumentNullException(nameof(audio)));
            _boxes = boxes;
            _inputs = inputs;
        }

        /// <summary>
        /// Starts showing <paramref name="sim"/> as it is now, with no animation, replacing any match
        /// shown before. The events of the fighters' audio sheets must already be preloaded.
        /// </summary>
        /// <param name="sim">The simulation to show.</param>
        /// <param name="playerOne">View of the fighter in slot 0.</param>
        /// <param name="playerTwo">View of the fighter in slot 1.</param>
        public void Bind(SimWorld sim, FighterView playerOne, FighterView playerTwo)
        {
            if (sim == null) throw new ArgumentNullException(nameof(sim));
            if (!playerOne) throw new ArgumentNullException(nameof(playerOne));
            if (!playerTwo) throw new ArgumentNullException(nameof(playerTwo));
            Unbind();

            _sim = sim;
            _fighters[0] = playerOne;
            _fighters[1] = playerTwo;
            _sounds.Bind(playerOne.AudioSheet, playerTwo.AudioSheet);

            _hud.Show(sim.State);
            for (var slot = 0; slot < _fighters.Length; slot++)
            {
                var fighter = sim.Fighter(slot);
                var move = sim.Get<MoveState>(fighter);
                _fighters[slot].Bind(sim.Get<Body>(fighter), move);
                _armor[slot] = _fighters[slot].gameObject.AddComponent<Reliquary>();
                _armor[slot].Fit(slot);
                _hud.ShowMeter(slot, sim.Get<Endurance>(fighter), sim.Get<Combatant>(fighter).Controller == ControllerKind.Cpu,
                    DuelRules.Role(_sim.Entities, fighter));
                _hud.SetHealth(slot, sim.Get<Health>(fighter).Fraction, move.Phase == CombatPhase.Hitstun);
            }

            var stage = sim.Config.Stage;
            _camera.Bind(stage.MinX, stage.MaxX, playerOne.RenderedX, playerTwo.RenderedX);
            if (_inputs) _inputs.Show(IsControlled(0), IsControlled(1));
            DrawBoxes();
        }

        /// <summary>Follows the step just taken: fighter state, timer, stun, development overlays, then the step's events. Call once after every step.</summary>
        public void AfterStep()
        {
            if (_sim == null) return;

            for (var slot = 0; slot < _fighters.Length; slot++)
            {
                var fighter = _sim.Fighter(slot);
                var move = _sim.Get<MoveState>(fighter);
                _fighters[slot].Capture(_sim.Get<Body>(fighter), move,
                    _sim.Get<Endurance>(fighter).Guarded, _sim.Get<Stun>(fighter).Ticks);
                _hud.ShowMeter(slot, _sim.Get<Endurance>(fighter), _sim.Get<Combatant>(fighter).Controller == ControllerKind.Cpu,
                    DuelRules.Role(_sim.Entities, fighter));
                _hud.TrackStun(slot, move.Phase == CombatPhase.Hitstun);
                RecordInput(slot, fighter);
            }
            _hud.ShowTimer(_sim.State.TimerTicks);
            DrawBoxes();

            var events = _sim.Events;
            for (var i = 0; i < events.Length; i++) Handle(events[i]);
        }

        /// <summary>Draws a frame: fighters at <paramref name="alpha"/> between the last two steps (0 the previous, 1 the last), then the camera and the overlay animations.</summary>
        public void Render(float alpha)
        {
            if (_sim == null) return;
            foreach (var fighter in _fighters) fighter.Render(alpha);
            _camera.Render(_fighters[0].RenderedX, _fighters[1].RenderedX);
            _hud.Tick(Time.unscaledDeltaTime);
        }

        /// <summary>Stops showing the match: hides the overlay and development overlays, and the camera stops following. Safe to call when not bound.</summary>
        public void Unbind()
        {
            if (_sim == null) return;
            if (_camera) _camera.Unbind();
            if (_hud) _hud.Hide();
            if (_boxes) _boxes.Hide();
            if (_inputs) _inputs.Hide();
            _sounds.Unbind();
            Array.Clear(_armor, 0, _armor.Length);
            _fighters[0] = _fighters[1] = null;
            _sim = null;
        }

        /// <summary>Same as <see cref="Unbind"/>.</summary>
        public void Dispose() => Unbind();

        void Handle(in SimEvent e)
        {
            switch (e.Kind)
            {
                case SimEventKind.MatchStarted:
                    _hud.ResetMatch();
                    break;
                case SimEventKind.RoundStarted:
                    _hud.ResetRound();
                    foreach (var fighter in _fighters) fighter.Snap();
                    break;
                case SimEventKind.Hit:
                    _sounds.Play(e.Other, e.A >= (int)HitLevel.Three ? 2 : 1);
                    _armor[e.Other].Sparks(false);
                    _camera.ShakeFor((HitLevel)e.A);
                    _hud.ShowHit(e.Other, HealthAfter(e.Other, e.Y));
                    break;
                case SimEventKind.Blocked:
                    _sounds.Play(e.Other, 3);
                    _armor[e.Other].Sparks(true);
                    break;
                case SimEventKind.Landed:
                    _sounds.Play(e.Slot, 4);
                    break;
                case SimEventKind.Sound:
                    _sounds.Play(e.Slot, e.A);
                    break;
                case SimEventKind.RoundEnded:
                    _hud.ShowRoundWon(e.Slot, e.A);
                    break;
            }
        }

        float HealthAfter(int slot, float current)
        {
            var health = _sim.Get<Health>(_sim.Fighter(slot));
            health.Current = current;
            return health.Fraction;
        }

        bool IsControlled(int slot) => _sim.Get<Combatant>(_sim.Fighter(slot)).Controller != ControllerKind.None;

        void RecordInput(int slot, Entity fighter)
        {
            if (!_inputs) return;
            var cursor = _sim.Get<InputCursor>(fighter);
            if (cursor.Count == 0) return;
            _inputs.Record(slot, _sim.Entities.GetBuffer<InputSample>(fighter, true)[cursor.Head]);
        }

        void DrawBoxes()
        {
            if (!_boxes) return;
            _boxes.Begin();
            for (var slot = 0; slot < _fighters.Length; slot++)
            {
                var fighter = _sim.Fighter(slot);
                var hurt = _sim.Entities.GetBuffer<Hurtbox>(fighter, true).Reinterpret<Box>().AsNativeArray();
                var hit = _sim.Entities.GetBuffer<Hitbox>(fighter, true).Reinterpret<Box>().AsNativeArray();
                _boxes.Add(hurt, hit, _fighters[slot].Depth);
            }
            _boxes.End();
        }
    }
}
