namespace Unwind.App
{
    /// <summary>Something the game flow asks the shell to do, in the order given.</summary>
    public enum GameEffect : byte
    {
        /// <summary>Shows the title screen.</summary>
        ShowMainMenu,
        /// <summary>Shows character and stage select.</summary>
        ShowCharacterSelect,
        /// <summary>Plays the menu playlist.</summary>
        PlayMenuMusic,
        /// <summary>Plays the combat playlist.</summary>
        PlayCombatMusic,
        /// <summary>Fades to black and loads the session of the state's encounter; reports success or failure as an event.</summary>
        LoadSession,
        /// <summary>Starts the loaded match and fades in.</summary>
        StartMatch,
        /// <summary>Stops showing the match, fades to black and disposes of the session.</summary>
        EndSession,
        /// <summary>Closes the game.</summary>
        Quit,
    }
}
