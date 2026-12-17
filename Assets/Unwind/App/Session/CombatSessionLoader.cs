using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Unwind.Audio;
using Unwind.Data;
using Unwind.Input;
using Unwind.Presentation;
using Unwind.Telemetry;

namespace Unwind.App
{
    /// <summary>
    /// Loads a combat session: the encounter's assets, the simulation, both fighters' sounds, then binds the
    /// presenter and proclaims the match. A load that fails or is cancelled releases what it took.
    /// </summary>
    public sealed class CombatSessionLoader
    {
        readonly CharacterRegistry _characters;
        readonly PlayerRegistry _players;
        readonly IAudioPlayer _audio;
        readonly CombatPresenter _presenter;
        readonly DevOverlays _overlays;
        readonly KerygmaTelemetry _telemetry;

        /// <summary>A loader drawing on the given services.</summary>
        public CombatSessionLoader(CharacterRegistry characters, PlayerRegistry players, IAudioPlayer audio,
            CombatPresenter presenter, DevOverlays overlays, KerygmaTelemetry telemetry)
        {
            _characters = characters;
            _players = players;
            _audio = audio;
            _presenter = presenter;
            _overlays = overlays;
            _telemetry = telemetry;
        }

        /// <summary>Loads the session of <paramref name="encounter"/>, shown and proclaimed but not started.</summary>
        /// <param name="encounter">Both characters, the stage and their display names.</param>
        /// <param name="cancellationToken">Stops the load between steps; what was taken is released.</param>
        public async UniTask<CombatSession> LoadAsync(CombatEncounterData encounter, CancellationToken cancellationToken)
        {
            var cleanup = new CleanupStack();
            try
            {
                var loaded = await EncounterLoader.LoadAsync(encounter, cleanup, cancellationToken);
                var (sim, controllers) = SimulationBuilder.Build(loaded, _characters, _players, cleanup);
                await PreloadSoundsAsync(loaded, cleanup);
                cancellationToken.ThrowIfCancellationRequested();

                _presenter.Bind(sim, loaded.ViewP1, loaded.ViewP2);
                cleanup.Push(_presenter.Unbind);
                _overlays.AfterBind(sim);
                _telemetry.EnterMatch(sim, Info(encounter, loaded));
                cleanup.Push(_telemetry.LeaveMatch);
                return new CombatSession(sim, controllers, _presenter, cleanup);
            }
            catch
            {
                await cleanup.UnwindAsync();
                throw;
            }
        }

        UniTask PreloadSoundsAsync(LoadedEncounter loaded, CleanupStack cleanup)
        {
            var loads = new List<UniTask>();
            for (var slot = 0; slot < 2; slot++)
            {
                var sheet = loaded.View(slot).AudioSheet;
                if (!sheet) continue;
                foreach (var sound in sheet.Entries.Values) loads.Add(PreloadAsync(sound, cleanup));
            }
            return UniTask.WhenAll(loads);
        }

        /// <summary>Preloads one sound and pushes its release; a sound that fails to load is logged and left out.</summary>
        async UniTask PreloadAsync(AudioEvent sound, CleanupStack cleanup)
        {
            try
            {
                await _audio.PreloadAsync(sound);
                cleanup.Push(() => _audio.Unload(sound));
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        static MatchInfo Info(in CombatEncounterData encounter, LoadedEncounter loaded) => new()
        {
            NameP1 = encounter.Combatant0Name,
            NameP2 = encounter.Combatant1Name,
            CharacterP1 = loaded.DataP1.combatantCode,
            CharacterP2 = loaded.DataP2.combatantCode,
            Stage = encounter.StageName,
        };
    }
}
