using Unity.Collections;
using Unity.Entities;

namespace Unwind.Sim
{
    /// <summary>Makes a fighter a CPU. Setup time only: it adds components.</summary>
    public static class CpuSetup
    {
        /// <summary>
        /// Gives the fighter in <paramref name="slot"/> the CPU data, a fresh state and one cooldown per move
        /// hint, and sets its controller to <see cref="ControllerKind.Cpu"/>. The caller keeps ownership of the blob.
        /// </summary>
        public static void Attach(SimWorld sim, int slot, BlobAssetReference<CpuBlob> cpu)
        {
            var fighter = sim.Fighter(slot);
            var em = sim.Entities;
            em.AddComponentData(fighter, new CpuProfile { Value = cpu });
            em.AddComponentData(fighter, CpuState.Begin(0));
            em.AddBuffer<CpuCooldown>(fighter).Resize(cpu.Value.Moves.Length, NativeArrayOptions.ClearMemory);
            var combatant = em.GetComponentData<Combatant>(fighter);
            combatant.Controller = ControllerKind.Cpu;
            em.SetComponentData(fighter, combatant);
        }
    }
}
