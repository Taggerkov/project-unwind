namespace Unwind.App
{
    /// <summary>Where the game is in its flow.</summary>
    public enum GamePhase : byte
    {
        /// <summary>Nothing shown yet; the flow has not started.</summary>
        Boot,
        /// <summary>The title screen.</summary>
        MainMenu,
        /// <summary>Character and stage select.</summary>
        CharacterSelect,
        /// <summary>A combat session is loading behind a black screen.</summary>
        Loading,
        /// <summary>A match is running.</summary>
        Combat,
        /// <summary>The game is closing.</summary>
        Quitting,
    }
}
