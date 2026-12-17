using UnityEngine;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Unwind.Audio
{
    /// <summary>One clip load and the number of preloads that hold it.</summary>
    internal sealed class ClipEntry
    {
        public ClipEntry(AsyncOperationHandle<AudioClip> operation) => Operation = operation;

        /// <summary>The Addressables load of the clip.</summary>
        public AsyncOperationHandle<AudioClip> Operation { get; }

        /// <summary>Preloads not yet released.</summary>
        public int References { get; set; }

        /// <summary>True when the load succeeded.</summary>
        public bool IsLoaded => Operation.IsDone && Operation.Status == AsyncOperationStatus.Succeeded;
    }
}
