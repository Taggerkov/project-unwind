# Project Unwind: code survey for the logic rewrite

All paths are under `/home/taggerkov/Work/Software/Taggerkov/OSS/project-unwind/` unless they start with `/`. Nothing was modified.

**Most important for the plan:**
- **The simulation is not deterministic today.** Logic reads `transform.position`, which KCC moves to interpolated render positions in `LateUpdate`. The CPU uses `UnityEngine.Random`. The stage walls that push combatants are placed from the smoothed camera position. Details in §3.
- **The telemetry work is uncommitted.** `Assets/Systems/Telemetry/`, `Packages/org.kerygma.unity/` and the related edits to `CombatManager.cs` and `RootInstaller.cs` exist only in the working tree (`git status`).
- **There are no tests at all**, so features have to be pinned from this survey and the per-system docs (§7).
- **The displayed name is a placeholder.** `p1.name` publishes `PLACEHOLDER_REDEEMER_COMBATANT_NAME`; the real name lives only in the character-select data (§9).

---

## 1. Folder and assembly layout

**Assemblies.** There are no first-party `.asmdef` files. All game code compiles into `Assembly-CSharp`; `Editor/` folders go to `Assembly-CSharp-Editor`. The only asmdefs are the third-party ones under `Assets/Plugins/SerializedCollections/{Runtime,Editor}`. KCC (`Assets/Plugins/KinematicCharacterController`) also compiles into Assembly-CSharp.

**Versions.** `ProjectSettings/ProjectVersion.txt` says 7000.0.0b1. The README says Unity 7 with CoreCLR on desktop. The in-game help (`Assets/Resources/MainMenuHelp.txt`) says "Unity 6.3", and the KerUnity guide says 6000.3.8f1. These disagree.

**Namespaces.** Everything is `Systems.*` (for example `Systems.Combat.Combatant.Behaviour`, `Systems.Input`, `Systems.CPU`), plus `Characters.RDR`, `Characters.RDR.Common` and `Dev.Common.Editor`. Oddities:
- `StageSelectionDataSO.cs` has no namespace.
- `Assets/Systems/GameInitializer.cs` is in the bare `Systems` namespace.
- `CombatUIRoundCounter` is in `Systems.UI.Combat.RoundCounter` although it lives in the `UI/Overlay` folder.

**C# line counts** (first-party, 18,661 in total, of which about 3,566 are editor tooling):

| Folder | Lines |
|---|---|
| Systems/Combat | 7,113 (Combatant 5,743; Camera 397; HitSystem 361) |
| Systems/Audio | 3,887 (Subsystems 1,312; Runtime 723; Editor 654; Shared 556; Contracts 254) |
| Systems/UI | 2,772 (Menu 922; Core 660; Dev 529; Overlay 310; Contracts 125) |
| Systems/Input | 1,485 |
| Systems/CPU | 905 |
| Systems/Core | 733 (ResourceManagement 144) |
| Characters/RDR | 615 |
| Systems/Dev (Editor) | 545 |
| Systems/Telemetry | 220 |
| Systems/GameInitializer.cs | 162 |
| Systems/Stage | 108 |
| Systems/Common | 63 |
| Dev/Common/Editor | 53 |

**Largest files:**

| File | Lines |
|---|---|
| Combat/Combatant/Behaviour/CombatantBehaviour.cs | 1,003 |
| Combat/Combatant/Animation/Editor/AnimationPoseEditor.cs | 866 |
| Audio/Editor/AudioWindow.cs | 654 |
| Combat/Combatant/Behaviour/CombatantMove.cs | 650 |
| Combat/CombatManager.cs | 612 |
| Dev/Editor/DevConsoleTool.cs | 545 |
| CPU/CpuInputProvider.cs | 476 |
| Input/MotionMatcher.cs | 450 |
| UI/Core/CursorController.cs | 429 |
| Audio/Subsystems/Voiceline/VoicelineManager.cs | 422 |
| Combat/Camera/CombatCamera.cs | 397 |
| Audio/AudioManager.cs | 358 |
| Characters/RDR/RDRMoves.cs | 323 |

**Other top-level folders.** `Assets/Characters` (RDR, plus Common/Audio holding about 60 swing SFX AudioEvents, and an X Bot fbx), `Assets/Common` (Brand, Materials, Music), `Assets/Dev` (4 dev scenes, a thumbnail), `Assets/Resources`, `Assets/Scenes/Game.unity`, `Assets/Settings` (URP), `Assets/UI Toolkit`. `Systems/Stage/Management/` is an empty folder.

---

## 2. Systems, responsibilities and dependencies

### Bootstrap and Core

**`Systems/GameInitializer.cs`** is a static class.
- `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]` (line 27) hooks `ContainerScope.OnRootContainerBuilding`.
- It loads `Resources/GlobalSystems.prefab` (line 41), instantiates it with `DontDestroyOnLoad`, and finds children by hard-coded path strings: `"Combat/CombatUICanvas"`, `"Combat/DebugInformation/InputHistoryVisualizer"`, `"Transition/TransitionCanvas/Overlay"` and others.
- It registers as Reflex values: `TickManager`, `MainMenuCanvas`, `CombatantSelectCanvas`, `PlayerInputManager`, `CombatUIController`, `InputHistoryUIList`, `CollisionVisualizer`, `TransitionOverlay`.
- `PostBuildInjection` (line 152) calls `AttributeInjector.Inject` on TickManager, InputHistoryUIList, CombatCamera and CombatUIController.

**`Core/RootInstaller.cs`** is a MonoBehaviour `IInstaller` on `Systems/Core/RootScope.prefab`, which `Resources/ReflexSettings.asset` lists as a root scope.
- It registers the settings SOs `KCCSettings`, `AudioSettings`, `MusicSettings` and `UISettings` (falling back to `CreateInstance` if unset).
- It registers these as eager singletons: GameManager, CombatManager (as `ITickable<TickManager>`), KerygmaTelemetry (`ITickable<TickManager>`, `IDisposable`, lines 60-62), PlayerRegistry, UIManager, MainMenuScreen, CombatantSelectScreen, AudioManager, MusicManager, LanguageSystem, VoicelineManager.

**`Core/TickInterfaces.cs`.**
- `ITickable<T>` (lines 6-11) has default-empty `InputTick`, `LogicTick` and `UITick`. `T` names the ticker: `TickManager`, `CombatManager` or `CombatantBehaviour`.
- `IInterpolatable` (lines 16-18) is "not implemented yet" and has no implementors.

**`Core/TickManager.cs`** is a MonoBehaviour on GlobalSystems. Details in §3.

**`Core/GameManager.cs`** is the top-level state machine.
- States: `enum GameState { MainMenu, CharacterSelect, Combat }` (lines 20-30).
- Flow: `BeginMainMenu` (151) → `HandlePlayRequested` (167) → `BeginCharacterSelect` (200) → `HandleEncounterReady` (107, `async void`) → `BeginCombat` (220) → `HandleCombatEnded` (245, `async void`) → back to the main menu.
- It sets the static `KinematicCharacterSystem.Settings` (line 91).
- Quit (177-187) exits play mode in the editor, calls `WebInterop.RedirectSameTab` on WebGL, and `Application.Quit` otherwise.
- It exposes `AudioManager` so that moves can reach audio through `Owner.GameManager.AudioManager`.
- It raises `OnGameStateChanged`.

**`Core/PlayerRegistry.cs`** wraps `PlayerInputManager` join and leave events. It keeps two slots, `_player0Linker` and `_player1Linker`, and raises `OnPlayerJoined` and `OnPlayerLeft`. `GetAllPlayers()` allocates a new list on every call.

**`Core/ResourceManagement/CombatSession.cs`** owns the Addressables lifetime of one encounter.
- `LoadAsync` (line 62) loads the stage entry SO and both `CombatantDataSO`s in parallel. It then loads the stage scene additively with `activateOnLoad:false` and calls `InstantiateAsync` on both prefabs, polling progress with `UniTask.Yield`.
- `ActivateSceneAsync` and `DisposeAsync` handle the rest; `IDisposable.Dispose` fires `DisposeAsync` and forgets it.

**`Core/WebInterop.cs`** is the WebGL-only jslib bridge.

### Combat

**`Combat/CombatManager.cs`** is a plain class registered as `ITickable<TickManager>`.
- `enum CombatantSlot` is at lines 31-38.
- Injected fields: TickManager (unused), KCCSettings, CollisionVisualizer, AudioManager, CombatUIController.
- It owns a `CombatOverlapSolver` and a `List<ITickable<CombatManager>>` of sub-tickables (`RegisterTickable` / `UnregisterTickable`, lines 441-450).
- Public mutable fields: `Combatant0Behaviour` and `Combatant1Behaviour`.
- Events: `OnInputProviderChanged`, `OnCombatStarted(c0, c1)`, `OnCombatEnded`, `OnHitResolved(HitResult)`, `OnRoundEnded(slot, wins)`.
- Match state:
  - `_firstToWinRounds = 2` (line 97, hard-coded).
  - `RoundTimer` is a float starting at 99 (lines 105 and 344, hard-coded).
  - Round wins, `_lastRoundWinner`, and `_hitstopFramesRemaining` (line 150).
  - The uncommitted additions: name and code properties (lines 116-138).
- Methods:
  - `PrepareCombat` (268): activates the scene, reads names and codes, creates a `CpuInputProvider` if slot 1 is null or Dummy, preloads both audio sheets, assigns providers.
  - `StartCombat` (302): flushes input; subscribes lambdas to `Runner.OnMoveStarted` to clear the hit registry (never unsubscribed); shows the UI; starts the round; raises `OnCombatStarted`.
  - `StartRound` (342), `RoundEnd` (357), `RoundTimeout` (381, ties go to P0), `CheckForCombatantDeaths` (415).
  - `ResolveKnockback` and `ResolveAttackDirectionSign` (218-261) read `transform.position`.
  - `PositionCombatants` (196) uses `Object.FindAnyObjectByType<CombatantSpawnMarker>()`.
  - `InputTick` (477) and `LogicTick` (504-591), described in §3.
  - `Cleanup` (597).

**`Combat/Combatant/Behaviour/CombatantBehaviour.cs`** is the combatant entity and the main god-class. It is a MonoBehaviour on `RDR_Prefab`, which also carries a `KinematicCharacterMotor`, a `PoseAnimator` and Reflex's `GameObjectSelfInjector`. It is declared `ITickable<CombatManager>`.
- Injected: CombatManager and GameManager.
- Serialized: `combatantMoveSetDefinition`, `combatantPoseSheet`, `audioSheet`, `visualRoot`, `directionIndicatorRoot`.
- It holds the `MoveRunner`, the `CombatantStateMachine`, a `CombatantCharacterController`, the cloned `CombatantStats`, typed move lists, 11 common-move fields, three move-id dictionaries, and a lazy id counter (lines 135-144).
- `Awake` (195-305): builds the controller, clones the stats template, clones every move with `InstantiateFor`, and subscribes to `CombatManager.OnCombatStarted` to resolve `_opponent`.
- `LogicTick` (409-464): auto-facing, then runner tick, `TryCancel`, `TryEnterMove`, and finally conversion of the current pose's hurtboxes and hitboxes to world space with `BoxToWorld` (853), registered with CombatManager.
- Cancel engine:
  - `TryCancel` (523-632) applies, in order: neutral-commit transparency, then kara cancel, then IASA, then gatling/hit-confirm (explicit whitelist plus category ladder), then whiff cancel.
  - Helpers: `TryEnterMove` (473), `FindBestScoringMove` (498), `IsValidForCurrentState` (742).
- Hit interface:
  - `NotifyIncomingHit` (903): blocks if `IsAbleToBlock` and the current input is 4, 7 or 1. The guard button and `GuardType` are ignored.
  - `NotifyGotHit` (921), `NotifyDealtHit`, `NotifyBlocked` (957), `NotifyGotBlocked`.
- Events: `OnFacingDirectionChanged` (a public field, not an event), `OnHitstunEnded`, `OnBlockstunEnded`.

**`MoveRunner.cs`** drives a move's `IEnumerator Script()`, which yields `PoseYield` values.
- State: `_currentPose`, `_ticksRemaining`, `_ticksRun`, `_hitIdCounter`, entry button and direction, `EntryInput`, `CurrentInput`, `HitConfirmed`.
- Kara window: `KaraCancelWindow = 3` (lines 26-28).
- `Start` (105), `LogicTick` (130), `Advance` (160; the pose id is decoded as `Id/100` for the collection and `Id%100` for the pose), `Finish` (269; runs OnExit handlers and `ResetPhysicsOverrides`).
- `GetAllowedCancelCategories` (215) implements Movement → Normal/Special/Overdrive, Normal → Special/Overdrive, Special → Overdrive.
- `RegisterNegativeEdge` (226). `NotifyGotHit` and `NotifyBlocked` are empty (185-191).
- Events: `OnMoveStarted`, `OnMoveFinished`, `OnPoseChanged`.

**`CombatantMove.cs`.**
- Enums: `EMoveType` (Neutral … Overdrive = 16; values 1-12 such as ForwardWalk are unused), `EMoveCommitType`, `EHitBlockConditions`, `EGuardType`, and the struct `MoveMatchResult`.
- The abstract `[Serializable] CombatantMove` has serialized fields `type`, `characterState`, `hitBlockConditions`, `commitType`, `isFollowupMove` and `inputs` (a `List<MoveInputEntry>`).
- It provides a script DSL: `Pose`, `OnEachTick`, `OnHit`, `OnGuard`, `OnLand`, `OnExit`, `BeginActiveState`, `BeginRecoveryState`, `Hit()` (returning a `HitScope`), `SetHitData`, gatling and whiff options, `EnableIASA`, velocity and gravity/friction helpers, `PlaySound`, `GetMoveId<T>`, `GetStats<T>`.
- `CloneFor` (621) does a deep copy through `JsonUtility` round-trips.
- `CombatantMove<TStats>` (631) adds typed stats.

**`CombatantStats.cs`** is abstract and `[Serializable]`.
- Inspector fields: `_maxHP` and 21 movement tunables (walk, dash, air-dash, jump, gravity, friction).
- Runtime fields: `HP`, `MaxHP`, and the pending stun context `PendingHitstunTicks`, `PendingBlockstunTicks`, `PendingHitLevel`, `PendingDamagePoseOverride(Id)`, `PendingJumpType` (unused).
- Methods: `Initialize`, `Clone`, `ApplyDamage`, `IsDead`, `HPFraction`.

**`CmnActStun.cs`** holds the abstract `CmnActHitstun` and `CmnActBlockstun` (`IsRegistered => false`, pose-id helpers).

**`CombatantMoveSetDefinition.cs`** is an SO.
- `[SerializeReference] StatsTemplate`, `Moves` (a `CombatantMoveList`), and 11 common-move slots.
- Eleven near-identical `InstantiateCmn*` methods (lines 69-245) override type, state, commit and inputs at runtime. This is heavy duplication.
- The `move!.` usage throws a `NullReferenceException` if a slot is empty, even though a warning is logged first.

**`StateMachine/CombatantStateMachine.cs`** is not a state-pattern machine. It is enum fields plus mutators:
- `ECharacterState` (Standing, Crouching, Airborne, Any) and `ECombatState` (Neutral, Startup, Active, Recovery, Hitstun, Blockstun).
- `EJumpType`, `ActiveMove`, `LastMove`, `HitData`, `FacingDirection`, the kara, IASA and turning flags, `JumpType`.
- `IsAbleToBlock` (line 97) is Neutral or Blockstun.
- `GetAllowedCategories` (207) is unused.

**`Controller/CombatantCharacterController.cs`** is the KCC `ICharacterController`.
- Two velocity channels: a constant channel (in character and world space) and a free channel with gravity and friction.
- Per-move overrides are reset on move exit.
- `UpdateVelocity` (174) and `PostGroundingUpdate` (209, which raises `OnLanded` and `OnBecameAirborne`).
- `FacingSign`, `ForceUnground`.

**Animation.**
- `PoseAnimator` (MonoBehaviour) builds a bone-path to Transform map and `ApplyPose` writes local position, rotation and scale per bone (string dictionary lookup). It holds `CurrentPose`, which carries the hurtboxes and hitboxes. No Unity Animator is used anywhere.
- `CombatantPoseSheet` (SO): a `SerializedDictionary<uint, CombatantPoseCollection>`, plus 5 damage and 5 block collections reserved at collection ids 50-59. Global id = collection × 100 + pose. `TryGetPose` is at line 97.
- `CombatantPoseCollection` (SO): `SerializedDictionary<uint, Pose>`.
- `Pose` is a struct of `BoneData[]`, `MinMaxAABB[] Hurtboxes` and `MinMaxAABB[] Hitboxes`. `PoseYield` is a sealed class.

**HitSystem.**
- `CombatOverlapSolver`: dictionaries of hurtboxes and hitboxes keyed by CombatantBehaviour; a `HashSet<(attacker, hitId, victim)>` registry; `Solve()` (55) runs N×M AABB tests and returns a new list. `AreEnemies` and `AreAllies` are marked "Placeholder" (lines 114-124).
- `HitData.cs`: `EHitLevel` (One to Five), `EAttackDirection`, `EHitResolution` (Hit, Blocked, Armored; Armored is never produced), `EHitTarget`.
- The `HitData` struct holds HitId, Level, Damage, GuardType (never read), HitTarget, Hitstun, Blockstun, hitstop on hit and on block, AttackDirection, IsLauncher, four knockback `Vector2`s, damage-pose override, and ComboCounterIncrease (never read). It has presets `LightAttack`, `MediumAttack` and `HeavyAttack`.
- The `HitResult` struct holds Perpetrator and Victim (as CombatantBehaviour references), Resolution, HitData, and both knockbacks.
- `HitScope` is an `IDisposable` class.
- `EHitResolution.cs` is an empty namespace (dead file).

**Camera** (`Combat/Camera/CombatCamera.cs`) is a MonoBehaviour on GlobalSystems and `ITickable<CombatManager>`.
- It frames both fighters, clamps to stage bounds of ±20, and shakes per hit level with Perlin noise on unscaled time in `LateUpdate`.
- It spawns two `BoxCollider` camera walls and repositions them in `LogicTick` (329) from the camera's X position.
- `TakeOver` and `Release` are unused.

**Stage.**
- `CombatantSpawnMarker` (a MonoBehaviour in the stage scene) holds two spawn transforms.
- `StageEntrySO` holds an Eflatun `SceneReference`.
- `StageSelectionDataSO` holds a display name, a thumbnail and an `AssetReferenceT<StageEntrySO>`.
- There is one stage: `Systems/Stage/Data/RuinedCathedral/RuinedCathedralScene.unity`.

**Common.** `CombatEncounterData` (struct of 3 AssetReferences), `EFacingDirection`, `TypedWrapper<T>` (wraps Canvas for DI keys), and `CombatantDatabaseSO` (empty, dead).

### Characters (`Assets/Characters/RDR`)

**`RDRCombatantStats`** adds `MaxAirMovementActions = 1`, a private `airMovementActionsTaken`, and `isInBulkwarkStance` (unused).

**`RDRMoves.cs`:**

| Move | Behaviour |
|---|---|
| `RedeemerForwardRun` | Burst, then drives velocity each tick; cancels on negative edge |
| `RedeemerBDash` | Backdash |
| `RedeemerAirFDash`, `RedeemerAirBDash` | Each consumes an air action |
| `Redeemer5AtkP` | Light normal; 3/3/3 then recovery 3/3; gatlings into itself and ForwardRun; plays sound 0 on hit |
| `RedeemerRekka1/2/3` | Rekka chain via static gatlings; 2 and 3 are follow-up only; 3 is a launcher with 20f hitstop at Level Five; the three are nearly identical copy-paste |

**`Common/RedeemerCommonActMoves.cs`:** Stand, FWalk, BWalk, StandToCrouch, CrouchToStand, Crouch, JumpPre (neutral, forward or back jump from the 7/9 entry direction), Jump (switches to Land on landing), JumpLand (IASA, resets air actions), Hitstun, and Blockstun.
- `RedeemerCmnActBlockstun` is nested inside `RedeemerCmnActHitstun` (line 244). It is serialized as `RedeemerCmnActHitstun/RedeemerCmnActBlockstun` in `RDR_MSD.asset`, so moving it needs `[MovedFrom]` or a data migration.
- **Bug:** in `RedeemerCmnActHitstun.Script` (225-239) the override branch does not `yield break`, so it then plays the level poses as well.

**Move inputs** (from `RDR_MSD.asset`; motions are serialized as enum ints, so reordering `EMotionInput` breaks the data):

| Move | Input | Notes |
|---|---|---|
| 5AtkP | Light + DisallowAnyUp | Standing |
| ForwardRun | 66 (DoubleTap6) | Standing |
| Rekka1/2/3 | 214 (QCB) + Light | Standing; Special type |
| BDash | 44 | Standing |
| AirBDash | 44 | Airborne |
| AirFDash | 66 | Airborne |

**Stats template values:** 500 HP; the other tunables match the code defaults.

### Input

- **`EInputType.cs`:** `EDirectionInput` (numpad; `None` and `Input5` are both 0), `[Flags] EButtonInput` (Light, Medium, Heavy, Unique, Guard, Ability), and `EMotionInput` (28 values: Held, HeldAny, Disallow, Charge, QCF/QCB, DP/RDP, HCF/HCB, FC, DoubleTaps).
- **`IInputProvider.cs`:** `EInputProviderType` (Player, Cpu, Dummy, Replay, NetworkBuffer; the last two are unimplemented), `ButtonState`, `DirectionState`, the `TickInput` struct, and `IInputProvider` (`Buffer`, `UpdateFrameInput`, `Flush`).
- **`InputBuffer`:** a ring of 120 frames. `_facingAtWrite` is always written as Right (dead, lines 12 and 31-32). `GetBuffer` is unused.
- **`CharacterInputView`:** a readonly struct `IInputView` that flips directions to character space.
- **`MotionMatcher`:** static. Constants: button leniency 3, motion window 20, double-tap window 12, charge 30 frames, charge transition 8. It contains heavily duplicated switch arms.
- **`MoveInputDescriptor` / `MoveInputEntry`:** OR-of-AND input grammar with a specificity score and a popcount tiebreak.
- **`PlayerInputProvider`:**
  - It uses `ButtonTracker`, which latches presses between ticks. `LinkAction` subscribes lambdas that are never removed.
  - The direction latches the strongest value seen since the last tick.
  - Device name and control scheme are captured at construction.
- **`PlayerLinker`:** a MonoBehaviour on `Systems/Core/PlayerClient.prefab`. It holds `PlayerInput`, a `MultiplayerEventSystem` and the UI module, raises `OnUISubmit` and `OnUINavigate` (using `UniTask.WaitForEndOfFrame`), and creates the `PlayerInputProvider` in `Awake`.
- **`DummyInputProvider`, `InputUtils`** (numpad conversion with a 0.3 dead zone; `CompressedInput` class), **`TickInputExtensions`**.
- **Action asset** `System Input Actions.inputactions`:
  - Maps: Game (DirectionalInput, Light/Medium/Heavy/UniqueAttack, GuardButton, AbilityButton) and UI.
  - Control schemes: Keyboard and ArcadeStick.
  - PlayerInputManager: max 2 players, join on the join action.

### CPU (AI)

**`CpuInputProvider`** is a sealed `IInputProvider`.
- Phases: Reposition, ExecuteMotion, CoolDown.
- `Think()` (207) checks, in priority order: stunned, then in-progress motion, then defend (threat from the opponent's `Runner.OnMoveStarted` mapped through the defence sheet, a guard roll and a reaction delay), then attack (best priority in range, aggression roll), then reposition toward the preferred distance.
- It uses `UnityEngine.Random` (lines 270 and 326) and `transform.position` (454-458).
- `Dispose` (125) exists but the class is not `IDisposable` and nothing calls it, so the event subscriptions leak.
- `_currentThreatMove` is unused.

**`CpuMotionPlayer`** queues direction steps for each motion type.

**Data** (SOs):
- `CpuPersonality`: PreferredDistance, DistanceTolerance, Aggression, GuardSensitivity, ReactionDelayTicks, GlobalAttackCooldownTicks. RDR values: 3, 0.5, 2, 55, 3, 20.
- `CpuMoveHintSheet` with `CpuMoveHintEntry`: MoveType (SerializeReference, used only for its type), Button, RequiredMotion, RangeMin/Max, Priority, CooldownTicks, and **a runtime `RemainingCooldown` stored on the SO itself** (`CpuMoveHintSheet.cs:61`), which is shared mutable state.
- `CpuDefenceHintSheet` with `EDefenceResponse` (Ignore, Guard, CounterMove).
- RDR sheets: attack with 5AtkP within 0-6 units. Defend: guard against 5AtkP, counter Rekka1 with BDash, counter AirFDash with a jump.

### UI

**`UIManager`** (`IUIContext`, `IDisposable`) owns the attached linkers, action-map switching (UI or Game), the `CursorController`, the `TransitionManager` fade, and UI sounds.
- Contracts: `IUIScreen`, `IUIContext`, `CursorMode` (Shared or PerPlayer).

**`MainMenuScreen`:**
- Play, Help and Quit buttons.
- The Help panel loads `Resources/MainMenuHelp.txt`; `HelpScrollController` scrolls it with the LightAttack and MediumAttack actions.
- Elements are found by name through `UIElementFinder`.

**`CombatantSelectScreen`:**
- Per-player cursors.
- With one player, that player picks both P1's and P2's character, and P2 becomes the CPU.
- With two players, each picks their own; the lowest player id then picks the stage.
- It raises `OnEncounterReady(CombatEncounterData)`. Display names are kept privately in `_p0DisplayName` and `_p1DisplayName`.

**HUD** (`UI/Overlay`):
- `CombatUIController`: a MonoBehaviour on `CombatUICanvas.prefab`, called directly from `CombatManager.LogicTick`. It shows the timer text and drives the health bars on `OnHitResolved` and the round counters on `OnRoundEnded`.
- `CombatUIHealthBarController`: a shader with green and red catch-up bars driven by UniTask.
- `CombatUIRoundCounter`: two indicators.

**Dev overlays:**
- `InputHistoryUIList` (UI Toolkit, a CombatManager sub-tickable).
- `CollisionVisualizer` (pooled cubes).

**Cursor and transition:** `CursorController` loads `Resources/CursorGroup.prefab`. `TransitionManager` and `TransitionOverlay` drive the fade.

### Audio

- **`AudioManager`** (a facade over `IAudioService`; only the BuiltIn backend exists, FMOD throws) manages handles by `Guid` and offers Preload, Play, Stop, category volume and so on.
- **`BuiltInAudio`** uses `UnityAudioPool` (with a `DontDestroyOnLoad` host) and `UnityAudioBank` (loading clips through Addressables).
- **SOs:** `AudioEvent` (clip AssetReference, category, volume, speed, loop) and `AudioSheet` (`SerializedDictionary<uint, AudioEvent>`, per character).
- **`MusicManager`** handles the Menu and Combat playlists via `PlaylistSequencer` and `PlaylistLoader`. `GetShuffledIndex` uses `UnityEngine.Random`.
- **`VoicelineManager` and `LanguageSystem`** are registered but never used outside the editor `AudioWindow`, and no VoicelineEvent assets exist. They are dead at runtime.

### Telemetry

`Telemetry/KerygmaTelemetry.cs` is covered in §9.

### Settings, saves, persistence

There are none. No PlayerPrefs, no save files, no options menu. The only settings are the inspector SOs listed in RootInstaller.

### Editor tooling (keep or port)

- `AnimationPoseEditor` and `SliderPromptWindow`: pose and hitbox authoring.
- `Data/Editor` drawers: type selector, stats-constrained move lists, move drawer.
- `AudioWindow`.
- `DevConsoleTool`: game-flow buttons, swapping the input provider per slot, input-history toggle, tick tab with time scale, auto-tick and single-step.
- `CombatantSpawnMarkerGizmo`.

### Dependency sketch

```
GameInitializer ─► GlobalSystems prefab ─► Reflex values
RootInstaller ─► GameManager ─► {UIManager, MainMenuScreen, CombatantSelectScreen,
                                CombatManager, MusicManager, AudioManager, PlayerRegistry}
CombatManager ─► {CombatantBehaviour×2, CombatOverlapSolver, CollisionVisualizer,
                  CombatUIController, AudioManager, CpuInputProvider (new), KCC static}
CombatantBehaviour ─► {MoveRunner, StateMachine, CharController, Stats, PoseAnimator,
                       CombatManager, GameManager→AudioManager}
CombatantMove ─► Owner (CombatantBehaviour): Runner, StateMachine, CharacterController, Stats
CombatCamera, InputHistoryUIList, CombatUIController, KerygmaTelemetry ─► CombatManager events
CpuInputProvider ─► both CombatantBehaviours (transform, StateMachine, Runner events)
```

Logic and presentation are cyclic: `CombatManager` calls the HUD and the visualizer directly, and the HUD reads `CombatManager`.

---

## 3. Tick model

**`TickManager.Update`** (file lines 39-53):
- It accumulates `Time.deltaTime * _timeScale`. There is no catch-up cap, so a slow frame can spiral, and `Time.deltaTime` also scales with `Time.timeScale`.
- While the accumulator holds at least 1/60 s it runs `AdvanceTick` (59-64), which calls `InputTick` on all tickables, then `LogicTick` on all, then `UITick` on all.
- It then calls `Interpolate(alpha)` on `IInterpolatable`s, of which there are none.
- The rate is `TickRate = 60` (line 21).
- The tickables are `IEnumerable<ITickable<TickManager>>`, which is CombatManager and KerygmaTelemetry in registration order. Iterating an interface `foreach` allocates an enumerator.
- `SetTimeScale`, `SetAutoTick` and `ForceTickAndInterpolate` are used only by the DevConsole. Hitstop is not done through time scale.

**`CombatManager.InputTick`** (477) calls `UpdateFrameInput` on each distinct provider once, then `InputTick` on its sub-tickables (InputHistoryUIList).

**`CombatManager.LogicTick`** (504-591):
1. If hitstop remains, decrement it and return. Everything freezes, including the timer, KCC and the camera walls.
2. Clear the solver and the visualizer.
3. `Combatant0.LogicTick()`, then `Combatant1.LogicTick()`. Each one faces, runs its move, handles cancels, and registers its boxes. Player 0 is always processed first, which is an order bias.
4. `LogicTick` on the sub-tickables (CombatCamera walls).
5. `_collisionVisualizer.Visualize()`. This is presentation inside logic.
6. `Solve()`, then for each hit: `NotifyIncomingHit` → `HitResult` → `ResolveKnockback` → Notify on both sides plus `TriggerHitstop` → `OnHitResolved`.
7. `CheckForCombatantDeaths()`. On a KO the round ends immediately in the same tick, with no KO pause.
8. If hitstop was triggered this tick, return. The KCC step and the timer are skipped.
9. KCC: `PreSimulationInterpolationUpdate`, then `Simulate(1/60)`, then `PostSimulationInterpolationUpdate`. Grounding callbacks such as `OnLanded` fire here and can start moves (Jump to Land).
10. `RoundTimer -= 1/60`; `_uiController.LogicTick()` (UI text inside logic); timeout check.

There is no `UITick` in CombatManager. KerygmaTelemetry publishes and flushes in `UITick`. Event handlers (telemetry, HUD, camera shake) run synchronously inside `LogicTick`.

**Outside the tick:**
- `CombatCamera.LateUpdate`: SmoothDamp and shake.
- KCC `KinematicCharacterSystem.LateUpdate`: `CustomInterpolationUpdate`, which moves the transforms by `Time.time`.
- KCC `FixedUpdate` exists, but `AutoSimulation: 0` in `Combat/Combatant/Data/CommonCombatantKCCSettings.asset`, which also sets `Interpolate: 1`.
- UniTask loops: health-bar catch-up, fades, help scroll.
- No first-party `FixedUpdate`.

**Unity APIs used inside logic (determinism and testability):**
- **`transform.position`** is read in logic at `CombatantBehaviour.cs:400` (facing) and `:855-857` (BoxToWorld, using the `directionIndicatorRoot` transform), at `CombatManager.cs:254,257` (knockback direction), and at `CpuInputProvider.cs:454,458`.
- **Because KCC interpolation is on**, those transforms hold the interpolated render pose written in `LateUpdate` (`KinematicCharacterSystem.cs:262-264`), not the simulation pose (`Motor.TransientPosition`). Logic therefore depends on frame rate.
- **Transform writes in logic:** `SetFacingDirection` writes `localRotation` and `localScale` (377-391); `PoseAnimator.ApplyPose` writes bone transforms on every pose change.
- **`Motor.SetPositionAndRotation`** for spawning (206-209). Physics is PhysX 3D through KCC sweeps against stage colliders and the camera wall `BoxCollider`s.
- **Camera walls** are gameplay colliders placed from `Camera.transform.position.x` (CombatCamera 329-344), which is smoothed in `LateUpdate`, so it is not simulation state.
- **No Physics2D or Animator** anywhere. `Time` appears in logic only through TickManager; presentation uses unscaled time.
- **Randomness:** `UnityEngine.Random` (unseeded, global) in the CPU and in music shuffle.
- **`Debug.Log` in the tick path:** `CombatantBehaviour.cs:781` (every cancel), `RoundTimeout` and deaths, `MoveRunner` warnings.

---

## 4. Data

**ScriptableObjects and assets:**

| Type | Assets | Fields |
|---|---|---|
| `CombatantDataSO` | `Characters/RDR/RedeemerSO.asset` | code `Combatant_Redeemer`, name `PLACEHOLDER_REDEEMER_COMBATANT_NAME`, `AssetReferenceGameObject` to the prefab, CPU personality, move hints, defence hints |
| `CombatantSelectionDataSO` | `RedeemerSelectionDataSO.asset` | display name "Redeemer", thumbnail, `AssetReferenceT<CombatantDataSO>` |
| `CombatantMoveSetDefinition` | `RDR_MSD.asset` | SerializeReference stats template, moves, 11 common slots |
| `CombatantPoseSheet` / `CombatantPoseCollection` | `RedeemerCombatantPoseSheet.asset` plus 6 collections under `Poses/` | |
| `AudioSheet`, `AudioEvent` | `RDR_AudioSheet`, about 60 `AE_SFX_*`, `AS_CharCommon` | |
| CPU SOs | `RDR_CPUPersonality`, `RDR_CpuHints`, `RDR_CpuDefenceHintSheet` | see §2 |
| `StageEntrySO`, `StageSelectionDataSO` | `RuinedCathedralStageEntry`, `RuinedCathedralSelectionData` | |
| Settings | `Resources/{AudioSettings, MusicSettings, UISettings, ReflexSettings}.asset`, `CommonCombatantKCCSettings.asset` | |
| `InputIconsSo` | dev input history | |
| `CombatantDatabaseSO` | | empty, dead |

**Addressables** (`AssetAddressables/AssetGroups`):
- Default Local Group: RedeemerSO, RuinedCathedralScene, RDR_Prefab, RuinedCathedralStageEntry. The addresses are stale paths, for example `Assets/Systems/Combat/Combatant/Data/CombatantRedeemer/RedeemerSO.asset`.
- Music group: 6 entries. SFX group: 65 entries.
- Loaded via `CombatSession` and audio `UnityAudioBank`. There are uncommitted changes to `AddressableAssetSettings.asset`.

**Prefabs carrying logic components:**

| Prefab | Logic components |
|---|---|
| `Characters/RDR/RDR_Prefab.prefab` | CombatantBehaviour, PoseAnimator, KinematicCharacterMotor, GameObjectSelfInjector |
| `Resources/GlobalSystems.prefab` | TickManager, PlayerInputManager, KinematicCharacterSystem, CombatCamera, InputHistoryUIList, CollisionVisualizer; nested UI_MainMenu, Canvas - Combatant Selection, CombatUICanvas (CombatUIController, health bars, round counters), TransitionCanvas (TransitionOverlay) |
| `Systems/Core/RootScope.prefab` | ContainerScope, RootInstaller |
| `Systems/Core/PlayerClient.prefab` | PlayerInput, PlayerLinker, event system |
| `CombatantSelectionButton.prefab` | binder, UIMetadata |
| Stage prefabs | `Systems/Stage/Data/Common/{Common_Spawn, SceneBase, Common_GameplayPlaneAxis}.prefab` |

**Scenes:**
- `Assets/Scenes/Game.unity`: only a Reflex SceneScope and a camera; everything else comes from GlobalSystems.
- `RuinedCathedralScene.unity`: the stage, loaded additively.
- `Assets/Dev/Scenes/{DevEmpty, Dev_Animation, Dev_InputTesting, UIVisualizer}.unity`.

---

## 5. Third-party use by first-party code

**Reflex:**
- Root container from `RootInstaller` and `GameInitializer` (`OnRootContainerBuilding`, `OnContainerBuilt`).
- Constructor injection: GameManager, UIManager, screens, PlayerRegistry, AudioManager, MusicManager, VoicelineManager, KerygmaTelemetry.
- `[Inject]` fields: CombatManager (5 fields), TickManager (`IEnumerable<ITickable<TickManager>>`, `IEnumerable<IInterpolatable>`), CombatantBehaviour (via `GameObjectSelfInjector`), CombatCamera, CombatUIController, InputHistoryUIList, and the editor windows AudioWindow and DevConsoleTool (which use `Container.RootContainer`).
- `TypedWrapper<Canvas>` subclasses serve as DI keys.

**R3:** referenced through UPM and NuGet (`packages.config`) but **not used anywhere in first-party code**. All events are C# `event Action`.

**UniTask flows:**
- GameManager: `BeginMainMenu`, `BeginCharacterSelect`, `BeginCombat`, and the `async void` handlers `HandleEncounterReady` and `HandleCombatEnded`.
- `CombatSession`: Load, Activate, Dispose.
- `CombatManager.PrepareCombat`: audio preload.
- `UIManager`: `Show`, `BeginLoading`, `PreloadSoundsAsync` (`.Preserve()`).
- `TransitionManager.Fade`, `HealthBar.DrainCatchupAsync`, `HelpScrollController.Loop`, `PlayerLinker.OnPlayerNavigate` (`WaitForEndOfFrame`), `MusicManager.ActivatePlaylist`, audio bank preload, `VolumeFader`, `AudioStream`.

**SerializedCollections:** `CombatantPoseSheet._poses`, `CombatantPoseCollection.poses`, `AudioSheet.AudioEvents`, `InputIconsSo.directionalIcons`. There are unused `using` lines in `StageEntrySO` and `CombatantDatabaseSO`.

**Others:**
- KCC: motor, `KinematicCharacterSystem` statics, `KCCSettings`.
- Eflatun SceneReference: `StageEntrySO`.
- Unity.Mathematics `MinMaxAABB` and `float3` for boxes.
- Unity Input System; UGUI and TMP; UI Toolkit (input history).
- `Kerygma` (KerUnity: `KerygmaHost`, `KerygmaJson`).
- `JetBrains.Annotations`.
- The NuGet packages Microsoft.Bcl.* and System.Threading.Channels are not referenced in first-party code.

---

## 6. Mutable state and coupling smells

**Statics and singletons:**
- The `KinematicCharacterSystem` static lists and `Settings`, set from GameManager:91.
- `GameInitializer` static bootstrap with hard-coded hierarchy paths.
- `Object.FindAnyObjectByType<CombatantSpawnMarker>` (CombatManager:198).
- `Resources.Load` calls (GlobalSystems, help text, cursor prefab).
- All services are DI singletons; there are no hand-rolled `Instance` fields.

**Simulation state held in MonoBehaviours or presentation:**
- All per-combatant simulation state hangs off the `CombatantBehaviour` MonoBehaviour.
- Position lives in the KCC motor and the Transform.
- Facing is mirrored in the Transform.
- The current hurtboxes and hitboxes live in `PoseAnimator.CurrentPose`, an animation component.
- The CPU cooldown lives on an SO.
- Move-script locals live inside `IEnumerator` closures (not serializable or snapshot-able, so rollback or replay is impossible).
- Move instances hold per-activation state (`_hasLanded`, handler lists).

**Coupling:**
- `CombatManager` calls the HUD and the visualizer directly.
- Moves reach audio through `Owner.GameManager.AudioManager`.
- `HitResult` carries MonoBehaviour references.
- The CPU reads the opponent's transform and subscribes to its runner.
- `CombatantBehaviour.OnFacingDirectionChanged` is a public delegate field.

**Event subscriptions never removed:**
- `StartCombat` lambdas (CombatManager:317-320).
- `CombatUIController.OnCombatStarted` subscribing to `c0.OnHitstunEnded`.
- `CpuInputProvider` (no Dispose call).
- `ButtonTracker` lambdas.
- `PlayerInputProvider` direction lambda.

**Allocations in the tick path:**

| Where | What |
|---|---|
| `CombatantBehaviour.cs:442,454` | New `MinMaxAABB[]` for hurtboxes and hitboxes, per combatant per tick |
| `BoxToWorld` (864) | New 8-element `float3[]` per box |
| `TryEnterMove` / `TryCancel` | Boxing of the `CharacterInputView` struct to `IInputView`, up to twice per tick |
| `MoveRunner.GetAllowedCancelCategories` (219-221) | New list per call |
| `GetKaraCancelTypes` (645) | Two lists |
| `CombatantMove.GetGatlingOptions` / `GetWhiffCancelOptions` (354-358) | LINQ `Union().ToList()` |
| `CombatOverlapSolver.Solve` (57) | New list |
| `ClearHitRegistry` | Lambda |
| Every `Pose()` yield | New `PoseYield` class (every tick while walking or jumping) |
| Every move start | New iterator, closures in `OnMoveEnter`, a `HitScope` |
| `CombatUIController.LogicTick` (136) | `ToString()` every tick |
| `InputHistoryEntry.Update` | Rebuilds `Image` elements and `ToString()` for 2×15 rows every tick |
| `TickManager` | Interface `foreach` enumerators |
| `StartMove` | `Debug.Log` string |

**Duplication:**
- The 11 `InstantiateCmn*` methods (MoveSetDefinition 69-245).
- Rekka1/2/3 (RDRMoves 199-323).
- The `MotionMatcher` Held, HeldAny and Disallow arms, duplicated between the button and no-button paths.
- `TryCancel`'s four nearly identical candidate blocks.
- The Awake common-move list and its Initialize calls (257-297).
- `CombatManager.RoundTimeout` and `CheckForCombatantDeaths`.
- Telemetry and HUD both compute "victim slot" by comparing references.

**Very long methods:** `CombatantBehaviour.Awake` (110 lines), `TryCancel` (110), `CombatManager.LogicTick` (87), `CpuMotionPlayer.StartMotion` (120), `GameInitializer.InjectGlobalSystems` (110).

**Dead or unused code:**

| Item | Location |
|---|---|
| `IInterpolatable` | TickInterfaces.cs |
| `EHitResolution.cs` | empty file |
| `CombatantDatabaseSO` | Systems/Common |
| `EHitResolution.Armored` | never produced |
| `HitData.GuardType`, `ComboCounterIncrease` | never read |
| `EGuardType` semantics | not implemented |
| `EMoveType` values 1-12 | unused |
| `GetAllowedCategories`, `IsBusyBlocking` | CombatantStateMachine |
| `HasButtonAnchoredInput`, `OnMoveCommited` | CombatantMove (never called) |
| `CanGatlingInto`, `CanWhiffCancelInto`, `NotifyGotHit()`, `NotifyBlocked()` | MoveRunner (the last two empty) |
| `PendingJumpType` | CombatantStats |
| `isInBulkwarkStance` | RDRCombatantStats |
| `InputBuffer._facingAtWrite`, `GetBuffer` | InputBuffer |
| `MotionMatcher.AnyMatch` | MotionMatcher |
| `ClearAllConstantVelocity`, `ClampFreeVelocityX` | CombatantCharacterController |
| `CombatCamera.TakeOver` | CombatCamera |
| `CpuInputProvider._currentThreatMove` | CpuInputProvider |
| `CombatManager._tickManager` | injected but unused |
| `VoicelineManager`, `LanguageSystem` | runtime-dead |
| `EInputProviderType.Replay`, `NetworkBuffer` | unimplemented |
| `ECharacterState.Any` | doubles as a wildcard |

**Markers:**
- "Placeholder" at `CombatOverlapSolver.cs:114,120`.
- The `PLACEHOLDER_REDEEMER_COMBATANT_NAME` string in `RedeemerSO.asset:16`.
- Many `Pose(999, n)` placeholder poses in walk, run, dash and jump.
- `TickInterfaces.cs:14` says "Ignore, not implemented yet".
- No TODO or FIXME markers.

**Bugs and behaviour quirks to preserve or decide on:**
- The hitstun override fall-through (RedeemerCommonActMoves 225-239).
- `StartRound` does not clear `_hitstopFramesRemaining`, velocities, grounding or CPU state, so leftover KO hitstop freezes the next round's first ticks.
- Damage dealt is computed and discarded (`CombatantBehaviour.cs:925`).
- Timeout ties and match ties both go to P0.
- The `move!` NullReferenceException path for empty common slots.
- `PlaylistSequencer.GetShuffledIndex` uses `Random.Range(0, Length-1)` with an exclusive upper bound plus a shift past the current index, so it works.
- `RedeemerCmnActJump.OnLand` cancels twice.
- Moves that use `SetHitData` (the Rekkas) never clear the hit data; harmless because hitboxes register only in the Active state.
- Gamepad mapping differs between the README (Light = A) and the help text (Light = West).

---

## 7. Tests and documentation

**Tests:** none. There are no `Tests` folders, no test asmdefs and no EditMode or PlayMode tests, even though `com.unity.test-framework` 1.9.0 is installed. `Dev/Scenes/Dev_InputTesting.unity` is a manual scene.

**Documentation:**
- `README.md`: overview, controls, telemetry, third-party list.
- `Blogs/P2_GDD.md` (420 lines): the design document, including unimplemented Stamina, chip damage, high/low guard, throws, Bulwark and Unique Abilities.
- `Blogs/P3-P6`: milestones.
- `Assets/Resources/MainMenuHelp.txt`: the in-game feature list and limitations.
- Per-system docs, about 3,600 lines in total:
  - `Systems/Combat/Documentation~/{Combat, CombatHit, CombatMove}.md`
  - `Core/Documentation~/Core.md`
  - `CPU/Documentation~/CPU.md`
  - `Input/Documentation~/Input.md` (424 lines)
  - `UI/Documentation~/UI.md`
  - `Audio/Documentation~/{AudioSystem, ASysBuiltIn, ASysMusic, ASysVoiceline}.md`
  - `Stage/Documentation~/Stage.md`, `Common/Documentation~/Common.md`, `Dev/Documentation~/Dev.md`
- `/home/taggerkov/Work/Software/Taggerkov/OSS/Kerygma/docs/KerUnity_Guide.md` §"Project Unwind channel catalogue".

---

## 8. Feature list (as the code shows)

**Flow:**
- Main menu with Play, Help (scrollable text, scrolled with the Light and Medium buttons) and Quit (editor stop, WebGL redirect, or app quit).
- Character select, then stage select, then a fade and Addressables load, then combat.
- Combat returns to the main menu after the match.
- Fade transitions between screens; menu and combat music playlists; UI navigate and confirm sounds.

**Players:**
- Up to 2 local players via PlayerInputManager join, on keyboard or gamepad (ArcadeStick scheme).
- Hot join and leave in menus, with per-player cursors and selection kept across reconnects.
- One player means a P1 human against a P2 CPU (the human picks both characters). Two players means local versus.
- Zero players means P1 has no input (Dummy) and P2 is the CPU.

**Content:** one character (Redeemer, mirror matches only) and one stage (Ruined Cathedral).

**Match rules:**
- Best of 3 (first to 2), 99-second rounds.
- A KO or a timeout decides each round; on timeout the higher HP fraction wins and ties go to P1.
- Health resets each round and fighters respawn at the spawn markers.

**Movement:**
- Forward and back walk, crouch (with stand-to-crouch transitions), neutral, forward and back jumps (from 7/8/9, with a pre-jump squat).
- Landing recovery with IASA.
- Forward run (66, held, ends on release), backdash (44).
- Air forward and back dash (66 and 44 in the air), limited to 1 air action per jump.
- Auto-facing toward the opponent, only when standing in neutral.

**Attacks:**
- 5L (standing Light, without up).
- 214L Rekka: three hits, follow-ups only by gatling on hit or block; the third is a launcher.

**Combat mechanics:**
- Startup, Active and Recovery states; hitstun and blockstun with per-level damage and block poses (5 levels); damage-pose override.
- Blocking by holding back (4, 1 or 7) while in Neutral or already in blockstun. There is no high/low distinction, the guard button does nothing, and there is no chip damage.
- Global hitstop (freeze frames), keeping the longer of overlapping durations.
- Knockback and pushback, with attack-direction modes and launchers (forced unground).
- Per-move, per-hit-id hit deduplication.
- Cancel system: neutral-commit transparency, kara cancel (3 ticks), IASA, gatling on hit or block (explicit whitelist plus the Normal → Special → Overdrive ladder), whiff cancels (whitelist; the engine supports them but no current move uses them).
- Input buffer of 120 frames with motion recognition (QCF, QCB, DP, RDP, HCF, HCB, 360, charge, double taps, disallow constraints), 3-frame button leniency, specificity-based move priority, negative edge.
- **Not present:** combo counter, meter or Overdrive moves, stamina, throws, armor, round-intro or KO sequences, pause menu, settings menu, saves.

**CPU:** reposition to a preferred distance; range and priority attack picks with cooldowns; aggression roll; reactive guard with reaction delay and a guard roll; counter-move responses from the defence sheet; motion playback.

**Presentation:**
- HUD timer (ceiling of seconds), health bars with a delayed red catch-up after hitstun, round-win pips.
- Dynamic framing camera with zoom, stage clamp, per-level screen shake, and camera walls.
- Custom pose animation (bone snapshots per pose).
- Per-move SFX through AudioSheet (5L plays sound 0 on hit).

**Dev:**
- Hitbox and hurtbox visualizer; input history overlay.
- DevConsole editor window: start flows, swap input providers live, step ticks, time scale.
- Pose editor; audio debug window.

**Telemetry:** Kerygma (desktop builds only; off on Web).

---

## 9. Telemetry (`Assets/Systems/Telemetry/KerygmaTelemetry.cs`)

**What it publishes.** Host id `io.github.taggerkov.project-unwind`, rate 30 per second, timer at 10 per second.
- **States:**
  - `game.state`: mainmenu, characterselect or combat.
  - `match.timer`: `CombatManager.RoundTimer`.
  - `match.first_to`.
  - `p1/p2.name`: `CombatantDataSO.combatantName`.
  - `p1/p2.character`: `combatantCode`.
  - `p1/p2.hp`, `hp_max`: `Stats.HP` and `MaxHP`.
  - `p1/p2.rounds`.
  - `p1/p2.state`: `StateMachine.CombatState`, lowercased.
- **Events:**
  - `combat.hit`: attacker, victim, result, damage (`HitData.Damage` if the hit landed), level+1, launcher, victim_hp.
  - `round.end`: winner and both round counts, with a final `PublishMatch` before it.
  - `match.end`: the winner is recomputed from round counts, with ties going to P1.
- Match channels are withdrawn outside combat (`LeaveMatch`).
- It subscribes to GameManager and CombatManager events and publishes and flushes in `UITick`.

**Values a telemetry layer would want but cannot reach cleanly today:**

| Value | Why it is hard to reach |
|---|---|
| Real display name | `combatantName` is literally `PLACEHOLDER_REDEEMER_COMBATANT_NAME` (`RedeemerSO.asset:16`). "Redeemer" exists only in `CombatantSelectionDataSO.combatantDisplayName` and in `CombatantSelectScreen`'s private `_p0DisplayName` / `_p1DisplayName`. `CombatEncounterData` carries no names into `CombatSession`. |
| Stage name | `StageEntrySO` holds only a `SceneReference`. The name is in `StageSelectionDataSO`, which is not in the session. |
| Damage actually dealt | `ApplyDamage`'s return value is dropped (`CombatantBehaviour.cs:925`). Telemetry reports the raw `HitData.Damage`, which can exceed the HP that remained. |
| Hitstop remaining / frozen flag | `CombatManager._hitstopFramesRemaining` is private. |
| Frame within move, frames left in pose, current pose id | `MoveRunner._ticksRun`, `_ticksRemaining` and `_currentPose` are private. The pose id is seen only through the `OnPoseChanged` event; `PoseAnimator.CurrentPose` has no id. |
| Hitstun / blockstun remaining | Not stored as a countdown. `Stats.Pending*Ticks` holds only the initial value; the countdown is the pose timer inside MoveRunner. |
| Current move identity | `Runner.CurrentMove` is an object (only `GetType().Name`). Move ids are assigned lazily in lookup order (`_moveNameToIdCache`, private), so they are not stable. |
| Position and velocity | Position exists only as the KCC motor or Transform (interpolated, see §3). Velocity is private in `CombatantCharacterController` (`_freeVelocity`, the constant channels); only `FreeVelocityX` is public. |
| Grounded | `CombatantCharacterController._isGrounded` is private. Posture is reachable (`StateMachine.CharacterState`, `FacingDirection`) but not published. |
| Air actions left | `RDRCombatantStats.airMovementActionsTaken` is private and character-specific. |
| Combo count / combo damage | Does not exist; `HitData.ComboCounterIncrease` is never read. |
| Round number, round end reason (KO, timeout, tie rule), last round winner | The round number is not tracked. The reason is decided inside the private `RoundTimeout` / `CheckForCombatantDeaths`. `_lastRoundWinner` is private, and the event carries only the slot and win count. |
| Displayed timer, red catch-up bar, round pips, camera shake | Presentation only. The timer as shown is `Math.Ceiling` in `CombatUIController.LogicTick`; the catch-up bar is `CombatUIHealthBarController._catchupHealth`, driven by UniTask and real time. |
| Hit boxes and positions of a hit | World AABBs are built each tick and discarded. `HitResult` carries no contact point, and its participants are MonoBehaviour references, so telemetry maps slots by reference comparison (`SlotOf`). |
| Guard type | Authored but unused. `armored` is advertised in the channel description but can never occur. |
| Who controls each slot | `InputProvider.ProviderType` and `PlayerInputProvider.DeviceName` / `ControlScheme` are reachable but not published. |

**What `/home/taggerkov/Work/Software/Taggerkov/OSS/Kerygma/docs/KerUnity_Guide.md` says is left out:**
- The channel catalogue (lines 264-311) matches the code. It ends with the statement that the game "publishes no input, no hidden timer and no decision of the computer opponent" (line 310). These are deliberate exclusions: the input buffers, the hitstop and stun timers, and the CPU's internal state.
- Known limits (367-383) add:
  - Read-only, host only.
  - Events are transient, so state must be requested.
  - No missed-value counters.
  - Synchronous handlers.
  - **Suspended ticks:** because `Flush` is driven by the game tick, requests wait while the tick is paused, which happens with DevConsole auto-tick off. Hitstop does not suspend `UITick`.
  - Only Linux was exercised.
  - No performance figures.
- The guide's checks were run on a 6000.6.7f1 copy of the project, not on the project's own editor version.
