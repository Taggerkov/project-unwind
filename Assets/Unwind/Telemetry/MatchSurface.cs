using Kerygma;
using Unity.Mathematics;

namespace Unwind.Telemetry
{
    /// <summary>
    /// The match's state channels, one line each. Every value is visible on screen or plainly public:
    /// no input, no decision of the computer opponent.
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
            .Integer("match.first_to", U32, "Rounds needed to win the match", (in s) => s.FirstTo)
            .Integer("match.round", U32, "Current round, from 1", (in s) => s.Match.Round)
            .Text("match.stage", "Stage display name", (in s) => s.Stage)
            .Integer("match.hitstop", U32, "Ticks of hitstop left, 60 to the second", (in s) => s.Match.HitstopTicks)
            .FighterText("name", "Fighter display name", (in f) => f.Name)
            .FighterText("character", "Character code, stable across languages", (in f) => f.Character)
            .FighterText("controller", "player, cpu or none", (in f) => f.Controller)
            .FighterNumber("hp", "Health points", (in f) => f.Health)
            .FighterNumber("hp_max", "Health points at full health", (in f) => f.MaxHealth)
            .FighterInteger("rounds", U32, "Rounds won in this match", (in f) => f.Rounds)
            .FighterText("state", "neutral, startup, active, recovery, hitstun or blockstun", (in f) => TelemetryText.Of(f.Phase))
            .FighterNumber("x", "Horizontal position in world units", (in f) => f.Position.x)
            .FighterNumber("y", "Vertical position in world units", (in f) => f.Position.y)
            .FighterInteger("facing", I32, "1 facing screen right, -1 facing screen left", (in f) => f.Facing)
            .FighterText("posture", "standing, crouching or airborne", (in f) => TelemetryText.Of(f.Posture))
            .FighterText("move", "Name of the running move, or none", (in f) => f.Move)
            .FighterInteger("move_frame", U32, "Ticks the running move has run", (in f) => f.MoveFrame)
            .FighterInteger("stun", U32, "Ticks of hitstun or blockstun left", (in f) => f.StunTicks)
            .FighterInteger("air_actions", U32, "Air actions left before landing", (in f) => f.AirActionsLeft);
    }
}
