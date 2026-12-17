# Project Unwind

A 2.5D, one-versus-one fighting game built in Unity 7 (URP) for the GMD course. Two combatants fight on a 2D plane
rendered with 3D assets and lighting, in a Medieval European grimdark setting. Design and combat feel take Arc System
Works (Guilty Gear, BlazBlue) as their reference point, prioritising mechanical depth over newcomer approachability.

The match is a deterministic simulation on a fixed 60 Hz tick, written as data and pure functions on Unity Entities
and compiled with Burst. It runs in its own world, apart from rendering, input devices, audio and menus, which only
read its state. `Assets/Unwind/SPEC.md` describes the rules and the step order.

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

## Controls

Six action buttons and 8-directional movement per player, playable on gamepad or keyboard. Direction uses numpad
notation in character space (6 is always toward the opponent).

| Action  | Gamepad    | Keyboard | Notation |
|---------|------------|----------|----------|
| Move    | Left Stick | W A S D  | 8 4 2 6  |
| Light   | A          | U        | L        |
| Medium  | B          | I        | M        |
| Heavy   | X          | O        | H        |
| Unique  | Y          | L        | U        |
| Guard   | LT         | J        | G        |
| Ability | RT         | K        | AB       |

## Building

Open the project in Unity 7 (7000.0.0b1, URP). Desktop players use the CoreCLR scripting backend. There is no CLI
build; use the Unity Editor. The simulation's tests are in `Assets/Unwind/Tests/` (Test Runner, EditMode). After cloning, run
`configure-unity-git.sh` once to set up the git hooks.

Use the Game.unity scene to play the game.

## Telemetry

On desktop builds the game shares its public match state with tools on the same machine through
[Kerygma](https://gitlab.com/taggerkov/kerygma): the game state, the round, timer and stage, and for each fighter
the name, health, round wins, position, posture, running move and stun, with an event for every hit, round end and
match end. A stream overlay or an inspector reads it from the endpoint `io.github.taggerkov.project-unwind`
without touching the game's memory. Nothing can be written back, and the Web build does not share. The
channels are declared in `Assets/Unwind/Telemetry/MatchSurface.cs`.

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