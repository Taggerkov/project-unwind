using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Unwind.App
{
    /// <summary>
    /// Releases of acquired resources, run in reverse order of acquisition. A load pushes each release
    /// as soon as its resource exists, so unwinding undoes a finished load and a half-finished one alike.
    /// </summary>
    public sealed class CleanupStack
    {
        readonly Stack<Func<UniTask>> _releases = new();

        /// <summary>Adds a release that completes at once.</summary>
        public void Push(Action release) => _releases.Push(() =>
        {
            release();
            return UniTask.CompletedTask;
        });

        /// <summary>Adds a release that completes later.</summary>
        public void Push(Func<UniTask> release) => _releases.Push(release);

        /// <summary>Runs every release, newest first. A release that fails is logged and the rest still run.</summary>
        public async UniTask UnwindAsync()
        {
            while (_releases.TryPop(out var release))
            {
                try
                {
                    await release();
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
            }
        }
    }
}
