using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;
using Unwind.Data;
using Unwind.Presentation;

namespace Unwind.App
{
    /// <summary>
    /// Loads the assets of an encounter through Addressables: the stage entry and both characters' data,
    /// then the stage scene, additively, and both character prefabs at the stage's spawn points, turned as
    /// the spawn points are. Each
    /// handle's release is pushed as soon as the handle completes; cancellation is honoured between steps.
    /// </summary>
    public static class EncounterLoader
    {
        /// <summary>Loads everything <paramref name="encounter"/> names.</summary>
        /// <param name="encounter">Both characters and the stage.</param>
        /// <param name="cleanup">Receives the release of every handle taken.</param>
        /// <param name="cancellationToken">Stops the load between steps.</param>
        /// <exception cref="InvalidOperationException">A load failed, the stage has no spawn marker, or a prefab has no <see cref="FighterView"/>.</exception>
        public static async UniTask<LoadedEncounter> LoadAsync(CombatEncounterData encounter, CleanupStack cleanup, CancellationToken cancellationToken)
        {
            var (stage, dataP1, dataP2) = await UniTask.WhenAll(
                LoadAssetAsync(encounter.Stage, cleanup),
                LoadAssetAsync(encounter.Combatant0, cleanup),
                LoadAssetAsync(encounter.Combatant1, cleanup));
            cancellationToken.ThrowIfCancellationRequested();

            var scene = await LoadSceneAsync(Result(stage), cleanup);
            cancellationToken.ThrowIfCancellationRequested();

            var spawns = FindSpawnMarker(Result(scene).Scene);
            var (prefabP1, prefabP2) = await UniTask.WhenAll(
                SpawnAsync(Result(dataP1), SpawnPoint(spawns, 0), cleanup),
                SpawnAsync(Result(dataP2), SpawnPoint(spawns, 1), cleanup));
            cancellationToken.ThrowIfCancellationRequested();

            return new LoadedEncounter(Result(dataP1), Result(dataP2), ViewOf(Result(prefabP1)), ViewOf(Result(prefabP2)), spawns);
        }

        static async UniTask<AsyncOperationHandle<T>> LoadAssetAsync<T>(AssetReferenceT<T> reference, CleanupStack cleanup) where T : UnityEngine.Object
        {
            var handle = Addressables.LoadAssetAsync<T>(reference);
            await Completion(handle);
            cleanup.Push(() => Addressables.Release(handle));
            return handle;
        }

        static async UniTask<AsyncOperationHandle<SceneInstance>> LoadSceneAsync(StageEntrySO stage, CleanupStack cleanup)
        {
            // By GUID, which the catalogue includes, so the scene can move or be readdressed.
            var handle = Addressables.LoadSceneAsync(stage.sceneReference.Guid, LoadSceneMode.Additive);
            await Completion(handle);
            if (handle.Status == AsyncOperationStatus.Succeeded) cleanup.Push(() => Addressables.UnloadSceneAsync(handle).ToUniTask());
            else cleanup.Push(() => Addressables.Release(handle));
            return handle;
        }

        static async UniTask<AsyncOperationHandle<GameObject>> SpawnAsync(CombatantDataSO data, Transform spawnPoint, CleanupStack cleanup)
        {
            var handle = data.combatantPrefabReference.InstantiateAsync(spawnPoint.position, spawnPoint.rotation);
            await Completion(handle);
            cleanup.Push(() => Addressables.ReleaseInstance(handle));
            return handle;
        }

        static Transform SpawnPoint(CombatantSpawnMarker spawns, int slot)
        {
            var point = spawns.SpawnPoint(slot);
            return point ? point : throw new InvalidOperationException($"The stage's spawn marker has no spawn point for slot {slot}.");
        }

        static FighterView ViewOf(GameObject fighter) =>
            fighter.TryGetComponent(out FighterView view)
                ? view
                : throw new InvalidOperationException($"The character prefab '{fighter.name}' has no {nameof(FighterView)}.");

        static CombatantSpawnMarker FindSpawnMarker(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                var marker = root.GetComponentInChildren<CombatantSpawnMarker>(true);
                if (marker) return marker;
            }
            throw new InvalidOperationException($"The stage scene '{scene.name}' has no {nameof(CombatantSpawnMarker)}.");
        }

        /// <summary>Waits for the operation to end without throwing, so a failed handle is still released.</summary>
        static async UniTask Completion<T>(AsyncOperationHandle<T> handle)
        {
            while (!handle.IsDone) await UniTask.Yield();
        }

        /// <summary>The result of a finished operation; throws its error when it failed.</summary>
        static T Result<T>(AsyncOperationHandle<T> handle) =>
            handle.Status == AsyncOperationStatus.Succeeded
                ? handle.Result
                : throw new InvalidOperationException($"Loading '{handle.DebugName}' failed.", handle.OperationException);
    }
}
