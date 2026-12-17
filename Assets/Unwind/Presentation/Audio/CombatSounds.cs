using Unwind.Audio;

namespace Unwind.Presentation
{
    /// <summary>Plays the sounds the simulation asks for, from the audio sheet of the fighter that made them.</summary>
    public sealed class CombatSounds
    {
        readonly IAudioPlayer _player;
        readonly AudioSheet[] _sheets = new AudioSheet[2];

        /// <summary>Plays through <paramref name="player"/>.</summary>
        public CombatSounds(IAudioPlayer player) => _player = player;

        /// <summary>Uses the sheets of the two fighters; their events must already be preloaded.</summary>
        public void Bind(AudioSheet playerOne, AudioSheet playerTwo)
        {
            _sheets[0] = playerOne;
            _sheets[1] = playerTwo;
        }

        /// <summary>Lets go of the sheets.</summary>
        public void Unbind() => _sheets[0] = _sheets[1] = null;

        /// <summary>Plays entry <paramref name="index"/> of the sheet of fighter <paramref name="slot"/>; a missing entry is reported by the sheet.</summary>
        public void Play(int slot, int index)
        {
            var sheet = _sheets[slot];
            if (sheet) _player.Play(sheet.Get((uint)index));
        }
    }
}
