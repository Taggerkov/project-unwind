# Unwind.App: migration and cutover

This module is the application: the composition root, the game flow, the combat session, the tick
driver and the development console (`Assets/Unwind/Editor/Dev/`). Part 1 lists what it replaces.
Part 2 is the complete cutover, for every module, in the order to perform it.

## Part 1: what this module replaces

### Scripts that assets reference

| New path <- old path | GUID | Fields |
|---|---|---|
| `Assets/Unwind/App/Boot/GameInstaller.cs` <- `Assets/Systems/Core/RootInstaller.cs` | `f5cde3e815f5e9744ae79e4d25253359` | `audioSettings`, `musicSettings`, `uiSettings` unchanged (now typed `Unwind.Audio.AudioSettings`, `Unwind.Audio.MusicSettings`, `Unwind.UI.UISettings`, which resolve once those GUIDs move). Dropped: `kccSettings`. Asset: `Assets/Systems/Core/RootScope.prefab`. |
| `Assets/Unwind/App/Session/CombatantSpawnMarker.cs` <- `Assets/Systems/Stage/CombatantSpawnMarker.cs` | `64ec1c455288797478ea07a9dd7ffbd7` | `combatant0SpawnMarker`, `combatant1SpawnMarker` unchanged. Dropped: `combatant0SpawnMarkerLabel`, `combatant1SpawnMarkerLabel` (the gizmo shows the spawn points' names). Asset: `Assets/Systems/Stage/Data/Common/Common_Spawn.prefab`. |

### Types replaced (not serialized)

| New | Old |
|---|---|
| `Boot/GameInstaller` (builds every service by hand) and `Boot/GlobalSystems` (the prefab instance and its components) | `Assets/Systems/GameInitializer.cs` (static `OnRootContainerBuilding` hook, attribute injection) and `RootInstaller` |
| `Boot/GlobalSystemsPaths` (the one table of hierarchy paths) | path strings in `GameInitializer` |
| `Boot/CodeUnload` (`[OnCodeUnloading]`) | nothing: the old code released nothing on code unload |
| `Boot/NoDefaultWorldBootstrap` | nothing: Entities made a default world that nothing used |
| `Flow/GameFlow` (pure reducer), `GameFlowState`, `GameFlowEvent`, `GameEffect`, `GamePhase`, `GameTransition` | `GameManager`, `GameState` |
| `Flow/GameDirector` (performs the effects) | `GameManager` |
| `Flow/AppQuit`, `Flow/WebInterop` | `GameManager.HandleQuitRequested`, `Assets/Systems/Core/WebInterop.cs` |
| `Session/CombatSessionLoader`, `EncounterLoader`, `SimulationBuilder`, `CombatSession`, `CleanupStack`, `LoadedEncounter` | `Core/ResourceManagement/CombatSession.cs`, `CombatManager.PrepareCombat`, `StartCombat`, `PositionCombatants`, `Cleanup` |
| `Session/CharacterRegistry`, `CharacterContent` (content by `combatantCode`) | `CombatantBehaviour.combatantMoveSetDefinition` and the CPU assets of `CombatantDataSO` |
| `Control/ControllerRules`, `SlotControl`, `SlotControllers` | `GameManager.HandleEncounterReady`, `CombatManager.SetInputProvider`, `CpuInputProvider` substitution |
| `Tick/TickClock` (pure accumulator), `TickAdvance`, `TickDriver` | `TickManager`, `ITickable<T>`, `IInterpolatable` |
| `Dev/DevControls`, `Dev/DevOverlays`, `Dev/FighterSummary` | the injected fields of `DevConsoleToolWindow`, its move and state labels |
| `Assets/Unwind/Editor/Dev/DevConsoleWindow` with `GameFlowTab`, `CombatTab`, `ControllerChoices`, `TickPanel`, `EncounterOf`, `DevConsoleAutoOpen` | `Assets/Systems/Dev/Editor/DevConsoleTool.cs` (menu was Unwind, Runtime, Dev Console; now Unwind, Dev Console) |
| `Assets/Unwind/Editor/Dev/SpawnMarkerGizmo` | `Assets/Dev/Common/Editor/CombatantSpawnMarkerGizmo.cs` |

`DevConsoleTool.cs` and `CombatantSpawnMarkerGizmo.cs` are referenced by no asset; their `.meta`
files need not move.

### Default world of Entities

The default world is disabled by `Boot/NoDefaultWorldBootstrap`, an `ICustomBootstrap` whose
`Initialize` returns true, which the Entities 7.0 documentation (`systems-icustombootstrap.md`)
defines as "the default world bootstrap doesn't run at all". The editor world is not affected.
The scripting defines `UNITY_DISABLE_AUTOMATIC_SYSTEM_BOOTSTRAP` and
`UNITY_DISABLE_AUTOMATIC_SYSTEM_BOOTSTRAP_RUNTIME_WORLD` are documented too, but in 7.0 the
bootstrap is compiled into the engine (`UnityEngine.CoreModule`, no source in the package), so
whether a project define still reaches it cannot be checked here; the interface is checked by the
compiler, needs no Player Settings edit per platform, and lives with the code that relies on it.
**No scripting define is needed.**

## Part 2: cutover, in order

Do phase A in the editor while the old code still compiles, phase B with the editor closed, phase C
in the editor again. Move every asset in phase A through the Project window, so its `.meta` and
GUID follow; with the editor closed, move a file and its `.meta` together.

### Phase A: editor open, old code still present

1. **Remove components that have no successor** (save each prefab):
   - `Assets/Resources/GlobalSystems.prefab`, root object `GlobalSystems`: remove `TickManager` and
     `KinematicCharacterSystem`. Keep `PlayerInputManager`. Nothing is added: the services find
     their components by the paths in `Boot/GlobalSystemsPaths.cs`, which match the prefab as it is.
   - `Assets/Characters/RDR/RDR_Prefab.prefab`, root object: remove `KinematicCharacterMotor`, the
     `CapsuleCollider` it owns (fileID `2423860340282221194`) and Reflex's `GameObjectSelfInjector`.
2. **Move the assets that live among the old code** out of `Assets/Systems/` (suggested
   destinations; any path outside the folders deleted in phase B works, since everything is linked
   by GUID and the stage scene is loaded by GUID):
   - `Assets/Systems/Core/RootScope.prefab` and `PlayerClient.prefab` to `Assets/Prefabs/Core/`.
     `ReflexSettings.asset` and `GlobalSystems.prefab` reference them by GUID and need no edit.
   - `Assets/Systems/Input/System Input Actions.inputactions` to `Assets/Input/`.
   - `Assets/Systems/Stage/Data/` (folders `Common` and `RuinedCathedral`, with the stage scene, the
     stage entry and selection assets, `Common_Spawn.prefab`, `SceneBase.prefab`,
     `Common_GameplayPlaneAxis.prefab`) to `Assets/Stages/`.
   - From `Assets/Systems/UI/`, every non-script asset, keeping the subfolders, to `Assets/UI/`:
     `Core/Audio/` (`AE/` and `Src/`), `Core/Cursor/` (material, shader, the `*.tga~` sources),
     `Core/Transition/TransitionCanvas.prefab`, `Dev/CollisionVisualizer/` (prefab, shader graph,
     two materials), `Dev/InputHistory/` (`InputIconsSO.asset`, `Common/`, `Styles/`, `Themes/`,
     `VisualTrees/`), `Menu/CombatantSelect/` (three prefabs), `Menu/MainMenu/UI_MainMenu.prefab`,
     `Overlay/CombatUICanvas.prefab`, `Overlay/HealthBar/` (`Assets/`, shader, material).
   - Optional, before deleting: copy the `Documentation~` folders of `Assets/Systems/*` elsewhere if
     the behaviour notes are still wanted.

### Phase B: editor closed

3. **Move the script `.meta` files.** For each row: delete the `.meta` the editor generated next to
   the new script, then move the old script's `.meta` next to the new script under the new name
   (`<new file>.cs.meta`). The GUID column is what the moved `.meta` holds.

| # | Module | New script | Old script | GUID |
|---|---|---|---|---|
| 1 | Audio | `Assets/Unwind/Audio/AudioEvent.cs` | `Assets/Systems/Audio/Shared/AudioEvent.cs` | `b6bea2d8891c48afb0d2f6cb363cbc2b` |
| 2 | Audio | `Assets/Unwind/Audio/AudioSheet.cs` | `Assets/Systems/Audio/AudioSheet.cs` | `e03a13cda79a415b9bb3b8b847bf5b90` |
| 3 | Audio | `Assets/Unwind/Audio/AudioSettings.cs` | `Assets/Systems/Audio/Shared/AudioSettings.cs` | `0842f58945454ed49240eb1f257b8858` |
| 4 | Audio | `Assets/Unwind/Audio/Music/MusicSettings.cs` | `Assets/Systems/Audio/Subsystems/Music/MusicSettings.cs` | `b0d78be33342d9c36b7ede9afc6c077b` |
| 5 | Data | `Assets/Unwind/Data/Poses/CombatantPoseCollection.cs` | `Assets/Systems/Combat/Combatant/Animation/CombatantPoseCollection.cs` | `30d7977ff7f78fd47b1b78181308dcfc` |
| 6 | Data | `Assets/Unwind/Data/Poses/CombatantPoseSheet.cs` | `Assets/Systems/Combat/Combatant/Animation/CombatantPoseSheet.cs` | `5aff78b0ba971be408988e5636b7e63d` |
| 7 | Data | `Assets/Unwind/Data/Combatants/CombatantDataSO.cs` | `Assets/Systems/Combat/Combatant/Data/CombatantDataSO.cs` | `a803800d6b7270240996b34bdb9be3c8` |
| 8 | Data | `Assets/Unwind/Data/Combatants/CombatantSelectionDataSO.cs` | `Assets/Systems/Combat/Combatant/Data/CombatantSelectionDataSO.cs` | `0a9e253e4f1483643967a65969d07059` |
| 9 | Data | `Assets/Unwind/Data/Stages/StageEntrySO.cs` | `Assets/Systems/Stage/StageEntrySO.cs` | `956697e28ccd4ee46ae033d0a6939efe` |
| 10 | Data | `Assets/Unwind/Data/Stages/StageSelectionDataSO.cs` | `Assets/Systems/Stage/StageSelectionDataSO.cs` | `2638a3bd85c74524dafc693f04500aa3` |
| 11 | Input | `Assets/Unwind/Input/PlayerLinker.cs` | `Assets/Systems/Input/PlayerLinker.cs` | `a2bf6a2c6b4ef654e8e37b2a797d5c8c` |
| 12 | UI | `Assets/Unwind/UI/UIMetadata.cs` | `Assets/Systems/UI/Core/UIMetadata.cs` | `bbd825262c6de5b488872d2eb2a44563` |
| 13 | UI | `Assets/Unwind/UI/CombatantSelect/CombatantSelectionButtonBinder.cs` | `Assets/Systems/UI/Menu/CombatantSelect/CombatantSelectionButtonBinder.cs` | `1cbeb6a16bc14694794eff9495ebf330` |
| 14 | UI | `Assets/Unwind/UI/CombatantSelect/StageSelectionButtonBinder.cs` | `Assets/Systems/UI/Menu/CombatantSelect/StageSelectionButtonBinder.cs` | `0752b3ca39d24d24d800339290ba1d81` |
| 15 | UI | `Assets/Unwind/UI/Transition/TransitionOverlay.cs` | `Assets/Systems/UI/Core/Transition/TransitionOverlay.cs` | `0a1b24c1722c17d46a93aebfcec719ab` |
| 16 | UI | `Assets/Unwind/UI/UISettings.cs` | `Assets/Systems/UI/Core/UISettings.cs` | `f9d34ff3e3509ed8790b4b430e152e45` |
| 17 | Presentation | `Assets/Unwind/Presentation/Fighters/FighterView.cs` | `Assets/Systems/Combat/Combatant/Behaviour/CombatantBehaviour.cs` | `132259e07c102664c8f9e48f04080b42` |
| 18 | Presentation | `Assets/Unwind/Presentation/Fighters/PoseRig.cs` | `Assets/Systems/Combat/Combatant/Animation/PoseAnimator.cs` | `dc57e43aefa418d4889c40b73a730172` |
| 19 | Presentation | `Assets/Unwind/Presentation/Camera/CombatCamera.cs` | `Assets/Systems/Combat/Camera/CombatCamera.cs` | `67b1bccff96b90e4b9131bb462cf1673` |
| 20 | Presentation | `Assets/Unwind/Presentation/Hud/CombatHud.cs` | `Assets/Systems/UI/Overlay/CombatUIController.cs` | `fe4829e7494154b42a8729a8f7fe450a` |
| 21 | Presentation | `Assets/Unwind/Presentation/Hud/HealthBar.cs` | `Assets/Systems/UI/Overlay/HealthBar/CombatUIHealthBarController.cs` | `b0ea4c483a1cdf742a9d68c0b555c376` |
| 22 | Presentation | `Assets/Unwind/Presentation/Hud/RoundCounter.cs` | `Assets/Systems/UI/Overlay/RoundCounter/CombatUIRoundCounter.cs` | `d95d011c6f823894b884cc2383f47126` |
| 23 | Presentation | `Assets/Unwind/Presentation/Dev/HitboxOverlay.cs` | `Assets/Systems/UI/Dev/CollisionVisualizer/CollisionVisualizer.cs` | `1d594726b56abe64caa1cd607795b374` |
| 24 | Presentation | `Assets/Unwind/Presentation/Dev/InputHistoryOverlay.cs` | `Assets/Systems/UI/Dev/InputHistory/InputHistoryUIList.cs` | `0a8f755420249d547a584b617e81e28d` |
| 25 | Presentation | `Assets/Unwind/Presentation/Dev/InputIcons.cs` | `Assets/Systems/UI/Dev/InputHistory/InputIconsSO.cs` | `247f8dffd5c17644695908c0207af635` |
| 26 | App | `Assets/Unwind/App/Boot/GameInstaller.cs` | `Assets/Systems/Core/RootInstaller.cs` | `f5cde3e815f5e9744ae79e4d25253359` |
| 27 | App | `Assets/Unwind/App/Session/CombatantSpawnMarker.cs` | `Assets/Systems/Stage/CombatantSpawnMarker.cs` | `64ec1c455288797478ea07a9dd7ffbd7` |

   The field notes of each row are in the module's own `MIGRATION.md` (`Audio`, `Data`, `Input`,
   `UI`, `Presentation`) and in Part 1 above. The moved `RootInstaller.cs.meta` still lists a
   default reference for `kccSettings`; Unity drops it on the next import.

4. **Delete the old code and the assets it alone used** (each with its `.meta`):
   - `Assets/Systems/` (all that is left after phase A: scripts, `Documentation~`, the KCC settings
     asset `Combat/Combatant/Data/CommonCombatantKCCSettings.asset`).
   - `Assets/Characters/RDR/RDRMoves.cs`, `RDRCombatantStats.cs`, `Assets/Characters/RDR/Common/`
     (`RedeemerCommonActMoves.cs`); the move set `Assets/Characters/RDR/RDR_MSD.asset`; the CPU assets
     `RDR_CPUPersonality.asset`, `RDR_CpuHints.asset`, `RDR_CpuDefenceHintSheet.asset` (moves and CPU
     data are code now: `Assets/Unwind/Content/Redeemer/`). `Assets/Characters/Common/` holds only
     audio and stays.
   - `Assets/Dev/Common/Editor/CombatantSpawnMarkerGizmo.cs` (replaced by `SpawnMarkerGizmo`).
   - `Assets/Plugins/KinematicCharacterController/`.
5. **Remove the unused packages:**
   - In `Packages/manifest.json`, remove `com.cysharp.r3` and `com.github-glitchenzo.nugetforunity`
     (the lock file follows on the next resolve). Nothing under `Assets/Unwind/` or in
     `Packages/org.kerygma.unity` uses them.
   - Delete `Assets/Packages/` (R3, Microsoft.Bcl.AsyncInterfaces, Microsoft.Bcl.TimeProvider,
     System.ComponentModel.Annotations, System.Threading.Channels), `Assets/packages.config` and
     `Assets/NuGet.config`, each with its `.meta`.

### Phase C: editor open

6. Let the editor import and compile. Expected: no missing scripts. The new
   `Assets/Unwind/Tests/App/Unwind.App.Tests.asmdef` gets its generated project now.
7. **Check the prefabs and scenes** (no edits expected beyond phase A):
   - `RootScope.prefab`: `GameInstaller` shows `audioSettings`, `musicSettings`, `uiSettings` assigned
     (`Assets/Resources/AudioSettings.asset`, `MusicSettings.asset`, `UISettings.asset`).
   - `GlobalSystems.prefab`: only `PlayerInputManager` on the root; `CombatCamera`, `HitboxOverlay`,
     `InputHistoryOverlay` on their objects, `CombatHud` in the nested `CombatUICanvas`,
     `TransitionOverlay` in the nested `TransitionCanvas`.
   - `PlayerClient.prefab`: `PlayerLinker` with its three fields set; no edit.
   - `RDR_Prefab.prefab`: `FighterView` and `PoseRig` on the root, no physics components.
   - `Assets/Scenes/Game.unity`: its Reflex `ContainerScope` stays (it triggers the root container);
     no edit.
   - Stage scene (`RuinedCathedralScene.unity`) and `Common_Spawn.prefab`: the spawn marker is now
     `Unwind.App.CombatantSpawnMarker` with both spawn points set; the two label keys are ignored and
     cleared on the next save.
8. **Settings assets:**
   - `Assets/Characters/RDR/RedeemerSO.asset`: set `combatantName` (it holds the placeholder
     `PLACEHOLDER_REDEEMER_COMBATANT_NAME`); `combatantCode` must stay `Combatant_Redeemer`, the key of
     `Session/CharacterRegistry.cs`.
   - `AudioSettings.asset` (stale `backend` key), `CombatantDataSO` (three CPU keys),
     `RuinedCathedralStageEntry.asset` (stale spawn keys): ignored, cleared when saved.
9. **Addressables:** no entry has to change. Every reference is by GUID, and the stage scene is now
   loaded by GUID (`StageEntrySO.sceneReference.Guid`, the groups include GUIDs in the catalogue), so
   moving it does not break the load. Optional tidy-up: the addresses of `RedeemerSO.asset`
   (`Assets/Systems/Combat/Combatant/Data/CombatantRedeemer/RedeemerSO.asset`), the stage scene and
   the stage entry are stale paths and can be simplified. Rebuild the Addressables content before a
   player build.
10. **Scripting define:** none (see "Default world of Entities" above).
11. **Verify:** run the EditMode tests (`Unwind.App.Tests`, `Unwind.Sim.Tests`), then play
    `Game.unity`: main menu, character select, a match against the CPU to its end, back to the main
    menu; open Unwind, Dev Console and try Begin Combat, the controller popups, the overlay toggles,
    auto tick off with Single Step.
