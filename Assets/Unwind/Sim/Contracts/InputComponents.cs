using Unity.Collections;
using Unity.Entities;

namespace Unwind.Sim
{
    /// <summary>What a controller holds this tick. Direction is screen space: 6 is screen right.</summary>
    public struct InputCommand : IComponentData
    {
        public Direction Direction;
        public Buttons Buttons;
    }

    /// <summary>One recorded tick of input, screen space.</summary>
    [InternalBufferCapacity(InputView.Capacity)]
    public struct InputSample : IBufferElementData
    {
        public Direction Direction;
        public Buttons Held;
        public Buttons Pressed;
        public Buttons Released;
    }

    /// <summary>Position in the ring of <see cref="InputSample"/>. The buffer always has Capacity elements.</summary>
    public struct InputCursor : IComponentData
    {
        /// <summary>Index of the newest sample.</summary>
        public int Head;
        /// <summary>Samples recorded since the last flush, at most Capacity.</summary>
        public int Count;
    }

    /// <summary>Read access to a fighter's input history in character space (6 is forward).</summary>
    public readonly struct InputView
    {
        public const int Capacity = 120;

        readonly NativeArray<InputSample> _ring;
        readonly int _head;
        public readonly int Count;
        public readonly sbyte Facing;

        public InputView(NativeArray<InputSample> ring, InputCursor cursor, sbyte facing)
        {
            _ring = ring;
            _head = cursor.Head;
            Count = cursor.Count;
            Facing = facing;
        }

        /// <summary>The sample recorded <paramref name="ticksAgo"/> ticks ago (0 is this tick), in character space. Past the recorded history it is neutral.</summary>
        public InputSample At(int ticksAgo)
        {
            if (ticksAgo < 0 || ticksAgo >= Count) return default;
            var sample = _ring[(_head - ticksAgo + Capacity * 2) % Capacity];
            sample.Direction = Directions.Mirror(sample.Direction, Facing);
            return sample;
        }

        public InputSample Current => At(0);
    }

    public static class Directions
    {
        /// <summary>Screen space to character space and back: flips left and right when facing left.</summary>
        public static Direction Mirror(Direction direction, sbyte facing)
        {
            if (facing >= 0 || direction == Direction.Neutral) return direction;
            var column = ((int)direction - 1) % 3; // 0 back, 1 centre, 2 forward
            return (Direction)((int)direction + (1 - column) * 2);
        }

        public static bool IsBack(Direction d) => d is Direction.Back or Direction.DownBack or Direction.UpBack;
        public static bool IsForward(Direction d) => d is Direction.Forward or Direction.DownForward or Direction.UpForward;
        public static bool IsDown(Direction d) => d is Direction.Down or Direction.DownBack or Direction.DownForward;
        public static bool IsUp(Direction d) => d is Direction.Up or Direction.UpBack or Direction.UpForward;
    }
}
