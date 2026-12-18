namespace Unwind.App
{
    /// <summary>Where the global systems are: the prefab in Resources and each component's object under its root. The only place these names appear.</summary>
    public static class GlobalSystemsPaths
    {
        /// <summary>Name of the prefab under a Resources folder.</summary>
        public const string Prefab = "GlobalSystems";

        /// <summary>Name given to the instance.</summary>
        public const string InstanceName = "[Global Systems]";

        /// <summary>Object whose children hold the main menu canvas.</summary>
        public const string MainMenu = "MainMenu";

        /// <summary>Object whose children hold the character select canvas.</summary>
        public const string CharacterSelect = "CharacterSelect";

        /// <summary>The fight overlay.</summary>
        public const string Hud = "Combat/CombatUICanvas";

        /// <summary>The fight camera.</summary>
        public const string Camera = "Combat/CombatCamera";

        /// <summary>The hitbox overlay; optional.</summary>
        public const string HitboxOverlay = "Combat/DebugInformation/CollisionVisualizer";

        /// <summary>The input history overlay; optional.</summary>
        public const string InputHistoryOverlay = "Combat/DebugInformation/InputHistoryVisualizer";

        /// <summary>The fade overlay.</summary>
        public const string TransitionOverlay = "Transition/TransitionCanvas/Overlay";
    }
}
