using System;
using Unity.Entities;

namespace Unwind.Sim
{
    /// <summary>Per-tick behaviours a move program has switched on.</summary>
    [Flags]
    public enum MoveDrivers : byte
    {
        None = 0,
        DriveVelocity = 1,
        ScaleVelocity = 2,
        EndOnRelease = 4,
    }

    /// <summary>The move interpreter's own bookkeeping for the running move.</summary>
    public struct MoveRuntime : IComponentData
    {
        /// <summary>Index of the next instruction to run.</summary>
        public short Pc;
        /// <summary>Hits offered so far by this move; the last one's id.</summary>
        public uint HitCount;
        /// <summary>Stick at entry, character space.</summary>
        public Direction EntryStick;
        /// <summary>Direction of the matched input, watched by a negative edge.</summary>
        public Direction EdgeDirection;
        /// <summary>Buttons of the matched input, watched by a negative edge.</summary>
        public Buttons EdgeButtons;
        /// <summary>Per-tick behaviours switched on.</summary>
        public MoveDrivers Drivers;
        /// <summary>Forward speed the velocity driver aims at.</summary>
        public float DriveSpeed;
        /// <summary>Acceleration of the velocity driver, per second.</summary>
        public float DriveAcceleration;
        /// <summary>Per-tick factor of the velocity scaler.</summary>
        public float ScaleFactor;
        /// <summary>Move started on landing, or -1.</summary>
        public short LandMove;
        /// <summary>Sound played when this move deals a hit, or -1.</summary>
        public short HitSound;
        /// <summary>The fighter touched down since the move started.</summary>
        public bool Landed;

        /// <summary>Bookkeeping for a move entered with the given input; also the idle state with defaults.</summary>
        public static MoveRuntime Begin(Direction entryStick, Direction edgeDirection, Buttons edgeButtons) => new MoveRuntime
        {
            EntryStick = entryStick,
            EdgeDirection = edgeDirection,
            EdgeButtons = edgeButtons,
            LandMove = -1,
            HitSound = -1,
        };

        /// <summary>True when the driver is on.</summary>
        public readonly bool Has(MoveDrivers driver) => (Drivers & driver) != 0;
    }
}
