using Unwind.Data;
using Unwind.Presentation;

namespace Unwind.App
{
    /// <summary>The assets of an encounter once loaded: both characters' data and views, and the spawn marker of the stage.</summary>
    /// <param name="DataP1">Data of player one's character.</param>
    /// <param name="DataP2">Data of player two's character.</param>
    /// <param name="ViewP1">Spawned view of player one's fighter.</param>
    /// <param name="ViewP2">Spawned view of player two's fighter.</param>
    /// <param name="Spawns">The stage's spawn marker.</param>
    public sealed record LoadedEncounter(
        CombatantDataSO DataP1,
        CombatantDataSO DataP2,
        FighterView ViewP1,
        FighterView ViewP2,
        CombatantSpawnMarker Spawns)
    {
        /// <summary>Data of the character in <paramref name="slot"/>.</summary>
        public CombatantDataSO Data(int slot) => slot == 0 ? DataP1 : DataP2;

        /// <summary>View of the fighter in <paramref name="slot"/>.</summary>
        public FighterView View(int slot) => slot == 0 ? ViewP1 : ViewP2;
    }
}
