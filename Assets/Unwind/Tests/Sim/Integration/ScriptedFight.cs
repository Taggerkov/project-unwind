using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Unity.Entities;

namespace Unwind.Sim.Tests.Integration
{
    /// <summary>
    /// A full simulation driven by input scripts (see <see cref="InputScript"/>), one step per tick,
    /// that keeps the events of every tick for assertions.
    /// </summary>
    sealed class ScriptedFight : IDisposable
    {
        readonly FullSim _sim;
        readonly Dictionary<uint, string[]> _events = new();

        /// <summary>A full simulation of the Redeemer against itself, not started.</summary>
        public ScriptedFight(RedeemerAssets assets) => _sim = new FullSim(assets);

        /// <summary>A fight over a world built elsewhere, not started; the fight disposes of it.</summary>
        public ScriptedFight(FullSim sim) => _sim = sim;

        /// <summary>The world.</summary>
        public SimWorld Sim => _sim.Sim;

        /// <summary>The match state after the last step.</summary>
        public MatchState State => _sim.Sim.State;

        /// <summary>A component of the fighter in a slot.</summary>
        public T Get<T>(int slot) where T : unmanaged, IComponentData => _sim.Get<T>(slot);

        /// <summary>A buffer of the fighter in a slot, copied.</summary>
        public T[] Buffer<T>(int slot) where T : unmanaged, IBufferElementData =>
            Sim.Entities.GetBuffer<T>(Sim.Fighter(slot), true).AsNativeArray().ToArray();

        /// <summary>
        /// Steps both scripts side by side, the shorter one padded with neutral, and returns the tick of
        /// the first step.
        /// </summary>
        public uint Play(string p1, string p2 = "")
        {
            var a = InputScript.Parse(p1);
            var b = InputScript.Parse(p2);
            var first = State.Tick + 1;
            for (var i = 0; i < Math.Max(a.Length, b.Length); i++)
            {
                _sim.Step(i < a.Length ? a[i] : default, i < b.Length ? b[i] : default);
                _events[State.Tick] = _sim.Events().Select(Ev.Describe).ToArray();
            }
            return first;
        }

        /// <summary>Steps <paramref name="ticks"/> ticks with both controllers neutral.</summary>
        public uint Idle(int ticks) => Play($"5*{ticks}");

        /// <summary>The events of a tick, described.</summary>
        public string[] EventsAt(uint tick) => _events[tick];

        /// <summary>Asserts the events of a tick, in order.</summary>
        public void Expect(uint tick, params string[] events) =>
            CollectionAssert.AreEqual(events, EventsAt(tick), $"events of tick {tick}: {string.Join(", ", EventsAt(tick))}");

        /// <summary>Ticks from <paramref name="from"/> to <paramref name="to"/>, inclusive, with an event that starts with <paramref name="prefix"/>.</summary>
        public List<uint> TicksWith(string prefix, uint from, uint to)
        {
            var ticks = new List<uint>();
            for (var t = from; t <= to; t++)
                if (_events[t].Any(e => e.StartsWith(prefix, StringComparison.Ordinal))) ticks.Add(t);
            return ticks;
        }

        /// <summary>Disposes the world.</summary>
        public void Dispose() => _sim.Dispose();
    }

    /// <summary>Descriptions of <see cref="SimEvent"/>s, each kind with the fields its payload uses.</summary>
    static class Ev
    {
        /// <summary>The description of an event, as the factories below write it.</summary>
        public static string Describe(SimEvent e) => e.Kind switch
        {
            SimEventKind.MatchStarted => MatchStarted(),
            SimEventKind.RoundStarted => RoundStarted(e.A),
            SimEventKind.MoveStarted => Move(e.Slot, (short)e.A),
            SimEventKind.Hit => Hit(e.Slot, e.Other, (HitLevel)e.A, e.B == 1, e.X, e.Y),
            SimEventKind.Blocked => Blocked(e.Slot, e.Other, (HitLevel)e.A),
            SimEventKind.Sound => Sound(e.Slot, e.A),
            SimEventKind.Landed => Landed(e.Slot),
            SimEventKind.RoundEnded => RoundEnded(e.Slot, e.A, (RoundEndReason)e.B),
            SimEventKind.MatchEnded => MatchEnded(e.Slot, e.A, e.B),
            _ => $"unknown {e.Kind}",
        };

        public static string MatchStarted() => "MatchStarted";
        public static string RoundStarted(int round) => $"RoundStarted {round}";
        public static string Move(int slot, short move) => $"MoveStarted p{slot + 1} {move}";
        public static string Move(int slot, CommonMove move) => Move(slot, (short)move);
        public static string Hit(int attacker, int victim, HitLevel level, bool launcher, float dealt, float healthAfter) =>
            $"Hit p{attacker + 1} on p{victim + 1} level {level} launcher {launcher} dealt {dealt} left {healthAfter}";
        public static string Blocked(int attacker, int victim, HitLevel level) => $"Blocked p{attacker + 1} on p{victim + 1} level {level}";
        public static string Sound(int slot, int index) => $"Sound p{slot + 1} {index}";
        public static string Landed(int slot) => $"Landed p{slot + 1}";
        public static string RoundEnded(int winner, int winnerRounds, RoundEndReason reason) => $"RoundEnded p{winner + 1} rounds {winnerRounds} {reason}";
        public static string MatchEnded(int winner, int roundsP1, int roundsP2) => $"MatchEnded p{winner + 1} {roundsP1}-{roundsP2}";

        /// <summary>An expected event list followed by more events.</summary>
        public static string[] Concat(this string[] head, params string[] tail)
        {
            var all = new string[head.Length + tail.Length];
            head.CopyTo(all, 0);
            tail.CopyTo(all, head.Length);
            return all;
        }
    }
}
