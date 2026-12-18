using System;
using Unwind.Sim;

namespace Unwind.Telemetry
{
    /// <summary>The text values of the surface. Every string is made once, so publishing never builds one.</summary>
    public static class TelemetryText
    {
        /// <summary>Text for a value outside a known range.</summary>
        public const string Unknown = "unknown";

        /// <summary>Text for no running move.</summary>
        public const string NoMove = "none";

        static readonly string[] MatchPhases = LowerNames<MatchPhase>();
        static readonly string[] CpuPhases = LowerNames<CpuPhase>();
        static readonly string[] Phases = LowerNames<CombatPhase>();
        static readonly string[] Postures = LowerNames<Posture>();
        static readonly string[] Reasons = LowerNames<RoundEndReason>();
        static readonly string[] Controllers = LowerNames<ControllerKind>();

        public static string Of(MatchPhase phase) => At(MatchPhases, (int)phase);
        public static string Of(CpuPhase phase) => At(CpuPhases, (int)phase);

        /// <summary>neutral, startup, active, recovery, hitstun or blockstun.</summary>
        public static string Of(CombatPhase phase) => At(Phases, (int)phase);

        /// <summary>standing, crouching or airborne.</summary>
        public static string Of(Posture posture) => At(Postures, (int)posture);

        /// <summary>knockout or timeout.</summary>
        public static string Of(RoundEndReason reason) => At(Reasons, (int)reason);

        /// <summary>Player number of a slot as consumers count: 1 or 2.</summary>
        /// <summary>none, player or cpu.</summary>
        public static string Of(ControllerKind kind) => At(Controllers, (int)kind);

        public static int Player(int slot) => slot + 1;

        /// <summary>The entry at <paramref name="index"/>, or <see cref="Unknown"/> outside the array.</summary>
        public static string At(string[] names, int index) =>
            index >= 0 && index < names.Length ? names[index] : Unknown;

        static string[] LowerNames<T>() where T : struct, Enum
        {
            var names = Enum.GetNames<T>();
            for (var i = 0; i < names.Length; i++) names[i] = names[i].ToLowerInvariant();
            return names;
        }
    }
}
