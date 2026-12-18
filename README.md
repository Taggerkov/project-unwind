# Project Unwind

A 2.5D, one-versus-one fighting game built in Unity 7 (URP) for the GMD course. Two combatants fight on a 2D plane
rendered with 3D assets and lighting, in a Medieval European grimdark setting. Design and combat feel take Arc System
Works (Guilty Gear, BlazBlue) as their reference point, prioritising mechanical depth over newcomer approachability.

The match is a deterministic simulation on a fixed 60 Hz tick, written as data and pure functions on Unity Entities
and compiled with Burst. It runs in its own world, apart from rendering, input devices, audio and menus, which only
read its state. `Assets/Unwind/SPEC.md` describes the rules and the step order.

## Kerygma

The game uses [Kerygma](https://gitlab.com/taggerkov/kerygma), an IPC protocol through which a game shares its public
data with other programs on the same machine. Desktop builds share the live match with tools such as stream overlays,
bots and the Kerux inspector, which then need not read the game's memory. It is currently available for testing only.
[Telemetry](#telemetry) lists the channels.

## Links

- **Play WebGL build:** [GitHub Pages](https://taggerkov.github.io/project-unwind/) (tested on Windows: Firefox / Edge)
- **Demo video:** [YouTube](https://youtu.be/tcDMvHKQf80)

## Blog Posts

1. [Roll-a-Ball: Building My First Unity Scene](Blogs/P1_Roll-a-Ball.md)
2. [Game Design Document](Blogs/P2_GDD.md)
3. [Milestone 1: The Tick System](Blogs/P3_Milestone1.md)
4. [Milestone 2: The Combat System](Blogs/P4_Milestone2.md)
5. [Milestone 3: The Playable Core](Blogs/P5_Milestone3.md)
6. [Showcase and Conclusion](Blogs/P6_Conclusion.md)

## Desktop demo

Unpack the complete archive and launch `Unwind.exe` on Windows, `./Unwind.x86_64` on Linux or `Unwind.app` on an Apple Silicon Mac.
Press **L** or the gamepad **south button** to join, then confirm Play. Join a second device at the
main menu for local versus. A solo player selects both Redeemers and fights the CPU. Confirm the
Ruined Cathedral to start. P1 wears ivory and crimson, P2 wears steel and blue.

Win two 99-second rounds. Knock out the opponent or finish with more health. Use the pause menu
to review commands, restart the duel or return to the main menu.

| Action | Keyboard | Xbox layout | Stamina |
|---|---|---|---|
| Move, crouch, jump | WASD | Stick or D-pad | Free |
| Run or backdash | Double tap toward or away | Same | Free |
| Manual block | Hold away | Hold away | Free |
| Punch | U | X | 10 |
| Chain sweep | I | Y | 18 |
| Heavy strike | O | B | 28 |
| Shield bash | L | A | 16 |
| Falling strike | Air U | Air X | 15 |
| Chain special | Down, down-back, back + U | Same motion + X | 18 per strike |
| Knee tap (low) | Down + U | Down + X | 9 |
| Ankle reap (low, knockdown) | Down + I | Down + Y | 24 |
| Crown breaker (overhead) | Forward + O | Forward + B | 26 |
| Air shield (overhead) | Air L | Air A | 14 |
| Plummet (overhead) | Air O | Air B | 23 |
| Bulwark (Guarded) | Forward + L | Forward + A | 20 |
| Wide hook (Unguarded) | Forward + L | Forward + A | 22 |
| Parry into riposte | Back + L | Back + A | 14 |
| Clinch and throw | K | RT | 18 |
| Escape a throw | Tap K on capture | Tap RT on capture | Free |
| Roll back on wake-up | Hold away while down | Same | Free |
| Rising shield | Hold L while down | Hold A while down | 20 |
| Change stance | J | LT | Free |
| Pause or resume | Esc | Start | |
| Rematch while paused or after victory | R | Y | |
| Return to menu while paused or after victory | Q | B | |

### Stamina and stance

Start unguarded with 100 stamina. Try a close punch into a sweep, then a heavy strike.
Connected attacks can cancel into other attacks. There is no universal combo-length limit.
Each attack costs stamina when started, including misses. A move you cannot afford stays unavailable.
The three-part chain special has two follow-ups. Repeat its motion after each hit to launch on the third.

Changing stance takes ten ticks. Guarded shortens incoming hitstun by about a quarter, rounded to the
nearest tick. A nine-tick punch leaves seven ticks of hitstun. Guarded automatically blocks while free to defend, including while walking.
Horizontal movement is 25% slower. Unguarded requires holding away. In both stances, stand to
block overheads and crouch to block lows. Attacking and recovering leave you exposed.

Parry catches strikes on ticks 2 through 6 and automatically answers with a flail swing.
A close throw beats both blocking and parrying. Press throw on capture or in the next seven ticks
to break the grip. A completed throw or grounded ankle reap knocks the opponent down for 26 ticks.
Stay neutral for a protected stand-up, hold away to retreat, or hold shield for an attacking
wake-up. Rising shield costs 20 stamina and becomes vulnerable before its strike.

Guarded recovers 12 stamina per second and Unguarded recovers 24. Attacks and stance changes start
a 30-tick recovery delay. Once the delay expires, stamina returns in neutral. Hitstop freezes both
the delay and recovery. Each round resets both fighters to full stamina and Unguarded.

### Fighting the CPU

The CPU watches your stance and remembers blocks within each round. If you stay Guarded, expect
ankle reaps against standing guard and overheads against crouching guard. At close range it can
grab either posture. Interrupt its approach with a poke, change height as it winds up, or press
K / RT as the grab connects to break the throw.

Watch its stamina bar. When it drops below 23, the CPU usually backs off and saves up to 52 before
attacking again. It can still defend or finish a confirmed chain. Its stance changes, parries,
throw escapes and attacks use the same commands and costs as yours.

## Building

Open `Assets/Scenes/Game.unity` in Unity 7000.0.0b1 with URP, CoreCLR and desktop build support.
The imported stage and its materials are included. Run the tests through Unity Test Runner.
The DevBox scripts share a project lock. Close interactive Unity sessions before using them.

```sh
bash tools/test.sh
bash tools/playtest.sh
tools/demo.sh windows
tools/demo.sh linux
tools/demo.sh macos
```

The build script uses the host Ubuntu Distrobox, rebuilds Addressables and writes to
`Builds/Windows`, `Builds/Linux` or `Builds/macOS`. Keep the player data, runtime and native libraries beside the executable.
The WebGL link above refers to the earlier course version.

### Art sources

The editable stage is in `_Dev/AssetSource/Cathedral/Vespers.blend`. The stage generator
`nave.py` recreates that file and the FBX, overwriting manual changes to both. The NumPy script
`paint.py` regenerates tileable surfaces, relief maps and ambient wind. Run generators from
the repository root. After intentional regeneration, `tools/demo.sh import` replaces the stage
scene contents except for Common_Spawn and reassigns the materials. Redeemer's modular plate
is generated on the existing skeleton by `Reliquary` at match load.

## Telemetry

Desktop builds share read-only match data through [Kerygma](https://gitlab.com/taggerkov/kerygma)
on the local endpoint `io.github.taggerkov.project-unwind`. Use the host listing for channel IDs and
encodings. Send an empty request for the latest value of a state channel. A late-joining overlay should
request the catalogues once, then listen for changes. The Web build does not host an endpoint.

| Channel | Meaning |
| --- | --- |
| `game.state` | `mainmenu`, `characterselect` or `combat`. Discard match data on exit. Requests for match values are then declined. |
| `match.id` | Opaque identifier shared by all rounds. A rematch gets a fresh ID. |
| `match.phase`, `match.paused` | Phase progresses through `starting`, `fighting`, `intermission` and `over`. Pause is independent and leaves the phase readable. |
| `match.tick`, `match.timer`, `match.hitstop` | World tick, seconds remaining and freeze ticks left. The simulation runs at 60 Hz. |
| `match.intermission`, `match.last_winner`, `match.last_reason`, `match.winner` | Between-round flag and persistent results. Winners are 1 or 2, with 0 for undecided. Reasons are `none`, `knockout` or `timeout`. |
| `p1.moves`, `p2.moves` | JSON object with a `moves` array indexed by `move_id`. Each entry includes id, name, category, role, posture, stance, cost, swap, follow_up and inputs. Alternatives use fighter-relative simulation commands. Automatic states can have empty inputs. |
| `p1.move_id`, `p1.move`, `p1.move_frame` | Current catalogue index (−1 for none), name and frame. All fighter fields also exist under `p2.`. |
| `p1.hp`, `p1.hp_max`, `p1.life` | Remaining HP, maximum HP and life fraction from 0 to 1. |
| `p1.guarded`, `p1.autoblock` | Stance and whether the current move permits automatic blocking. Throws and attack height still matter. |
| `p1.stamina`, `p1.stamina_max`, `p1.regen_delay` | Stamina in move-cost units, maximum and delay in ticks. |
| `p1.ai_state`, `p1.ai_saving` | CPU phase (`waiting`, `reposition`, `executemotion`, `cooldown`) and stamina conservation. Human and idle slots report `none` and false. |
| `p1.ai_guard_habit`, `p1.ai_pressure` | CPU estimates of the opponent's reliance on guard and recent incoming pressure, each 0–180. No inputs or planned actions are shared. |

State normally updates at 30 Hz and the timer at 10 Hz. Hits, blocks and round boundaries publish
immediately before their events. Non-final rounds reset on the very next simulation tick. Listen for
`round.end` or read the persistent result fields when polling. The other event channels are
`combat.hit` and `match.end`. Each contact includes the attacker's `move_id`, `tick`, `round`,
`counter`, `parry` and `throw`. A counter interrupts an attack during startup.

Choose **Project Unwind** in KerOBS and KerBot. Add `http://127.0.0.1:8765/overlay/active`
as a transparent 1920 × 1080 OBS Browser Source. KerBot stores results locally under short
`UNW-` codes. Try **Commands** or use `/live` and `/match` with a configured Discord bot. See [MatchSurface](Assets/Unwind/Telemetry/MatchSurface.cs) for the full
set of live fields, including position, posture, controller, round wins, stage and stun.

## Third-Party Code

Pulled via the Unity Package Manager (see `Packages/manifest.json` for exact versions):

- [Reflex](https://github.com/gustavopsantos/reflex): dependency injection
- [UniTask](https://github.com/Cysharp/UniTask): allocation-free async/await for Unity
- [Eflatun.SceneReference](https://github.com/starikcetin/Eflatun.SceneReference): type-safe scene references

Embedded under `Packages/`:

- [KerUnity](https://gitlab.com/taggerkov/kerygma) (`org.kerygma.unity`): the Kerygma host for Unity, with its native
  library for Linux, Windows and macOS

Imported directly under `Assets/Plugins/`:

- [SerializedCollections](https://assetstore.unity.com/packages/tools/utilities/serialized-dictionary-243052) (
  AYellowpaper): serialised dictionaries in the Inspector

## Third-Party Assets and Tutorials

https://learn.unity.com/project/roll-a-ball  
https://youtu.be/1OwQflHq5kg?si=Gu1kbKsRFmfk6y_v  
https://youtu.be/6DcwHPxCE54?si=tUQlNNojFARFtJLO  
https://youtu.be/fqb9MfRqK9I?si=MTQGBoqNkfEE0r3Y  
https://youtu.be/hLArq9nmnyU?si=BA-ZuS_o4yptACIO  

## Roll-a-Ball Demo

Blog 1 documents a different, self-contained demo project built earlier in the course. It lives in its own repository,
and its documentation, including its third-party asset and tutorial credits, is in that repository's README.

## Screenshots

![MainMenu from Dev Pov](Blogs/Resources/RM_devMain.png)
![Combat from Dev PoV](Blogs/Resources/RM_devCombat.png)

## Author

Taggerkov. The GitHub-username to name to student-number table is included in the WISEflow submission PDF.
### Redeemer animations

[Blender actions and export instructions](_Dev/AssetSource/Characters/RDR/README.md) cover both stances for every move. The editable file is `Redeemer_Duels.blend`. The presentation layer reads the baked local transforms at 60 Hz. Movement and hit detection remain in the deterministic simulation.
