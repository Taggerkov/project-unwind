using Kerygma;
using Unwind.Sim;

namespace Unwind.Telemetry
{
    /// <summary>The JSON payloads of the event channels, built from <see cref="SimEvent"/>s with one reused writer.</summary>
    sealed class EventPayloads
    {
        readonly KerygmaJson _json = new();

        /// <summary>combat.hit for a <see cref="SimEventKind.Hit"/>: the damage dealt and the victim's health after.</summary>
        public string Hit(in SimEvent e, in MatchState match) => HitPayload(e, match, "hit", e.X, e.B == 1, e.Y);

        /// <summary>combat.hit for a <see cref="SimEventKind.Blocked"/>: no damage, the victim's health unchanged.</summary>
        public string Blocked(in SimEvent e, float victimHealth, in MatchState match) => HitPayload(e, match, "blocked", 0, false, victimHealth);

        /// <summary>round.end for a <see cref="SimEventKind.RoundEnded"/>, with both round counts after it.</summary>
        public string RoundEnded(in SimEvent e, in MatchState match) =>
            Result(e.Slot, match.RoundsP1, match.RoundsP2).Field("reason", TelemetryText.Of((RoundEndReason)e.B)).End();

        /// <summary>match.end for a <see cref="SimEventKind.MatchEnded"/>.</summary>
        public string MatchEnded(in SimEvent e) => Result(e.Slot, e.A, e.B).End();

        string HitPayload(in SimEvent e, in MatchState match, string result, float damage, bool launcher, float victimHealth) =>
            _json.Begin()
                .Field("attacker", TelemetryText.Player(e.Slot))
                .Field("victim", TelemetryText.Player(e.Other))
                .Field("result", result)
                .Field("tick", match.Tick)
                .Field("round", match.Round)
                .Field("move_id", e.AttackMove)
                .Field("counter", e.Counter)
                .Field("parry", e.Parry)
                .Field("throw", e.Throw)
                .Field("damage", damage)
                .Field("level", e.A + 1)
                .Field("launcher", launcher)
                .Field("victim_hp", victimHealth)
                .End();

        KerygmaJson Result(int winner, int roundsP1, int roundsP2) =>
            _json.Begin()
                .Field("winner", TelemetryText.Player(winner))
                .Field("p1_rounds", roundsP1)
                .Field("p2_rounds", roundsP2);
    }
}
