# Monster Attack TD

A 2D top-down tower defense game built in Unity. Waves of monsters march along a path toward your city. Place and upgrade towers beside the path to stop them before the city runs out of lives.

## Gameplay

- **Build:** between waves, spend gold to place, upgrade or sell towers.
- **Fight:** start the wave. Monsters walk the path and your towers fire on them automatically.
- **Reward:** every kill pays gold, and clearing a wave pays a bonus.
- **Win or lose:** clear all the waves to save the city. Let too many monsters through and it falls.

**Towers:** Archer (cheap all-rounder), Cannon (splash damage), Frost (slows enemies), Ballista (heavy single-target).
**Monsters:** Grunt, Runner (fast), Swarmling (comes in packs), Brute (tank), plus a boss on the final wave.

## Tech

- Unity (current LTS) with the 2D Universal Render Pipeline
- Mouse-only controls, so the same build plays on desktop and in the browser
- Target platforms: Windows/macOS builds first, then WebGL

![Title screen](docs/screenshot-title.png)

![Prototype screenshot](docs/screenshot-prototype.png)

## Status

First playable prototype: one map, Archer and Cannon towers, Grunt and Runner monsters, five waves. All art is drawn in code from simple shapes; any tower or monster can use a real sprite instead by setting its Sprite field in `Assets/Data`.

## Getting started

1. Clone this repo.
2. In Unity Hub, choose **Add > Add project from disk** and pick this folder. It uses Unity **6000.0.29f1** (Unity 6 LTS); add the WebGL Build Support module for browser builds.
3. Open `Assets/Scenes/Main.unity` and press Play. The title screen comes first; press Play or Enter.

## Controls

| Action | Mouse | Key |
| --- | --- | --- |
| Pick a tower | Click it in the bottom bar | 1, 2 |
| Place it | Click a grass tile (hold Shift to place several) | |
| Cancel | Right-click | Esc |
| Select a tower | Click it | |
| Change its target (First, Last, Strongest) | Target button | T (Shift+T goes back) |
| Upgrade it (2 levels, +50% damage each) | Upgrade button | U |
| Sell it (70% refund) | Sell button | |
| Start the next wave | Start Wave | Space |
| Speed 1x / 2x | 1x button | F |
| Pause | Pause button | P |
| Mute sound | Sound button | M |

## Project layout

- `Assets/Scripts` – game code (`Core`, `Gameplay`, `UI`, `Audio`, `Data`) and an editor tool under `Editor`. Sound effects are synthesised in code by `Audio/SoundSynth.cs`
- `Assets/Data` – tower, monster, wave and level assets. Tune the numbers here in the Inspector, no code changes needed
- `Assets/Scenes/Main.unity` – the game scene
- `Assets/Tests/PlayMode` – automated playthrough tests (Window > General > Test Runner)

The **Monster Attack TD > Create Playtest Content** menu recreates any missing data assets or the scene. It never overwrites existing ones.
