# Unwind.Data migration

At cutover, for every ScriptableObject below: delete the `.meta` the editor generated for the new
script and move the old script's `.meta` (GUID given) next to it, so assets keep their script link.
Field names and types are unchanged unless stated, so no `[FormerlySerializedAs]` is needed. Plain
serializable structs (`Pose`, `BoneData`) are stored inline by field name and need no `.meta` step.

## Poses

- `Poses/Pose.cs` (`Pose`, `BoneData` split into `Poses/BoneData.cs`) <- `Assets/Systems/Combat/Combatant/Behaviour/Pose.cs`.
  Fields unchanged; boxes stay `Unity.Mathematics.Geometry.MinMaxAABB` (YAML `Min`/`Max` with `x y z`).
- `Poses/CombatantPoseCollection.cs` <- `Assets/Systems/Combat/Combatant/Animation/CombatantPoseCollection.cs`
  (GUID `30d7977ff7f78fd47b1b78181308dcfc`). Field `poses` unchanged. Assets: the six `Assets/Characters/RDR/Poses/*/PoseCollection_*.asset`.
- `Poses/CombatantPoseSheet.cs` <- `Assets/Systems/Combat/Combatant/Animation/CombatantPoseSheet.cs`
  (GUID `5aff78b0ba971be408988e5636b7e63d`). All eleven fields unchanged. The editor-only authoring
  methods (`EditorAddOrReplace`, `EditorRemove`, `EditorHasId`, `SetDefaultPose`, `GetDefaultPose`)
  are gone; editor tools write through `SerializedObject`. Lookup is by global id
  (`TryGetPose(uint id, out Pose)`), id arithmetic moved to `Poses/PoseIds.cs`. Asset:
  `Assets/Characters/RDR/RedeemerCombatantPoseSheet.asset`; its `_poses` also lists collections 50
  and 55, shadowed by the damage and block slots as before (optional cleanup: remove those two entries).
- `Poses/PoseBoxBaker.cs`: new; bakes a sheet into `Unwind.Sim.PoseBoxBlob`.

## Characters

- `Combatants/CombatantDataSO.cs` <- `Assets/Systems/Combat/Combatant/Data/CombatantDataSO.cs`
  (GUID `a803800d6b7270240996b34bdb9be3c8`). Dropped: `cpuPersonality`, `cpuMoveHintSheet`,
  `cpuDefenceHintSheet` (the CPU data is code now). Asset: `Assets/Characters/RDR/RedeemerSO.asset`;
  manual edit: `combatantName` is the placeholder `PLACEHOLDER_REDEEMER_COMBATANT_NAME`, set it (to
  "Redeemer" or the final name); the three dropped keys remain in the YAML until the asset is saved.
- `Combatants/CombatantSelectionDataSO.cs` <- `Assets/Systems/Combat/Combatant/Data/CombatantSelectionDataSO.cs`
  (GUID `0a9e253e4f1483643967a65969d07059`). Fields unchanged. Asset: `Assets/Characters/RDR/RedeemerSelectionDataSO.asset`.

## Stages

- `Stages/StageEntrySO.cs` <- `Assets/Systems/Stage/StageEntrySO.cs`
  (GUID `956697e28ccd4ee46ae033d0a6939efe`). Field unchanged. Asset:
  `Assets/Systems/Stage/Data/RuinedCathedral/RuinedCathedralStageEntry.asset`; it still holds the stale
  keys `spawnPoint0` and `spawnPoint1` from an older version, ignored and cleared on the next save.
- `Stages/StageSelectionDataSO.cs` <- `Assets/Systems/Stage/StageSelectionDataSO.cs`
  (GUID `2638a3bd85c74524dafc693f04500aa3`). Fields unchanged; the type moves from the global namespace
  into `Unwind.Data`. Asset: `Assets/Systems/Stage/Data/RuinedCathedral/RuinedCathedralSelectionData.asset`.

## Session

- `CombatEncounterData.cs` <- `Assets/Systems/Common/CombatEncounterData.cs`. Not serialized. Added
  `Combatant0Name`, `Combatant1Name`, `StageName` (display names, filled by whoever builds the encounter).

## Not carried over

- `Assets/Systems/Common/CombatantDatabaseSO.cs` (GUID `1595bd84c5d634846a77d9187033f114`): empty
  and unused, no asset; deleted with the old code.
