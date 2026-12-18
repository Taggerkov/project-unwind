using Unity.Burst;
using Unity.Entities;

namespace Unwind.Sim
{
    /// <summary>Pushes each fighter's <see cref="InputCommand"/> into its <see cref="InputSample"/> ring.</summary>
    [BurstCompile]
    public partial struct InputRecordSystem : ISystem
    {
        /// <summary>Records one sample per fighter.</summary>
        [BurstCompile(FloatMode = FloatMode.Deterministic)]
        public void OnUpdate(ref SystemState state)
        {
            foreach (var (command, cursor, samples) in
                     SystemAPI.Query<RefRO<InputCommand>, RefRW<InputCursor>, DynamicBuffer<InputSample>>())
                cursor.ValueRW = InputRing.Push(samples.AsNativeArray(), cursor.ValueRO, command.ValueRO);
        }
    }
}
