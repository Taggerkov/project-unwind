using System;
using Kerygma;
using Unity.Entities;
using UnityEngine;
using Unwind.Sim;

namespace Unwind.Telemetry
{
    /// <summary>
    /// Proclaims the public state of the game through Kerygma, so that tools on the same machine (a
    /// stream overlay, an inspector, a bot) read it without touching the game's memory. Everything on
    /// the surface is visible on screen or plainly public; nothing can be written back. No call waits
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
        readonly MoveNameCache _movesP1 = new(), _movesP2 = new();

        string _gameStateValue;
        SimWorld _sim;
        MatchInfo _info;
        int _publishes;
        bool _publishAll;

        /// <summary>Declares the surface. Nothing is served until <see cref="Start"/>.</summary>
        public KerygmaTelemetry()
        {
            _host.Configure(HostId, HostName);
            _host.Rate = PublishRate;
            _gameState = _host.DeclareState("game.state", KerygmaFormat.Utf8, "mainmenu, characterselect or combat");
            _match = MatchSurface.Declare(_host);
            _hit = _host.DeclareEvent("combat.hit", KerygmaFormat.Json,
                "attacker and victim (1 or 2), result (hit or blocked), damage dealt, level, launcher, victim_hp");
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

        /// <summary>Starts proclaiming a match; the next <see cref="AfterStep"/> publishes every match channel.</summary>
        public void EnterMatch(SimWorld sim, in MatchInfo info)
        {
            if (!_host.Running) return;
            _sim = sim;
            _info = info;
            _movesP1.Load(sim, 0);
            _movesP2.Load(sim, 1);
            _publishes = 0;
            _publishAll = true;
        }

        /// <summary>Withdraws the match channels, so a request outside a match is declined rather than answered with the last match.</summary>
        public void LeaveMatch()
        {
            if (_sim == null) return;
            _sim = null;
            _info = default;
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
            _sim = null;
            _host.Dispose();
        }

        void Proclaim()
        {
            var due = _host.Due(MatchConfig.TickSeconds);
            var events = _sim.Events;
            if (!due && !_publishAll && events.Length == 0) return;

            var snapshot = SnapshotReader.Read(_sim, _info, _movesP1, _movesP2);
            // A round's final values go out before its end is announced; the next step resets them.
            var all = _publishAll || HasRoundEnd(events);
            if (due || all) _match.Publish(snapshot, all ? 0 : _publishes++, all);
            _publishAll = false;
            Emit(events, snapshot);
        }

        void Emit(DynamicBuffer<SimEvent> events, in MatchSnapshot snapshot)
        {
            foreach (var e in events)
            {
                switch (e.Kind)
                {
                    case SimEventKind.Hit:
                        _host.EmitEvent(_hit, _payloads.Hit(e));
                        break;
                    case SimEventKind.Blocked:
                        _host.EmitEvent(_hit, _payloads.Blocked(e, snapshot.Fighter(e.Other).Health));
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

        static bool HasRoundEnd(DynamicBuffer<SimEvent> events)
        {
            foreach (var e in events)
                if (e.Kind == SimEventKind.RoundEnded) return true;
            return false;
        }
    }
}
