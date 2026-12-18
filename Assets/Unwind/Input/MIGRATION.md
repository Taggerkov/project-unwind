# Unwind.Input: migration at cutover

Each script that existing assets reference takes over the old script's `.meta` (its GUID): delete the
`.meta` the editor generated for the new script, move the old `.meta` next to it, delete the old script.

## Scripts that assets reference

- `Assets/Unwind/Input/PlayerLinker.cs` <- `Assets/Systems/Input/PlayerLinker.cs`
  (GUID `a2bf6a2c6b4ef654e8e37b2a797d5c8c`). Fields `playerInput`, `multiplayerEventSystem`,
  `inputSystemUIInputModule`: unchanged. Asset: `Assets/Systems/Core/PlayerClient.prefab` (the player
  prefab of the `PlayerInputManager` on `Assets/Resources/GlobalSystems.prefab`). No prefab edit.

## Members that changed on `PlayerLinker`

| Old | New |
|---|---|
| `PlayerId` | `PlayerIndex` |
| `PlayerInputProvider` (built in `Awake`, never released) | `Device` (`PlayerDevice`, built in `OnEnable`, disposed in `OnDisable`; null while disabled) |
| `PlayerInputProvider.DeviceName`, `.ControlScheme` (captured once) | `DeviceName`, `ControlScheme` (read live from `PlayerInput`) |
| `OnUISubmit`, `OnUINavigate` | moved to the menu UI (`Unwind.UI.MenuPlayer`, internal), which is their only user |

## Types replaced

| New | Old |
|---|---|
| `PlayerDevice` | `PlayerInputProvider` (its buffer and `IInputProvider` role belong to the simulation now) |
| `InputLatch` | `ButtonTracker` and the direction latch of `PlayerInputProvider` |
| `NumpadDirection.FromAxes` | `InputUtils.VectorToNumpad` and `InputUtils.NumpadToInputType` |
| `PlayerRegistry` (`Unwind.Input`) | `Systems.Core.PlayerRegistry` |

Caller changes:

| Old call | New call |
|---|---|
| `provider.UpdateFrameInput()` once per tick | `linker.Device.Sample()` once per tick, written to the fighter's `InputCommand` |
| `provider.Flush()` | `linker.Device.Flush()` |
| `registry.GetAllPlayers()` (new list per call) | `registry.Players` (kept up to date, slot order) or `registry.Get(slot)` |
| `registry.OnPlayerJoined`, `OnPlayerLeft` | `registry.PlayerJoined`, `PlayerLeft` |
| `new DummyInputProvider()` | nothing: a slot without a player keeps a default (neutral) `InputCommand` |

Registration in the composition root (Reflex is not referenced): `new PlayerRegistry(playerInputManager)`
with the `PlayerInputManager` on the global systems root, disposed with the root.

## Assembly

`Unwind.Input.asmdef` now lists `UnityEngine.UI` explicitly: `MultiplayerEventSystem` derives from the
UGUI `EventSystem`.

## Not ported

- `InputUtils.CompressedInput`: used only by the input history overlay (presentation).
- `DummyInputProvider`, `TickInputExtensions`, `IInputProvider`, `EInputProviderType`: the tick driver
  writes `InputCommand` directly.
