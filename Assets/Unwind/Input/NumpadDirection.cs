using Unwind.Sim;

namespace Unwind.Input
{
    /// <summary>Converts a stick or pad vector to a numpad <see cref="Direction"/>.</summary>
    public static class NumpadDirection
    {
        /// <summary>An axis must exceed this magnitude to count; below it the axis is centred.</summary>
        public const float DeadZone = 0.3f;

        /// <summary>The numpad direction of a vector, screen space (positive x is right, positive y is up).</summary>
        /// <param name="x">Horizontal axis.</param>
        /// <param name="y">Vertical axis.</param>
        public static Direction FromAxes(float x, float y)
        {
            var column = Sign(x); // -1 left, 0 centre, 1 right
            var row = Sign(y);    // -1 down, 0 centre, 1 up
            if (column == 0 && row == 0) return Direction.Neutral;
            return (Direction)(5 + column + 3 * row);
        }

        private static int Sign(float axis) => axis > DeadZone ? 1 : axis < -DeadZone ? -1 : 0;
    }
}
