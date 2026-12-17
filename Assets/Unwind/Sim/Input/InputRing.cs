using Unity.Collections;
using Unity.Mathematics;

namespace Unwind.Sim
{
    /// <summary>Recording of controller input into a fighter's <see cref="InputSample"/> ring.</summary>
    public static class InputRing
    {
        /// <summary>
        /// Writes <paramref name="command"/> as the newest sample of <paramref name="ring"/> and returns
        /// the advanced cursor. Edges are taken against the previous sample, or against neutral when
        /// the history was flushed (Count 0).
        /// </summary>
        public static InputCursor Push(NativeArray<InputSample> ring, InputCursor cursor, InputCommand command)
        {
            var previous = cursor.Count == 0 ? default : ring[cursor.Head];
            var head = (cursor.Head + 1) % InputView.Capacity;
            ring[head] = Sample(previous, command);
            return new InputCursor { Head = head, Count = math.min(cursor.Count + 1, InputView.Capacity) };
        }

        /// <summary>The sample <paramref name="command"/> makes when it follows <paramref name="previous"/>.</summary>
        public static InputSample Sample(in InputSample previous, InputCommand command) => new InputSample
        {
            Direction = command.Direction,
            Held = command.Buttons,
            Pressed = command.Buttons & ~previous.Held,
            Released = previous.Held & ~command.Buttons,
        };
    }
}
