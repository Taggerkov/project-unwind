namespace Unwind.App
{
    /// <summary>What happened, as far as the game flow is concerned.</summary>
    public enum GameFlowEventKind : byte
    {
        /// <summary>The application is ready to show its first screen.</summary>
        Started,
        /// <summary>Play was confirmed, or character select was asked for.</summary>
        PlayRequested,
        /// <summary>Quit was confirmed.</summary>
        QuitRequested,
        /// <summary>Both characters and the stage were chosen.</summary>
        EncounterChosen,
        /// <summary>The session finished loading.</summary>
        SessionLoaded,
        /// <summary>The session could not be loaded.</summary>
        SessionFailed,
        /// <summary>The running match was decided.</summary>
        MatchOver,
    }
}
