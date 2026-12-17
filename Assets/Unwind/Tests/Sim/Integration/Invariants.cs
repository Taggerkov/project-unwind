using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Unwind.Sim.Tests.Integration
{
    /// <summary>
    /// What must hold after every step of any match: health, positions, timer, hitstop, move ids, the
    /// ground line and well formed events, one round end per round. Check it after each step.
    /// </summary>
    sealed class Invariants
    {
        const float Epsilon = 1e-3f;

        readonly SimWorld _sim;
        readonly int _moveCount;
        readonly HashSet<(int match, int round)> _roundsEnded = new();
        int _matches;

        /// <summary>Kinds of event seen so far.</summary>
        public readonly HashSet<SimEventKind> Seen = new();

        /// <summary>Matches decided so far.</summary>
        public int MatchesEnded { get; private set; }

        /// <summary>Invariants of a world whose fighters both have a move set of <paramref name="moveCount"/> moves.</summary>
        public Invariants(SimWorld sim, int moveCount)
        {
            _sim = sim;
            _moveCount = moveCount;
        }

        /// <summary>Checks the state after the last step.</summary>
        public void Check()
        {
            var state = _sim.State;
            var config = _sim.Config;
            var tick = state.Tick;
            That(state.TimerTicks >= 0 && state.TimerTicks <= config.RoundTicks, tick, "timer within the round", state.TimerTicks);
            That(state.HitstopTicks >= 0, tick, "hitstop never negative", state.HitstopTicks);
            var inRound = state.Phase is MatchPhase.Fighting or MatchPhase.Over && state.Round > 0;

            for (var slot = 0; slot < 2; slot++) CheckFighter(slot, state, config.Stage, inRound);
            var x0 = _sim.Get<Body>(_sim.Fighter(0)).Position.x;
            var x1 = _sim.Get<Body>(_sim.Fighter(1)).Position.x;
            var halfWidths = Stats(0).BodyHalfWidth + Stats(1).BodyHalfWidth;
            That(Math.Abs(x1 - x0) <= config.Stage.MaxSeparation - halfWidths + Epsilon, tick, "within the separation limit", Math.Abs(x1 - x0));

            CheckEvents(state);
        }

        CharacterStats Stats(int slot) => _sim.Get<CharacterStats>(_sim.Fighter(slot));

        void CheckFighter(int slot, in MatchState state, in StageBounds stage, bool inRound)
        {
            var fighter = _sim.Fighter(slot);
            var tick = state.Tick;
            var health = _sim.Get<Health>(fighter);
            That(health.Current >= 0 && health.Current <= health.Max, tick, $"p{slot + 1} health within 0 and max", health.Current);

            var body = _sim.Get<Body>(fighter);
            var half = Stats(slot).BodyHalfWidth;
            That(body.Position.x >= stage.MinX + half - Epsilon && body.Position.x <= stage.MaxX - half + Epsilon, tick, $"p{slot + 1} inside the stage", body.Position.x);
            That(body.Position.y >= stage.GroundY, tick, $"p{slot + 1} not below the ground line", body.Position.y);
            That(!body.Grounded || body.Position.y == stage.GroundY, tick, $"p{slot + 1} grounded on the ground line", body.Position.y);
            That(body.Facing is 1 or -1, tick, $"p{slot + 1} facing", body.Facing);

            var move = _sim.Get<MoveState>(fighter);
            That(move.MoveId >= (inRound ? 0 : -1) && move.MoveId < _moveCount, tick, $"p{slot + 1} move id valid", move.MoveId);
        }

        void CheckEvents(in MatchState state)
        {
            var tick = state.Tick;
            var roundEnded = false;
            foreach (var e in _sim.Events)
            {
                Seen.Add(e.Kind);
                switch (e.Kind)
                {
                    case SimEventKind.MatchStarted:
                        _matches++;
                        break;
                    case SimEventKind.RoundStarted:
                        That(e.A == state.Round, tick, "round started is the current round", e.A);
                        break;
                    case SimEventKind.MoveStarted:
                        That(e.Slot <= 1 && e.A >= 0 && e.A < _moveCount, tick, "move started is a move of the set", e.A);
                        break;
                    case SimEventKind.Hit:
                    case SimEventKind.Blocked:
                        That(e.Slot <= 1 && e.Other == 1 - e.Slot, tick, "hit between the two fighters", e.Other);
                        That(e.A is >= 0 and <= (int)HitLevel.Five, tick, "hit level", e.A);
                        if (e.Kind == SimEventKind.Hit)
                        {
                            var victim = _sim.Get<Health>(_sim.Fighter(e.Other));
                            That(e.B is 0 or 1 && e.X >= 0, tick, "launcher flag and damage", e.X);
                            That(e.Y == victim.Current, tick, "health after the hit is the victim's", e.Y);
                        }
                        break;
                    case SimEventKind.Sound:
                    case SimEventKind.Landed:
                        That(e.Slot <= 1 && e.A >= 0, tick, "fighter event", e.Slot);
                        break;
                    case SimEventKind.RoundEnded:
                        That(!roundEnded, tick, "one round end per step", e.Slot);
                        roundEnded = true;
                        That(_roundsEnded.Add((_matches, state.Round)), tick, "one round end per round", state.Round);
                        That(e.Slot <= 1 && e.A == state.Rounds(e.Slot) && (RoundEndReason)e.B is RoundEndReason.Knockout or RoundEndReason.Timeout,
                            tick, "round end names its winner, rounds and reason", e.A);
                        break;
                    case SimEventKind.MatchEnded:
                        That(roundEnded && state.Phase == MatchPhase.Over && e.Slot == state.MatchWinner, tick, "match end follows the deciding round", e.Slot);
                        That(e.A == state.RoundsP1 && e.B == state.RoundsP2, tick, "match end gives the rounds", e.A);
                        MatchesEnded++;
                        break;
                    default:
                        Assert.Fail($"tick {tick}: unknown event {e.Kind}");
                        break;
                }
            }
        }

        static void That<T>(bool condition, uint tick, string what, T actual)
        {
            if (!condition) Assert.Fail($"tick {tick}: {what} (was {actual})");
        }
    }
}
