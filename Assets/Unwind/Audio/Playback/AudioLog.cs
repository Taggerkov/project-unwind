using System.Diagnostics;

namespace Unwind.Audio
{
    /// <summary>Authoring and misuse messages, compiled out of release players.</summary>
    internal static class AudioLog
    {
        /// <summary>Logs a warning in the editor and development builds.</summary>
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void Warn(string message) => UnityEngine.Debug.LogWarning("[Audio] " + message);

        /// <summary>Logs an error in the editor and development builds.</summary>
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void Error(string message) => UnityEngine.Debug.LogError("[Audio] " + message);
    }
}
