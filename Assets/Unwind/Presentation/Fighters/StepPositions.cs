using Unity.Mathematics;

namespace Unwind.Presentation
{
    /// <summary>A position at the last two simulation steps, blended for rendering between them.</summary>
    public struct StepPositions
    {
        /// <summary>Position after the step before the last.</summary>
        public float2 Previous;

        /// <summary>Position after the last step.</summary>
        public float2 Current;

        /// <summary>Records the position of a new step.</summary>
        public void Push(float2 position)
        {
            Previous = Current;
            Current = position;
        }

        /// <summary>Forgets the motion of the last step, so a teleport is not drawn as a slide.</summary>
        public void Snap() => Previous = Current;

        /// <summary>The position at <paramref name="alpha"/> between the two steps (0 is the previous, 1 the current).</summary>
        public readonly float2 At(float alpha) => math.lerp(Previous, Current, math.saturate(alpha));
    }
}
