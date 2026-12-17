using System;

namespace Unwind.Audio
{
    /// <summary>Refers to one playing sound. The default value refers to none; a handle goes stale when its sound ends.</summary>
    public readonly struct AudioHandle : IEquatable<AudioHandle>
    {
        internal AudioHandle(int slot, int generation)
        {
            Slot = slot;
            Generation = generation;
        }

        /// <summary>Index of the voice that plays the sound.</summary>
        internal int Slot { get; }

        /// <summary>Use count of the voice when the sound started; zero for the default handle.</summary>
        internal int Generation { get; }

        /// <summary>True when the handle came from a successful play, whether or not the sound still plays.</summary>
        public bool IsAssigned => Generation != 0;

        /// <inheritdoc/>
        public bool Equals(AudioHandle other) => Slot == other.Slot && Generation == other.Generation;

        /// <inheritdoc/>
        public override bool Equals(object obj) => obj is AudioHandle other && Equals(other);

        /// <inheritdoc/>
        public override int GetHashCode() => HashCode.Combine(Slot, Generation);

        /// <summary>True when both handles refer to the same sound.</summary>
        public static bool operator ==(AudioHandle left, AudioHandle right) => left.Equals(right);

        /// <summary>True when the handles refer to different sounds.</summary>
        public static bool operator !=(AudioHandle left, AudioHandle right) => !left.Equals(right);
    }
}
