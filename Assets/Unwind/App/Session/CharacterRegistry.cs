using System.Collections.Generic;
using Unwind.Content;

namespace Unwind.App
{
    /// <summary>The content of every character, by <see cref="Data.CombatantDataSO.combatantCode"/>.</summary>
    public sealed class CharacterRegistry
    {
        readonly Dictionary<string, CharacterContent> _characters = new()
        {
            ["Combatant_Redeemer"] = new CharacterContent(Redeemer.Stats, Redeemer.BuildMoves, Redeemer.BuildCpu),
        };

        /// <summary>The content of the character with <paramref name="code"/>.</summary>
        /// <exception cref="KeyNotFoundException">No character has that code.</exception>
        public CharacterContent Get(string code) =>
            code != null && _characters.TryGetValue(code, out var content)
                ? content
                : throw new KeyNotFoundException($"No character content is registered for code '{code}'.");
    }
}
