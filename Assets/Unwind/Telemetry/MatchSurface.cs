using Kerygma;
using Unity.Mathematics;
using Unwind.Sim;

namespace Unwind.Telemetry
{
    /// <summary>
    /// The match's state channels, one line each. AI summaries exclude inputs and planned actions.
    /// </summary>
    static class MatchSurface
    {
        /// <summary>The timer is published on every this many scheduled publishes: ten times a second at the host's 30.</summary>
        const int TimerEvery = 3;

        const string U32 = KerygmaFormat.UInt32;
        const string I32 = KerygmaFormat.Int32;

        /// <summary>Declares the match channels on <paramref name="host"/>.</summary>
        public static StateChannelTable Declare(KerygmaHost host) => new StateChannelTable(host)
            .Number("match.timer", "Seconds left in the round", (in s) => math.max(0f, s.Match.TimerSeconds), TimerEvery)
            .Text("match.phase", "idle, starting, fighting, intermission or over", (in s) => s.Phase)
            .Flag("match.paused", "Simulation clock paused", (in s) => s.Paused)
            .Flag("match.intermission", "Round decided, next round pending", (in s) => s.Intermission)
            .Integer("match.winner", U32, "Match winner, 0 while undecided", (in s) => s.Match.MatchWinner + 1)
            .Integer("match.last_winner", U32, "Last round winner, 0 before first result", (in s) => s.Match.LastRoundWinner + 1)
            .Text("match.last_reason", "none, knockout or timeout", (in s) => TelemetryText.Of(s.Match.LastRoundReason))
            .Integer("match.first_to", U32, "Rounds needed to win the match", (in s) => s.FirstTo)
            .Integer("match.round", U32, "Current round, from 1", (in s) => s.Match.Round)
            .Text("match.stage", "Stage display name", (in s) => s.Stage)
            .Integer("match.hitstop", U32, "Ticks of hitstop left, 60 to the second", (in s) => s.Match.HitstopTicks)
            .FighterText("name", "Fighter display name", (in f) => f.Name)
            .FighterText("character", "Character code, stable across languages", (in f) => f.Character)
            .FighterText("controller", "player, cpu or none", (in f) => f.Controller)
            .FighterNumber("hp", "Health points", (in f) => f.Health)
            .FighterNumber("hp_max", "Health points at full health", (in f) => f.MaxHealth)
            .FighterNumber("life", "Health fraction from 0 to 1", (in f) => f.Life)
            .FighterFlag("guarded", "Guarded stance", (in f) => f.Meter.Guarded)
            .FighterFlag("autoblock", "Guarded and able to block, subject to attack height and throws", (in f) => f.AutoBlock)
            .FighterNumber("stamina", "Stamina points", (in f) => f.Meter.Reserve / 60f)
            .FighterNumber("stamina_max", "Full stamina points", (in f) => Endurance.Full / 60f)
            .FighterInteger("regen_delay", U32, "Ticks before stamina can regenerate", (in f) => f.Meter.Delay)
            .FighterText("ai_state", "none, waiting, reposition, executemotion or cooldown", (in f) => f.AiState)
            .FighterFlag("ai_saving", "CPU conserving stamina", (in f) => f.Saving)
            .FighterInteger("ai_guard_habit", U32, "CPU evidence of opponent guard reliance, 0 to 180", (in f) => f.GuardHabit)
            .FighterInteger("ai_pressure", U32, "CPU recent pressure received, 0 to 180", (in f) => f.Pressure)
            .FighterInteger("move_id", I32, "Index in this fighter's moves, -1 for none", (in f) => f.MoveId)
            .FighterInteger("rounds", U32, "Rounds won in this match", (in f) => f.Rounds)
            .FighterText("state", "neutral, startup, active, recovery, hitstun or blockstun", (in f) => TelemetryText.Of(f.Phase))
            .FighterNumber("x", "Horizontal position in world units", (in f) => f.Position.x)
            .FighterNumber("y", "Vertical position in world units", (in f) => f.Position.y)
            .FighterInteger("facing", I32, "1 facing screen right, -1 facing screen left", (in f) => f.Facing)
            .FighterText("posture", "standing, crouching or airborne", (in f) => TelemetryText.Of(f.Posture))
            .FighterText("move", "Name of the running move, or none", (in f) => f.Move)
            .FighterInteger("move_frame", U32, "Ticks the running move has run", (in f) => f.MoveFrame)
            .FighterInteger("stun", U32, "Ticks of hitstun or blockstun left", (in f) => f.StunTicks)
            .FighterInteger("air_actions", U32, "Air actions left before landing", (in f) => f.AirActionsLeft)
            .Integer("match.tick", U32, "Simulation tick of this sample, 60 per second", (in s) => s.Match.Tick);
    }
}
