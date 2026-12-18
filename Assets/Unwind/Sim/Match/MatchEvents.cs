using Unity.Entities;

namespace Unwind.Sim
{
    /// <summary>The <see cref="SimEvent"/>s of match flow, with the payload documented on <see cref="SimEventKind"/>.</summary>
    public static class MatchEvents
    {
        /// <summary>The match began.</summary>
        public static SimEvent MatchStarted() => new() { Kind = SimEventKind.MatchStarted };

        /// <summary>A round began.</summary>
        public static SimEvent RoundStarted(int round) => new() { Kind = SimEventKind.RoundStarted, A = round };

        /// <summary>The last round ended, as recorded in <paramref name="match"/>.</summary>
        public static SimEvent RoundEnded(in MatchState match) => new()
        {
            Kind = SimEventKind.RoundEnded,
            Slot = (byte)match.LastRoundWinner,
            A = match.Rounds(match.LastRoundWinner),
            B = (int)match.LastRoundReason,
        };

        /// <summary>The match was decided, as recorded in <paramref name="match"/>.</summary>
        public static SimEvent MatchEnded(in MatchState match) => new()
        {
            Kind = SimEventKind.MatchEnded,
            Slot = (byte)match.MatchWinner,
            A = match.RoundsP1,
            B = match.RoundsP2,
        };

        /// <summary>Reports a round that just ended, and the match when that round decided it.</summary>
        public static void AppendRoundEnd(DynamicBuffer<SimEvent> events, in MatchState match)
        {
            events.Add(RoundEnded(match));
            if (match.Phase == MatchPhase.Over) events.Add(MatchEnded(match));
        }
    }
}
