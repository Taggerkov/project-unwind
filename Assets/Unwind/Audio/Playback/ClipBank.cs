using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Unwind.Audio
{
    /// <summary>Reference-counted Addressables clip loads, keyed by asset GUID.</summary>
    internal sealed class ClipBank : IDisposable
    {
        private readonly Dictionary<string, ClipEntry> _entries = new();

        /// <summary>Clips loaded or loading.</summary>
        public int Count => _entries.Count;

        /// <summary>Takes one reference on the clip of <paramref name="key"/>, starting its load if needed, and waits for it.</summary>
        /// <exception cref="OperationCanceledException">The wait was cancelled; the reference is released.</exception>
        /// <exception cref="Exception">The load failed; the reference is released.</exception>
        public async UniTask LoadAsync(string key, CancellationToken cancellationToken)
        {
            if (!_entries.TryGetValue(key, out var entry))
            {
                entry = new ClipEntry(Addressables.LoadAssetAsync<AudioClip>(key));
                _entries.Add(key, entry);
            }

            entry.References++;
            try
            {
                // The token is attached outside: UniTask's handle source, cancelled by its own token, stays
                // subscribed to the handle and returns to its pool, so a later await could be completed by this load.
                await entry.Operation.ToUniTask().AttachExternalCancellation(cancellationToken);
            }
            catch
            {
                Release(key, entry);
                throw;
            }
        }

        /// <summary>Returns the clip of <paramref name="key"/> when it has finished loading.</summary>
        public bool TryGetClip(string key, out AudioClip clip)
        {
            var loaded = _entries.TryGetValue(key, out var entry) && entry.IsLoaded;
            clip = loaded ? entry.Operation.Result : null;
            return loaded;
        }

        /// <summary>Drops one reference on the clip of <paramref name="key"/>; the last one frees it.</summary>
        public void Release(string key)
        {
            if (_entries.TryGetValue(key, out var entry)) Release(key, entry);
        }

        /// <summary>Frees every clip, whatever its references.</summary>
        public void Dispose()
        {
            foreach (var entry in _entries.Values) Free(entry.Operation);
            _entries.Clear();
        }

        private void Release(string key, ClipEntry entry)
        {
            if (!_entries.TryGetValue(key, out var current) || current != entry) return;
            if (--entry.References > 0) return;
            _entries.Remove(key);
            Free(entry.Operation);
        }

        private static void Free(AsyncOperationHandle<AudioClip> operation)
        {
            if (operation.IsDone) Addressables.Release(operation);
            else operation.ReleaseHandleOnCompletion();
        }
    }
}
