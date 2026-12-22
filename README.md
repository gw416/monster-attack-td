# Monster Attack TD

A 2D top-down tower defense game built in Unity. Waves of monsters march along a path toward your city. Place and upgrade towers beside the path to stop them before the city runs out of lives.

**[▶ Play in your browser](https://gw416.github.io/monster-attack-td/)** (desktop browser, mouse and keyboard)

## Gameplay

- **Build:** between waves, spend gold to place, upgrade or sell towers.
- **Fight:** start the wave. Monsters walk the path and your towers fire on them automatically.
- **Reward:** every kill pays gold, and clearing a wave pays a bonus.
- **Win or lose:** clear all the waves to save the city. Let too many monsters through and it falls.

**Towers:**
- **Archer** – cheap all-rounder
- **Cannon** – splash damage for groups
- **Sniper** – very long range, heavy hits, very slow
- **Trebuchet** – hurls a boulder that rolls in a straight line and hits every monster on its path
- **Wizard** – pick one of three schools of magic for good (the other two close), then level it up 3 times: **Fire** (big single-target damage; every third shot sets the ground burning, and monsters that cross it burn for 2 seconds), **Lightning** (jumps from monster to nearby monster) and **Water** (every third shot leaves a puddle for 2 seconds that slows monsters walking through it)

**Monsters:** Grunt, Runner (fast), Swarmling (tiny, in big packs), **Brute** (armour: every hit loses 4 damage), **Bat** (flies straight to the city, ignoring the path), **Healer** (mends the monsters around it), a **Golem** mini boss on waves 5, 10, 15 and 20 (tougher each time, costs 6 lives; on wave 10 it breaks into 2 Little Golems when destroyed, and on waves 15 and 20 into 3, which each break into 2 Tiny Golems), and the **Monster King**, who marches on the city after wave 20 (on Hard he calls Swarmlings to his side). If he reaches it, the city falls.

**Before each game** pick a path (Short = hard, Medium, Long = easy) and a difficulty (Hard: 10 lives, 150 gold, monsters toughen 12% a wave instead of 11%, and the King calls Swarmlings; Normal: 15 lives and 150 gold; Easy: 20 lives and 150 gold). During play, 500 gold repairs the city for 5 lives.

## Tech

- Unity (current LTS) with the 2D Universal Render Pipeline
- Mouse-only controls, so the same build plays on desktop and in the browser
- Target platforms: the web (GitHub Pages) now, Windows/macOS builds later. Rebuild the web version from **Monster Attack TD > Build Web Version** in Unity, output goes to `Builds/Web`

![Title screen](docs/screenshot-title.png)

![Prototype screenshot](docs/screenshot-prototype.png)

## Status

Playable prototype: one map with three path layouts and three difficulties, five towers with five upgrades each (Sniper and Trebuchet unlock at wave 5, Wizard at wave 10), 20 waves of nine monster types with Golem mini bosses, and a final boss. All art is drawn in code (shaded, outlined shapes and a painted map); any tower or monster can use a real sprite instead by setting its Sprite field in `Assets/Data`.

## Getting started

1. Clone this repo.
2. In Unity Hub, choose **Add > Add project from disk** and pick this folder. It uses Unity **6000.0.29f1** (Unity 6 LTS); add the WebGL Build Support module for browser builds.
3. Open `Assets/Scenes/Main.unity` and press Play. The title screen comes first; press Play or Enter. **Towers & Monsters** (on the title and pause screens) lists every tower and monster with its stats.

## Controls

| Action | Mouse | Key |
| --- | --- | --- |
| Pick a tower | Click it in the bottom bar | 1 to 5 |
| Place it | Click a grass tile (hold Shift to place several) | |
| Cancel | Right-click | Esc |
| Select a tower | Click it | |
| Change its target (First, Last, Strongest) | Target button | T (Shift+T goes back) |
| Upgrade it (5 upgrades, each +40% damage and a 1-tile-wider range; costs rise each level). Hover the button to preview the new range and stats | Upgrade button | U |
| Wizard magic: pick Fire, Lightning or Water, then level it up | Magic panel above the tower bar | |
| Sell it (70% refund) | Sell button | |
| Start the next wave (or face the boss early) | Start Wave | Space |
| Speed 1x / 2x | 1x button | F |
| Pause menu: resume, Towers & Monsters, restart from wave 1, quit to main menu | Menu button | P |
| Repair the city: 500 gold for 5 lives | Repair button next to Lives | R |
| Mute sound | Sound button | M |

## Project layout

- `Assets/Scripts` – game code (`Core`, `Gameplay`, `UI`, `Audio`, `Data`) and an editor tool under `Editor`. Sound effects are synthesised in code by `Audio/SoundSynth.cs`, and the title music is an original tune rendered by `Editor/ThemeComposer.cs`
- `Assets/Data` – tower, monster, wave and level assets. Tune the numbers here in the Inspector, no code changes needed
- `Assets/Scenes/Main.unity` – the game scene
- `Assets/Tests/PlayMode` – automated playthrough tests (Window > General > Test Runner)

The **Monster Attack TD > Create Playtest Content** menu recreates any missing data assets or the scene. It never overwrites existing ones.
