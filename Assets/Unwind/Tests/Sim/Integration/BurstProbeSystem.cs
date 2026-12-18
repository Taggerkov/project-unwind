using Unity.Burst;
using Unity.Entities;

namespace Unwind.Sim.Tests.Integration
{
    /// <summary>Counts the updates of <see cref="BurstProbeSystem"/>, and those that ran as managed code.</summary>
    public struct BurstProbe : IComponentData
    {
        /// <summary>Updates run.</summary>
        public int Runs;
        /// <summary>Updates that ran as managed code rather than Burst-compiled code.</summary>
        public int ManagedRuns;
    }

    /// <summary>
    /// A Burst-compiled system that can tell how it ran: a call Burst removes marks every update that
    /// ran as managed code. Shows whether the systems of a world execute as native code yet.
    /// </summary>
    [BurstCompile]
    [DisableAutoCreation]
    public partial struct BurstProbeSystem : ISystem
    {
        /// <summary>Counts one update.</summary>
        [BurstCompile(FloatMode = FloatMode.Deterministic)]
        public void OnUpdate(ref SystemState state)
        {
            var probe = SystemAPI.GetSingletonRW<BurstProbe>();
            probe.ValueRW.Runs++;
            MarkManaged(ref probe.ValueRW.ManagedRuns);
        }

        [BurstDiscard]
        static void MarkManaged(ref int managedRuns) => managedRuns++;
    }
}
