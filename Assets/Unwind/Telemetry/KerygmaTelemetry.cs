using System;
using Kerygma;
using Unity.Entities;
using UnityEngine;
using Unwind.Sim;

namespace Unwind.Telemetry
{
    /// <summary>
    /// Proclaims the public state of the game through Kerygma, so that tools on the same machine (a
    /// stream overlay, an inspector, a bot) read it without touching the game's memory. AI summaries exclude
    /// input and planned actions. Nothing can be written back. No call waits
    /// for a consumer. Where the Kerygma library is missing (the Web build) <see cref="Start"/> fails
    /// and every other call does nothing.
    /// </summary>
    /// <remarks>
    /// Call <see cref="Start"/> first. In a match call <see cref="AfterStep"/> after every simulation
    /// step; on frames without a step (menus, a paused game) call <see cref="Tick"/>, so requests are
    /// still answered. State channels are published at the host's rate, the timer at a third of it,
    /// events at once.
    /// </remarks>
    public sealed class KerygmaTelemetry : IDisposable
    {
        /// <summary>Application id consumers use to find the game.</summary>
        public const string HostId = "io.github.taggerkov.project-unwind";

        /// <summary>Display name consumers show for the game.</summary>
        public const string HostName = "Project Unwind";

        /// <summary>State channels are published this many times per second.</summary>
        const int PublishRate = 30;

        readonly KerygmaHost _host = new();
        readonly KerygmaChannel _gameState, _hit, _roundEnd, _matchEnd;
        readonly StateChannelTable _match;
        readonly EventPayloads _payloads = new();
        readonly KerygmaChannel _listP1, _listP2, _identity;
        bool _started;
        MoveNameCache _movesP1, _movesP2;
        bool _paused;

        string _gameStateValue;
        SimWorld _sim;
        MatchInfo _info;
        int _publishes;

        /// <summary>Declares the surface. Nothing is served until <see cref="Start"/>.</summary>
        public KerygmaTelemetry()
        {
            _host.Configure(HostId, HostName);
            _host.Rate = PublishRate;
            _gameState = _host.DeclareState("game.state", KerygmaFormat.Utf8, "mainmenu, characterselect or combat");
            _match = MatchSurface.Declare(_host);
            const string catalogue = "Move definitions by id with cost, posture, role and input alternatives";
            _identity = _host.DeclareState("match.id", KerygmaFormat.Utf8, "Opaque identity, renewed on rematch");
            _listP1 = _host.DeclareState("p1.moves", KerygmaFormat.Json, catalogue);
            _listP2 = _host.DeclareState("p2.moves", KerygmaFormat.Json, catalogue);
            _hit = _host.DeclareEvent("combat.hit", KerygmaFormat.Json,
                "attacker and victim (1 or 2), result (hit or blocked), damage dealt, level, launcher, victim_hp, move_id, counter, parry, throw, tick, round");
            _roundEnd = _host.DeclareEvent("round.end", KerygmaFormat.Json,
                "winner (1 or 2), p1_rounds, p2_rounds, reason (knockout or timeout)");
            _matchEnd = _host.DeclareEvent("match.end", KerygmaFormat.Json, "winner (1 or 2), p1_rounds, p2_rounds");
        }

        /// <summary>Binds the endpoint and starts serving. False, with the reason logged, where Kerygma cannot start.</summary>
        public bool Start()
        {
            if (!_host.Start())
            {
                Debug.Log("KerygmaTelemetry: not sharing (" + _host.Error + ")");
                return false;
            }
            Debug.Log("KerygmaTelemetry: sharing on " + _host.Endpoint);
            if (_gameStateValue != null) _host.Publish(_gameState, _gameStateValue);
            return true;
        }

        /// <summary>Proclaims the game state: mainmenu, characterselect or combat.</summary>
        public void SetGameState(string state)
        {
            _gameStateValue = state;
            _host.Publish(_gameState, state);
        }

        /// <summary>Publish initial values even when the clock is paused before round one.</summary>
        public void EnterMatch(SimWorld sim, in MatchInfo info)
        {
            if (!_host.Running) return;
            _sim = sim;
            _started = false;
            _host.Publish(_identity, Guid.NewGuid().ToString("N"));
            _info = info;
            var first = MoveNameCache.Set(sim, 0);
            var second = MoveNameCache.Set(sim, 1);
            _movesP1 = new MoveNameCache(first);
            _movesP2 = first == second ? _movesP1 : new MoveNameCache(second);
            _host.Publish(_listP1, _movesP1.Json);
            _host.Publish(_listP2, _movesP2.Json);
            _paused = false;
            _publishes = 0;
            _match.Publish(Read(), 0, true);
        }

        /// <summary>Withdraws the match channels, so a request outside a match is declined rather than answered with the last match.</summary>
        public void LeaveMatch()
        {
            if (_sim == null) return;
            _sim = null;
            _info = default;
            _movesP1 = _movesP2 = null;
            _host.Clear(_identity);
            _host.Clear(_listP1);
            _host.Clear(_listP2);
            _match.Clear();
        }

        /// <summary>Publishes the state of the step just taken when due, emits its events, and serves consumers.</summary>
        public void AfterStep()
        {
            if (!_host.Running) return;
            if (_sim != null) Proclaim();
            _host.Flush();
        }

        /// <summary>Serves consumers on a frame without a simulation step.</summary>
        public void Tick() => _host.Flush();

        /// <summary>Stops serving and releases the endpoint.</summary>
        public void Dispose()
        {
            LeaveMatch();
            _host.Dispose();
        }

        /// <summary>Refresh the last sample even if the clock stopped between scheduled publishes.
        /// Never replay events on a frame without a simulation step.</summary>
        public void SetPaused(bool paused)
        {
            if (_sim == null || paused == _paused) return;
            _paused = paused;
            if (_sim.State.Phase == MatchPhase.Starting && _sim.State.Round > 0) return;
            _match.Publish(Read(), 0, true);
        }

        MatchSnapshot Read() => SnapshotReader.Read(_sim, _info, _movesP1, _movesP2, _paused);

        void Proclaim()
        {
            bool due = _host.Due(MatchConfig.TickSeconds);
            var events = _sim.Events;
            // Publish both sides of the one-tick round boundary, including rematches.
            bool all = _paused;
            foreach (var e in events)
                if (e.Kind == SimEventKind.MatchStarted)
                {
                    if (_started) _host.Publish(_identity, Guid.NewGuid().ToString("N"));
                    _started = true;
                }
                else if (e.Kind is SimEventKind.RoundStarted or SimEventKind.RoundEnded
                    or SimEventKind.Hit or SimEventKind.Blocked)
                    all = true;
            if (!due && !all) return;

            var snapshot = Read();
            _match.Publish(snapshot, _publishes, all);
            if (due) _publishes++;
            Emit(events, snapshot);
        }

        void Emit(DynamicBuffer<SimEvent> events, in MatchSnapshot snapshot)
        {
            foreach (var e in events)
            {
                switch (e.Kind)
                {
                    case SimEventKind.Hit:
                        _host.EmitEvent(_hit, _payloads.Hit(e, snapshot.Match));
                        break;
                    case SimEventKind.Blocked:
                        _host.EmitEvent(_hit, _payloads.Blocked(e, snapshot.Fighter(e.Other).Health, snapshot.Match));
                        break;
                    case SimEventKind.RoundEnded:
                        _host.EmitEvent(_roundEnd, _payloads.RoundEnded(e, snapshot.Match));
                        break;
                    case SimEventKind.MatchEnded:
                        _host.EmitEvent(_matchEnd, _payloads.MatchEnded(e));
                        break;
                }
            }
        }
    }
}
