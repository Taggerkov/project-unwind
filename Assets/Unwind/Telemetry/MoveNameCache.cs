using Unwind.Sim;

namespace Unwind.Telemetry
{
    /// <summary>The move names of one fighter's move set, made into strings once per match.</summary>
    sealed class MoveNameCache
    {
        string[] _names = System.Array.Empty<string>();

        /// <summary>Reads the names from the fighter's <see cref="MoveSet"/>; none when it has no move set.</summary>
        public void Load(SimWorld sim, int slot)
        {
            var fighter = sim.Fighter(slot);
            if (!sim.Entities.HasComponent<MoveSet>(fighter))
            {
                _names = System.Array.Empty<string>();
                return;
            }
            ref var moves = ref sim.Get<MoveSet>(fighter).Value.Value.Moves;
            _names = new string[moves.Length];
            for (var i = 0; i < moves.Length; i++) _names[i] = moves[i].Name.ToString();
        }

        /// <summary>Name of a move id: <see cref="TelemetryText.NoMove"/> for -1, <see cref="TelemetryText.Unknown"/> outside the set.</summary>
        public string Of(int moveId) => moveId < 0 ? TelemetryText.NoMove : TelemetryText.At(_names, moveId);
    }
}
