using Reflex.Core;
using Unity.Scripting.LifecycleManagement;

namespace Unwind.App
{
    /// <summary>Releases the running game before its code is unloaded, so no service, subscription or static outlives it.</summary>
    public static partial class CodeUnload
    {
        [OnCodeUnloading]
        static void Release()
        {
            Container.RootContainer?.Dispose();
            AppQuit.Override = null;
        }
    }
}
