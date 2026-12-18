namespace Unwind.Telemetry
{
    /// <summary>What a match proclaims that the simulation does not hold: names and codes. Fixed for the match.</summary>
    public struct MatchInfo
    {
        /// <summary>Display name of player one's fighter, as shown on screen.</summary>
        public string NameP1;
        /// <summary>Display name of player two's fighter, as shown on screen.</summary>
        public string NameP2;
        /// <summary>Character code of player one's fighter, stable across languages.</summary>
        public string CharacterP1;
        /// <summary>Character code of player two's fighter, stable across languages.</summary>
        public string CharacterP2;
        /// <summary>Display name of the stage.</summary>
        public string Stage;
    }
}
