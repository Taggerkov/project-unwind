# Unwind.UI: migration at cutover

Each script that existing assets reference takes over the old script's `.meta` (its GUID): delete the
`.meta` the editor generated for the new script, move the old `.meta` next to it, delete the old script.
Field names and types are unchanged, so no `[FormerlySerializedAs]` is needed and no prefab or asset
needs a hand edit. The `m_EditorClassIdentifier` lines are informational; Unity rewrites them on save.

## Scripts that assets reference

| New path <- old path | GUID | Fields and assets |
|---|---|---|
| `Assets/Unwind/UI/UIMetadata.cs` <- `Assets/Systems/UI/Core/UIMetadata.cs` | `bbd825262c6de5b488872d2eb2a44563` | `value` unchanged. `CombatantSelectionButton.prefab`, `StageSelectionButton.prefab`, and the `value` overrides in `Canvas - Combatant Selection.prefab` (all under `Assets/Systems/UI/Menu/CombatantSelect/`). |
| `Assets/Unwind/UI/CombatantSelect/CombatantSelectionButtonBinder.cs` <- `Assets/Systems/UI/Menu/CombatantSelect/CombatantSelectionButtonBinder.cs` | `1cbeb6a16bc14694794eff9495ebf330` | `combatantNameText`, `combatantThumbnailImage` unchanged. `CombatantSelectionButton.prefab`. |
| `Assets/Unwind/UI/CombatantSelect/StageSelectionButtonBinder.cs` <- `Assets/Systems/UI/Menu/CombatantSelect/StageSelectionButtonBinder.cs` | `0752b3ca39d24d24d800339290ba1d81` | `stageImage`, `stageNameText`, `displayNameOverride` unchanged. `StageSelectionButton.prefab` and its override in `Canvas - Combatant Selection.prefab`. |
| `Assets/Unwind/UI/Transition/TransitionOverlay.cs` <- `Assets/Systems/UI/Core/Transition/TransitionOverlay.cs` | `0a1b24c1722c17d46a93aebfcec719ab` | `canvasGroup` unchanged. `Assets/Systems/UI/Core/Transition/TransitionCanvas.prefab` (nested in `GlobalSystems.prefab`). |
| `Assets/Unwind/UI/UISettings.cs` <- `Assets/Systems/UI/Core/UISettings.cs` | `f9d34ff3e3509ed8790b4b430e152e45` | `navigateSound`, `confirmSound`, `player0Colour`, `player1Colour` unchanged; the sound fields are now `Unwind.Audio.AudioEvent`, which resolve once the Audio GUIDs move (see `Assets/Unwind/Audio/MIGRATION.md`). `Assets/Resources/UISettings.asset`. The create menu is now Unwind, UI, Settings. |

`Assets/Resources/CursorGroup.prefab` holds no script of this module; it is still loaded by name
(`CursorGroup`, children `P0Cursor`, `P1Cursor`, `SharedCursor`).

## Types replaced

| New | Old |
|---|---|
| `UIManager` | `Systems.UI.UIManager` |
| `MenuScreen` (abstract class, internal members) | `IUIScreen` |
| `IMenuContext` (internal) | `IUIContext` |
| `CursorMode` (internal) | `Systems.UI.Contracts.CursorMode` |
| `CursorController` (internal) | `Systems.UI.Core.CursorController` |
| `FadeTransition` (internal, driven through `UIManager`) | `TransitionManager` |
| `MenuPlayer` (internal) | `PlayerLinker.OnUISubmit`, `OnUINavigate` |
| `Hierarchy` (internal) | `UIElementFinder` |
| `MainMenuScreen`, `HelpScroller` (internal) | `MainMenuScreen`, `HelpScrollController` |
| `CombatantSelectScreen` with `SelectionFlow`, `SelectionState`, `SelectionEvent` | `CombatantSelectScreen`, `CombatantSelectState` |

Caller changes:

| Old call | New call |
|---|---|
| `new MainMenuScreen(new MainMenuCanvas(canvas))` | `new MainMenuScreen(canvas)` |
| `new CombatantSelectScreen(new CombatantSelectCanvas(canvas))` | `new CombatantSelectScreen(canvas)` |
| `new UIManager(registry, audioManager, settings, overlay)` | `new UIManager(registry, audioPlayer, settings, overlay)` (`IAudioPlayer`) |
| `await uiManager.Show(screen)` | `await uiManager.ShowAsync(screen, cancellationToken)` |
| `uiManager.ExitCurrent()` | `uiManager.Hide()` |
| `await uiManager.BeginLoading()` | `await uiManager.FadeToBlackAsync(cancellationToken)` |
| `uiManager.EndLoading()` | `uiManager.FadeFromBlack()` |
| `mainMenu.OnPlayRequested`, `OnQuitRequested` | `mainMenu.PlayRequested`, `QuitRequested` |
| `select.OnEncounterReady` | `select.EncounterReady` (`Unwind.Data.CombatEncounterData`, names filled) |

## Composition root

The old `GameInitializer` lookups move to the application module: the canvases are the first `Canvas`
under `MainMenu` and under `CharacterSelect` of the `GlobalSystems` instance, the overlay is
`Transition/TransitionCanvas/Overlay`. Build `UIManager` after `PlayerRegistry` and `IAudioPlayer` and
dispose it before them. The screens need no disposal; `UIManager.Dispose` exits the one shown.

## Not ported

- `MainMenuCanvas`, `CombatantSelectCanvas` (`TypedWrapper<Canvas>` keys for Reflex): the screens take
  the `Canvas`.
- `IUIContext.RefreshCursors`, `IUIScreen.OnNavigate`, `TransitionManager.IsTransitioning` (public
  setter): no caller.
