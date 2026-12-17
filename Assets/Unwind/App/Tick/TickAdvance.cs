namespace Unwind.App
{
    /// <summary>What one frame of the tick clock yields.</summary>
    /// <param name="Steps">Simulation steps to take this frame.</param>
    /// <param name="Accumulator">Seconds carried to the next frame, less than one tick.</param>
    /// <param name="Alpha">Fraction of a tick in the accumulator, 0 to 1: how far rendering stands between the last two steps.</param>
    public readonly record struct TickAdvance(int Steps, float Accumulator, float Alpha);
}
