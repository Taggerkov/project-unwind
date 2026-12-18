# Redeemer actions

Open **Redeemer_Duels.blend** in Blender 5.3. Select Rig, change the Dope Sheet to Action Editor and choose an action. Play at 60 fps with frame dropping off to inspect individual contacts. The Open prefix means Unguarded. Guarded.Swap raises the shield and Open.Swap lowers it. The armor plates and costume colors are fitted in Unity.

Each action is a baked take on the deform bones. Edit this copy independently of RDR_EXP.blend, which retains the original control rig. The first Blender frame corresponds to combat frame zero. The game samples the take once per simulation tick and holds the last sample during hitstop. The simulation owns horizontal travel, jump height, landing and collision boxes. Review in place in Blender.

| Actions | Blender frames | Contact begins |
|---|---:|---:|
| Stand, Advance, Retreat | 96, 26, 32 | Loop |
| Sink, Crouch, Rise | 6, 72, 6 | Crouch loops |
| JumpLoad, Jump, Land | 3, 80, 5 | Landing interrupts Jump |
| Recoil, Deflect | 20, 10 | Resampled to actual stun |
| Jab | 15 | 7 |
| Run | 18 | Loop |
| ChainI, ChainII, ChainIII | 31, 31, 15 | 7 |
| Backstep, AirRetreat, AirAdvance | 26, 10, 20 | Backstep ends on landing |
| Sweep | 22 | 9 |
| IronBell | 36 | 15 |
| ShieldBash | 22 | 7 |
| Swap | 10 | Stance changes on entry |
| FallingStrike | 20 | 7 |
| KneeTap, AnkleReap | 17, 31 | 6, 12 |
| CrownBreaker | 36 | 17 |
| AirShield, Plummet | 20, 29 | 6, 13 |
| Bulwark, WideHook | 26, 28 | 10, 11 |
| Parry, Riposte | 22, 21 | Deflect on 3–7, strike on 6 |
| Clinch, Break | 24, 14 | Grab on 6, escape separates both |
| Knockdown, StandUp, RollBack | 26, 14, 20 | Protected for 26, 14, 12 |
| RisingShield | 26 | 10 |
| Caught, ShoulderToss | 10, 26 | Break on 1–8, throw lands on 9 |

## Export edits

Save the file in this directory. Keep both takes of a move the same length and keep the action names and bone names intact. From the project root run

```bash
src=_Dev/AssetSource/Characters/RDR
blender -b --disable-autoexec "$src/Redeemer_Duels.blend" -P "$src/export_actions.py"
```

This updates both Duels.bytes and Contacts.bytes under Assets/Resources/Vespers. Keep the two exports together. Unity reads its ordered pairs of takes using the move ID and stance. The armature's duel_actions property records the order. The Unity PlayMode test EveryMoveHasTwoAnimatedTakes checks playback on the actual character.

Running duels.py on RDR_EXP.blend regenerates the entire file and binary from the authored choreography and grip pose. It overwrites manual edits to Redeemer_Duels.blend.


## Contact editing

Each sample in collision.py is in metres, with Blender −Y forward and Z up. Body regions follow the armour and joints. The shield is sliced across its evaluated silhouette, including edge intersections. It receives blocked hits only while the normal directional block is legal. The same profile strikes during a bash. The weapon head, four links and haft strike during flail attacks. Punch uses the weapon hand alone. The ECS move program controls the live window and hit memory. For new moves update the move IDs in collision.py and the frame ranges in LiveContactsTrackBothWeapons.

The PlayMode test LiveContactsTrackBothWeapons checks the contact buffers against the skinned Unity flail head and shield on every active tick in both stances and facings. Run tools/playtest.sh Unwind.Tests.DuelTests after rebaking.
