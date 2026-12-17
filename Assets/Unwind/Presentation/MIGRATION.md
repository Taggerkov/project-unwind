# Unwind.Presentation: migration at cutover

For every script below: delete the `.meta` the editor generated for the new script and move the old
script's `.meta` (GUID given) next to it, so prefabs keep their component link. Field names are kept,
directly or through `[FormerlySerializedAs]`, unless stated. Keys of dropped fields stay in the YAML
until the prefab is saved and are ignored.

Fields typed with `Unwind.Data` or `Unwind.Audio` types (`CombatantPoseSheet`, `AudioSheet`) keep
their asset references once those modules' `.meta` moves are done (`Assets/Unwind/Data/MIGRATION.md`,
`Assets/Unwind/Audio/MIGRATION.md`).

## Scripts that prefabs reference

| New path <- old path | GUID | Fields |
|---|---|---|
| `Assets/Unwind/Presentation/Fighters/FighterView.cs` <- `Assets/Systems/Combat/Combatant/Behaviour/CombatantBehaviour.cs` | `132259e07c102664c8f9e48f04080b42` | `combatantPoseSheet`, `audioSheet`, `visualRoot`, `directionIndicatorRoot` unchanged. `<Animator>k__BackingField` becomes `poseRig` (type `PoseRig`, `[FormerlySerializedAs]`). Dropped: `<Motor>k__BackingField` (no physics engine body any more), `combatantMoveSetDefinition` (moves are simulation data now). |
| `Assets/Unwind/Presentation/Fighters/PoseRig.cs` <- `Assets/Systems/Combat/Combatant/Animation/PoseAnimator.cs` | `dc57e43aefa418d4889c40b73a730172` | `skeletonRoot` unchanged (now private). |
| `Assets/Unwind/Presentation/Camera/CombatCamera.cs` <- `Assets/Systems/Combat/Camera/CombatCamera.cs` | `67b1bccff96b90e4b9131bb462cf1673` | `<Camera>k__BackingField`, `_fightPlaneZ`, `_cameraY`, `_minDistance`, `_maxDistance`, `_horizontalPadding`, `_positionSmoothTime`, `_zoomSmoothTime`, `_shakeProfiles` (`Strength`, `Duration`), `_shakeFrequency` unchanged. Dropped: `_stageLeft`, `_stageRight` (the stage edges come from `MatchConfig.Stage.MinX` and `MaxX`, by default the same plus and minus 20), `_wallLayer`, `_wallInset`, `_wallThickness`, `_wallHeight`, `_wallDepth` (the camera no longer makes walls). |
| `Assets/Unwind/Presentation/Hud/CombatHud.cs` <- `Assets/Systems/UI/Overlay/CombatUIController.cs` | `fe4829e7494154b42a8729a8f7fe450a` | `roundTimerText`, `combatant0HealthBar`, `combatant1HealthBar`, `combatant0RoundCounter`, `combatant1RoundCounter` unchanged (bar and counter fields now typed `HealthBar` and `RoundCounter`, the replacements below). |
| `Assets/Unwind/Presentation/Hud/HealthBar.cs` <- `Assets/Systems/UI/Overlay/HealthBar/CombatUIHealthBarController.cs` | `b0ea4c483a1cdf742a9d68c0b555c376` | `healthBarMaterial`, `image`, `_catchupDelay`, `_catchupSpeed` unchanged. |
| `Assets/Unwind/Presentation/Hud/RoundCounter.cs` <- `Assets/Systems/UI/Overlay/RoundCounter/CombatUIRoundCounter.cs` | `d95d011c6f823894b884cc2383f47126` | `round1Indicator`, `round2Indicator` unchanged. |
| `Assets/Unwind/Presentation/Dev/HitboxOverlay.cs` <- `Assets/Systems/UI/Dev/CollisionVisualizer/CollisionVisualizer.cs` | `1d594726b56abe64caa1cd607795b374` | `hurtboxMaterial`, `hitboxMaterial`, `hitboxPrefab` unchanged. New: `boxDepth` (default 1), the Z thickness of the drawn boxes, since simulation boxes are flat. |
| `Assets/Unwind/Presentation/Dev/InputHistoryOverlay.cs` <- `Assets/Systems/UI/Dev/InputHistory/InputHistoryUIList.cs` | `0a8f755420249d547a584b617e81e28d` | `rowTemplate`, `iconAtlasSo`, `maxHistoryEntries`, `maxFrameCount` unchanged (`iconAtlasSo` now typed `InputIcons`). |
| `Assets/Unwind/Presentation/Dev/InputIcons.cs` <- `Assets/Systems/UI/Dev/InputHistory/InputIconsSO.cs` | `247f8dffd5c17644695908c0207af635` | `directionalIcons`, `lightAttack`, `mediumAttack`, `heavyAttack`, `uniqueAttack`, `guard`, `ability` unchanged (now private). Dictionary keys are `Unwind.Sim.Direction` instead of `EDirectionInput`, with the same numbers; the asset's entry under key 5 is never looked up (optional cleanup: remove it). |

Prefabs and assets that use them: `Assets/Characters/RDR/RDR_Prefab.prefab` (FighterView, PoseRig),
`Assets/Resources/GlobalSystems.prefab` (CombatCamera, HitboxOverlay, InputHistoryOverlay),
`Assets/Systems/UI/Overlay/CombatUICanvas.prefab` (CombatHud, HealthBar, RoundCounter),
`Assets/Systems/UI/Dev/InputHistory/InputIconsSO.asset` (InputIcons).

Not carried over: `Assets/Systems/UI/Dev/InputHistory/InputHistoryEntry.cs` (a `VisualElement`, not
serialized; replaced by `Dev/InputHistoryRow.cs`). The UXML, USS and sprite assets of the input
history and the health bar shader and material stay where they are and are used as before.

## Prefab edits by hand

`Assets/Characters/RDR/RDR_Prefab.prefab`, root object:

- Remove `KinematicCharacterMotor` and the `CapsuleCollider` it owns (fileID `2423860340282221194`);
  the simulation's `Body` does ground, walls and pushing now.
- Remove Reflex's `GameObjectSelfInjector`; nothing on the prefab is injected any more.
- Nothing to rewire: `FighterView.poseRig` keeps pointing at the `PoseRig` on the same object.

`FighterView` writes only the position of the prefab root. The root keeps the rotation it was spawned
with, as before (the spawn marker's rotation turns the facing root so that local +Z is world +X); the
code that spawns the fighters must keep doing that. The root's Z at `Bind` is kept as the fighter's
depth.

`GlobalSystems.prefab` and `CombatUICanvas.prefab`: no edits. The camera walls were created at run
time, so there is nothing to delete.

## Wiring (for the application module)

- Build one `CombatPresenter(camera, hud, audioPlayer, hitboxOverlay, inputHistoryOverlay)` from the
  components on `GlobalSystems` (the overlays may be null), call `Bind(sim, viewP1, viewP2)` when a
  match is shown, `AfterStep()` after every `SimWorld.Step()`, `Render(alpha)` once per frame with
  alpha the fraction of a tick left in the accumulator, and `Unbind()` (or `Dispose()`) before the
  world is disposed.
- Preload both fighters' audio sheets (`view.AudioSheet.Entries.Values`) before `Bind`, as
  `CombatManager.PrepareCombat` did.
- Bake the simulation's pose boxes from `view.PoseSheet` (`PoseBoxBaker.Bake`).
- `DevConsoleTool` toggled the input history with `Show()` and `Hide()`; the new overlay has
  `Show(bool, bool)` (which also clears the rows) and `Hide()`.
