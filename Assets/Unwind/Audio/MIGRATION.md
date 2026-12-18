# Audio: migration at cutover

Each script that existing assets reference takes over the old script's `.meta` (its GUID), so the
assets keep their link: move the old `.meta` onto the new `.cs` path, delete the old script. The
`m_EditorClassIdentifier` lines in the assets are informational; Unity rewrites them on the next save.

## Scripts that assets reference

| New path | Old path (GUID) | Fields |
|---|---|---|
| `Assets/Unwind/Audio/AudioEvent.cs` <- `Assets/Systems/Audio/Shared/AudioEvent.cs` | `b6bea2d8891c48afb0d2f6cb363cbc2b` | `clip`, `category`, `volume`, `speed`, `loop`: unchanged. The property setters are gone (no caller). New read-only `HasClip`. |
| `Assets/Unwind/Audio/AudioSheet.cs` <- `Assets/Systems/Audio/AudioSheet.cs` | `e03a13cda79a415b9bb3b8b847bf5b90` | `AudioEvents` (public field) renamed `audioEvents` (private), with `[FormerlySerializedAs("AudioEvents")]`. Same type, `SerializedDictionary<uint, AudioEvent>`. |
| `Assets/Unwind/Audio/AudioSettings.cs` <- `Assets/Systems/Audio/Shared/AudioSettings.cs` | `0842f58945454ed49240eb1f257b8858` | `poolSize`: unchanged. `backend` dropped, with the `AudioBackend` enum (only `BuiltIn` worked). Unity ignores the stale `backend: 0` line. |
| `Assets/Unwind/Audio/Music/MusicSettings.cs` <- `Assets/Systems/Audio/Subsystems/Music/MusicSettings.cs` | `b0d78be33342d9c36b7ede9afc6c077b` | `menuPlaylist`, `combatPlaylist`: unchanged. |

Assets that use them: `Assets/Resources/AudioSettings.asset`, `Assets/Resources/MusicSettings.asset`,
`Assets/Characters/RDR/RDR_AudioSheet.asset`, `Assets/Characters/Common/Audio/AS_CharCommon.asset`,
and the 73 `AE_*` AudioEvent assets (under `Assets/Characters/Common/Audio/SFX/AE/`,
`Assets/Common/Music/AE/`, `Assets/Systems/UI/Core/Audio/AE/`). Fields of other modules that hold
these types (`UISettings.navigateSound`, `UISettings.confirmSound`, `CombatantBehaviour.audioSheet`)
keep their references once the GUIDs move.

## Enums

| New | Old | Values |
|---|---|---|
| `Unwind.Audio.AudioCategory` | `Systems.Audio.Contracts.AudioCategory` | `Music = 0`, `Sfx = 1` kept. `Ambient = 2` and `Voice = 3` dropped: no asset uses them (6 events are Music, 67 are Sfx). |
| `Unwind.Audio.PlaylistType` | `Systems.Audio.Music.PlaylistType` | `None = 0`, `Menu = 1`, `Combat = 2`, unchanged. |

## Services

| New | Old |
|---|---|
| `AudioPlayer` (`IAudioPlayer`, `IDisposable`) | `AudioManager` with `BuiltInAudio`, `UnityAudioBank`, `UnityAudioPool`, `AudioHandle`, `AudioStream`, `VolumeFader` |
| `MusicPlayer` (`IMusicPlayer`, `IDisposable`) | `MusicManager` with `PlaylistLoader`, `PlaylistSequencer` |
| `AudioHandle` (value type) | the `Guid` returned by `AudioManager.Play` |

Caller changes:

| Old call | New call |
|---|---|
| `AudioManager.Play(ev)` | `IAudioPlayer.Play(ev)` |
| `AudioManager.PreloadAsync(events)` | `IAudioPlayer.PreloadAsync(events)` |
| `sheet.AudioEvents.Values` | `sheet.Entries.Values` |
| `sheet.Get(id)` | `sheet.Get(id)` |
| `MusicManager.ActivatePlaylist(type)` | `IMusicPlayer.ActivatePlaylistAsync(type)` |

Registration in the composition root (Reflex is not referenced by `Unwind.Audio`):

- `AudioSettings` and `MusicSettings` as values (today from `Assets/Resources/`).
- `AudioPlayer` as `IAudioPlayer` and `IDisposable`, registered before `MusicPlayer` so that it is
  disposed after it.
- `MusicPlayer` as `IMusicPlayer` and `IDisposable`, built with a `System.Random` (seeded or not); a
  factory registration avoids putting a bare `System.Random` in the container.

## Editor window

`Assets/Unwind/Audio/Editor/AudioWindow.cs` <- `Assets/Systems/Audio/Editor/AudioWindow.cs`. No asset
references it, so its `.meta` need not move. The menu item is now Unwind, Audio, Player (the old one
was Unwind, Audio, Manager), so both can coexist until cutover.

## Not ported

- Voiceline and Language subsystems (`VoicelineManager`, `VoicelineEvent`, `VoicelinePriority`,
  `QueuedVoiceline`, `PriorityQueue`, `LanguageSystem`, `LocalizationUtility`): never used at
  runtime, no assets.
- The FMOD backend stub, `AudioBackend`, `IAudioService`, `IAudioHandle`, `AudioRequest`,
  `ICategoryProvider`, `IAudioDiagnosticsSource`, `AudioBackendStats`, `AudioPlaybackSnapshot`
  (replaced by `VoiceInfo`).
- Operations nothing in the game called: pause and resume (per sound, per category, music),
  per-sound and per-category speed, `StopAll`, `AwaitCompletionAsync`, `GetClipName`, music
  previous, restart, play by index or by track, toggle pause, `SetSpeed`, and the
  `OnTrackChanged` and `OnPlaylistChanged` events.
