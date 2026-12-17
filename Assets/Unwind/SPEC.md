# Project Unwind rewrite: specification and working rules

The first-party code is rewritten under `Assets/Unwind/`. The old code under `Assets/Systems/` and
`Assets/Characters/RDR/` stays in place, compiled and untouched, until every module is ready; it is
the reference for behaviour and is deleted at cutover. A survey of the old code, with file and line
references, is in `research_notes/Unity 7 CoreCLR and DOTS/project_unwind_code_survey.md`. The
per-system documents `Assets/Systems/*/Documentation~/*.md` describe intended behaviour.

## Goals

- Same features as today (survey, section 8). No new mechanics.
- Functional core, imperative shell. The simulation is data (unmanaged components and blobs) and
  pure static functions; Burst-compiled `ISystem`s only iterate and call them.
- Code quality first: small files, one responsibility per type and per function, no duplication,
  nothing speculative, no dead code, names that say what a thing is. XML summary on every public
  type and member, short and factual.
- No managed allocation per tick in the simulation.
- Engine: Unity 7000.0.0b1, CoreCLR, .NET 10, C# 14. Package sources for API checks are under
  `/home/taggerkov/Unity/Hub/Editor/7000.0.0b1/Editor/Data/Resources/PackageManager/BuiltInPackages/`
  (`com.unity.entities` 7.0.0, `com.unity.collections`, `com.unity.burst`, `com.unity.mathematics`).

## Simulation model

One world, stepped by hand (`Unwind.Sim.SimWorld`). The shared types are in `Assets/Unwind/Sim/Contracts/`
and are fixed: do not edit them; ask for a change in the final report instead. A module may add
components of its own in its own folder.

Rules for every simulation system:

- `[BurstCompile]` `partial struct : ISystem`, `OnUpdate` marked
  `[BurstCompile(FloatMode = FloatMode.Deterministic)]`, main thread only, no jobs.
- No `UnityEngine` objects, no `Time`, no statics holding state, no managed types, no randomness
  other than `MatchState.Rng`, no structural changes during a step (entities and components are
  fixed for the life of the world; use flags, not add or remove).
- Logic lives in `static` functions that take data in and return data out, so tests can call them
  without a world. A system reads components, calls functions, writes components.
- Fixed order: player one (slot 0) before player two where order matters, as today.
- Time is counted in ticks. `MatchConfig.TickSeconds` is the step for anything authored per second.

Step order. Systems are added to their group in this order; the names are fixed.

| Group | System | Owner | Does |
|---|---|---|---|
| `SimInputGroup` (always) | `CpuThinkSystem` | Cpu | writes `InputCommand` of CPU fighters |
| | `InputRecordSystem` | Input | pushes `InputCommand` into the `InputSample` ring with pressed and released edges |
| `SimBeginGroup` (always) | `MatchBeginSystem` | Match | `Tick++`, clears `SimEvent` and `HitSignals`, handles `Starting` (round one), counts hitstop down and sets `MatchState.Frozen` |
| `SimCombatGroup` (fighting, not frozen) | `FacingSystem` | Body | turns a fighter toward the opponent when `MoveState.CanTurn` |
| | `MoveAdvanceSystem` | Moves | advances the running move by one tick (the old `MoveRunner.LogicTick`) |
| | `MoveSelectSystem` | Moves | cancels and move entry from input (the old `TryCancel`, `TryEnterMove`) |
| | `BoxBuildSystem` | Hit | fills `Hurtbox` and `Hitbox` from `MoveState.PoseId`, `PoseBoxes`, `Body` |
| | `HitResolveSystem` | Hit | overlaps, block or hit, damage, `Stun` pending, knockback, launcher, hitstop, `HitSignals`, `HitMemory`, events |
| | `HitReactSystem` | Moves | starts hitstun and blockstun moves from `Stun`, runs on-hit and on-block instructions of the attacker's move |
| | `KnockoutSystem` | Match | ends the round on depleted health |
| `SimMotionGroup` (as combat, and no hitstop began this tick) | `KinematicsSystem` | Body | velocity, gravity, friction, ground, stage bounds, separation limit, body pushing, `Body.Landed` and `LeftGround`, `MoveState.Posture` on landing and take-off |
| | `LandingSystem` | Moves | on-land instructions of the running move |
| | `RoundTimerSystem` | Match | timer countdown and timeout |

Old behaviour to keep in mind when porting (survey, section 3): while hitstop lasts nothing but
input recording runs; on the tick a hit lands, moves, boxes and hits have already run and
kinematics and the timer are skipped; a knockout ends the round in the same tick.

## Behaviour to keep, and where it is today

| Area | Reference in the old code |
|---|---|
| Match rules: first to 2, 99 s rounds, knockout, timeout by health fraction, ties to player one, health and positions reset per round | `Assets/Systems/Combat/CombatManager.cs` |
| Hitstop: global freeze, the longer of overlapping durations wins | `CombatManager.TriggerHitstop`, `LogicTick` |
| Knockback and attack direction, launcher | `CombatManager.ResolveKnockback`, `CombatantBehaviour.NotifyGotHit`, `NotifyBlocked`, `NotifyDealtHit`, `NotifyGotBlocked` |
| Blocking: holding 4, 1 or 7 while `CanBlock`; no high or low, no chip | `CombatantBehaviour.NotifyIncomingHit` |
| Hit deduplication per move and hit id | `Assets/Systems/Combat/HitSystem/CombatOverlapSolver.cs` |
| Boxes per pose, mirrored by facing | `CombatantBehaviour.LogicTick`, `BoxToWorld`, `Combatant/Animation/CombatantPoseSheet.cs` |
| Velocity channels, gravity, friction, per-move overrides | `Assets/Systems/Combat/Combatant/Controller/CombatantCharacterController.cs` |
| Ground, walls, bodies pushing each other | KCC capsules today (`Assets/Characters/RDR/RDR_Prefab.prefab`), camera walls in `Assets/Systems/Combat/Camera/CombatCamera.cs` |
| Auto-facing | `CombatantBehaviour.LogicTick` (start), `SetFacingDirection` |
| Input buffer of 120 ticks, motion recognition, leniency, charge, double taps | `Assets/Systems/Input/MotionMatcher.cs`, `InputBuffer.cs`, `CharacterInputView.cs`, `Documentation~/Input.md` |
| Move input grammar and priority | `Assets/Systems/Input/MoveInputDescriptor.cs`, `CombatantBehaviour.FindBestScoringMove` |
| Move execution, poses, phases, kara window, IASA | `Combatant/Behaviour/MoveRunner.cs`, `CombatantMove.cs`, `StateMachine/CombatantStateMachine.cs` |
| Cancels: neutral-commit transparency, kara (3 ticks), IASA, gatling on hit or block, whiff | `CombatantBehaviour.TryCancel` and helpers |
| Hitstun and blockstun moves, damage and block poses by level | `Combatant/Behaviour/CmnActStun.cs`, `Assets/Characters/RDR/Common/RedeemerCommonActMoves.cs` |
| Redeemer moves, common moves, inputs, stats | `Assets/Characters/RDR/RDRMoves.cs`, `Common/RedeemerCommonActMoves.cs`, `RDR_MSD.asset`, `Combatant/Behaviour/CombatantStats.cs`, `CombatantMoveSetDefinition.cs` |
| CPU opponent | `Assets/Systems/CPU/`, `Documentation~/CPU.md`, `RDR_CPUPersonality.asset`, `RDR_CpuHints.asset`, `RDR_CpuDefenceHintSheet.asset` |

Deliberate changes (defects of the old code that are fixed, not ported):

1. Logic no longer reads render transforms; positions come from `Body`.
2. The separation limit comes from fighter positions (`StageBounds.MaxSeparation`), not the camera.
3. The CPU draws from `MatchState.Rng`.
4. `RedeemerCmnActHitstun` with a pose override plays only the override pose for the stun.
5. A new round clears hitstop, velocities, grounding, move state, input history and CPU state.
6. Damage dealt is the health actually removed (`HitSignals.DamageTaken`, `SimEvent.X`).
7. Unused members of the old code are not ported (survey, section 6, "Dead or unused code").

## Working rules for parallel work

- Each module owner writes only inside the folders named in its brief. Never edit `Contracts/`,
  another module's folder, old code, scenes, prefabs or assets, and never run git commands that
  change the tree.
- Do not create `.meta` files; the editor does. A new `ScriptableObject` or `MonoBehaviour` that
  takes the place of an old one keeps the old serialized field names (or `[FormerlySerializedAs]`)
  and is listed in the module's `MIGRATION.md` as `new path <- old path`, so its `.meta` can be
  moved at cutover and assets keep their link.
- Compile check, a few seconds, no editor needed: `tools/check.sh Sim` (or `Content`, `Data`,
  `Audio`, `Tests/Sim`, ...). The assembly must compile without errors and without warnings in
  the module's own files. Other modules are being written at the same time: an error in someone
  else's file is theirs to fix, name it in the report.
- Tests: NUnit EditMode tests in `Assets/Unwind/Tests/Sim/<Module>/`, namespace
  `Unwind.Sim.Tests.<Module>`. Prefer tests of the static functions; where a world is needed, build
  a `SimWorld` and add only the systems under test. `tools/test.sh Unwind.Sim.Tests.<Module>`
  runs them in the editor (about a minute, one run at a time, fails while any assembly in the
  project does not compile). Run it at the end; if other modules block it, say so.
- Text: EU English, no en or em dashes in comments or Markdown, no mention of the rewrite process
  in code comments.
- The final report states: files written, what was ported and from where, every behaviour that
  differs from the old code and why, contract changes wanted, and what was and was not verified.
