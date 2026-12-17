using Unity.Collections;
using Unity.Mathematics;

namespace Unwind.Sim
{
    /// <summary>One tick of a CPU fighter: perceive, count cooldowns down, decide.</summary>
    public static class CpuBrain
    {
        /// <summary>
        /// The screen-space input the CPU holds this tick. Updates <paramref name="state"/> and
        /// <paramref name="cooldowns"/> (one per move hint of <paramref name="cpu"/>) and draws from
        /// <paramref name="rng"/>. Outside a fight it holds neutral and changes nothing.
        /// </summary>
        public static InputCommand Step(ref CpuState state, NativeArray<CpuCooldown> cooldowns, in CpuObservation seen, ref CpuBlob cpu, ref Random rng)
        {
            if (!seen.Fighting) return default;
            CpuPerception.Observe(ref state, cooldowns, seen, ref cpu);
            CpuPerception.TickCooldowns(ref state, cooldowns);
            return CpuDecision.Decide(ref state, cooldowns, seen, ref cpu, ref rng);
        }
    }
}
