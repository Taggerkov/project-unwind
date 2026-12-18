using UnityEngine;

namespace Unwind.Editor.Dev
{
    /// <summary>Opens the development console whenever Play mode starts.</summary>
    internal static partial class DevConsoleAutoOpen
    {
        [OnEnteringPlayMode]
        static void Open() => DevConsoleWindow.Open();
    }
}
