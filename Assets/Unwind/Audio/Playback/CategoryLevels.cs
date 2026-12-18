using System;

namespace Unwind.Audio
{
    /// <summary>The volume of each category, its fade, and whether it changed this frame.</summary>
    internal sealed class CategoryLevels
    {
        private static readonly int CategoryCount = Enum.GetValues(typeof(AudioCategory)).Length;

        private readonly float[] _levels = new float[CategoryCount];
        private readonly VolumeFade[] _fades = new VolumeFade[CategoryCount];
        private readonly bool[] _changed = new bool[CategoryCount];

        public CategoryLevels() => Array.Fill(_levels, 1f);

        /// <summary>The current volume of <paramref name="category"/>.</summary>
        public float this[AudioCategory category] => _levels[(int)category];

        /// <summary>True when the volume of <paramref name="category"/> changed since the last <see cref="ClearChanges"/>.</summary>
        public bool Changed(AudioCategory category) => _changed[(int)category];

        /// <summary>Fades <paramref name="category"/> to <paramref name="target"/>, replacing any running fade.</summary>
        public void FadeTo(AudioCategory category, float target, float seconds)
        {
            var i = (int)category;
            _fades[i] = VolumeFade.Begin(ref _levels[i], target, seconds);
            _changed[i] = true;
        }

        /// <summary>Advances every running fade.</summary>
        public void Step(float deltaSeconds)
        {
            for (var i = 0; i < CategoryCount; i++)
            {
                if (!_fades[i].IsRunning) continue;
                _levels[i] = _fades[i].Step(deltaSeconds);
                _changed[i] = true;
            }
        }

        /// <summary>Forgets which categories changed.</summary>
        public void ClearChanges() => Array.Clear(_changed, 0, CategoryCount);
    }
}
