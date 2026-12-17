using Unity.Mathematics;
using Unwind.Sim;

namespace Unwind.Input
{
    /// <summary>
    /// Collects device events between two simulation ticks so that nothing shorter than a tick is lost:
    /// a press is held for at least the next sample, and the direction is the strongest seen since the
    /// last sample.
    /// </summary>
    public struct InputLatch
    {
        private Buttons _down;
        private Buttons _pressedSinceSample;
        private float2 _strongest;

        /// <summary>Records buttons going down.</summary>
        /// <param name="buttons">The buttons pressed.</param>
        public void Press(Buttons buttons)
        {
            _down |= buttons;
            _pressedSinceSample |= buttons;
        }

        /// <summary>Records buttons going up.</summary>
        /// <param name="buttons">The buttons released.</param>
        public void Release(Buttons buttons) => _down &= ~buttons;

        /// <summary>Keeps <paramref name="axes"/> when it is further from centre than any vector seen since the last sample.</summary>
        /// <param name="axes">The stick or pad vector, screen space.</param>
        public void OfferDirection(float2 axes)
        {
            if (math.lengthsq(axes) > math.lengthsq(_strongest)) _strongest = axes;
        }

        /// <summary>
        /// The command for this tick: the latched direction, or <paramref name="current"/> when none was
        /// latched, and every button down now or pressed since the last sample. Clears the latch.
        /// </summary>
        /// <param name="current">The stick or pad vector now, screen space.</param>
        public InputCommand Sample(float2 current)
        {
            var direction = NumpadDirection.FromAxes(_strongest.x, _strongest.y);
            if (direction == Direction.Neutral) direction = NumpadDirection.FromAxes(current.x, current.y);

            var command = new InputCommand { Direction = direction, Buttons = _down | _pressedSinceSample };
            _pressedSinceSample = Buttons.None;
            _strongest = float2.zero;
            return command;
        }

        /// <summary>Forgets everything, held buttons included, so nothing carries over into a new match.</summary>
        public void Clear() => this = default;
    }
}
