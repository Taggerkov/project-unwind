using Unwind.Sim;

namespace Unwind.Presentation
{
    /// <summary>Consecutive ticks with the same stick direction and held buttons, in screen space.</summary>
    public struct InputRun
    {
        /// <summary>Stick direction held.</summary>
        public Direction Direction;

        /// <summary>Buttons held.</summary>
        public Buttons Held;

        /// <summary>Ticks the input was held.</summary>
        public int Ticks;

        /// <summary>A run of one tick of <paramref name="sample"/>.</summary>
        public static InputRun Of(in InputSample sample) => new() { Direction = sample.Direction, Held = sample.Held, Ticks = 1 };

        /// <summary>Whether <paramref name="sample"/> holds the same direction and buttons.</summary>
        public readonly bool Matches(in InputSample sample) => Direction == sample.Direction && Held == sample.Held;
    }
}
