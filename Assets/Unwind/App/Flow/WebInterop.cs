#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;

namespace Unwind.App
{
    /// <summary>The browser functions of <c>Assets/Plugins/WebGL/WebInterop.jslib</c>; Web builds only.</summary>
    internal static class WebInterop
    {
        /// <summary>Navigates the current browser tab to <paramref name="url"/>.</summary>
        [DllImport("__Internal")]
        public static extern void RedirectSameTab(string url);
    }
}
#endif
