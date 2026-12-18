using System;
using UnityEngine;

namespace Unwind.App
{
    /// <summary>Closes the game the way the platform allows.</summary>
    public static class AppQuit
    {
        /// <summary>Where a Web build goes when the player quits.</summary>
        public const string WebExitUrl = "https://github.com/Taggerkov/project-unwind";

        /// <summary>When set, <see cref="Quit"/> calls it instead of closing the game; for tests that drive the game to its exit.</summary>
        public static Action Override { get; set; }

        /// <summary>
        /// Leaves Play mode in the editor, opens <see cref="WebExitUrl"/> in a Web build, and quits elsewhere;
        /// calls <see cref="Override"/> instead while it is set.
        /// </summary>
        public static void Quit()
        {
            if (Override != null)
            {
                Override();
                return;
            }
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#elif UNITY_WEBGL
            WebInterop.RedirectSameTab(WebExitUrl);
#else
            Application.Quit();
#endif
        }
    }
}
