using AYellowpaper.SerializedCollections;
using Unwind.Sim;
using UnityEngine;

namespace Unwind.Presentation
{
    /// <summary>Sprites of the stick directions and buttons, for the input history overlay.</summary>
    [CreateAssetMenu(fileName = "InputIcons", menuName = "Unwind/Dev/Input Icons")]
    public sealed class InputIcons : ScriptableObject
    {
        [SerializeField] private SerializedDictionary<Direction, Sprite> directionalIcons = new();
        [SerializeField] private Sprite lightAttack;
        [SerializeField] private Sprite mediumAttack;
        [SerializeField] private Sprite heavyAttack;
        [SerializeField] private Sprite uniqueAttack;
        [SerializeField] private Sprite guard;
        [SerializeField] private Sprite ability;

        /// <summary>Number of buttons, in the bit order of <see cref="Buttons"/>.</summary>
        public const int ButtonCount = 6;

        /// <summary>The sprite of a stick direction, or null (always null for neutral).</summary>
        public Sprite Of(Direction direction) =>
            direction != Direction.Neutral && directionalIcons.TryGetValue(direction, out var sprite) ? sprite : null;

        /// <summary>The sprite of the button at bit <paramref name="bit"/> of <see cref="Buttons"/> (0 is light).</summary>
        public Sprite OfButton(int bit) => bit switch
        {
            0 => lightAttack,
            1 => mediumAttack,
            2 => heavyAttack,
            3 => uniqueAttack,
            4 => guard,
            5 => ability,
            _ => null,
        };
    }
}
