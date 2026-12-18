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

## Status

Early development. The first playable prototype will have one map, two towers, two monster types and five waves.

## Getting started

1. Clone this repo.
2. Open the folder in Unity Hub with a current LTS editor (include the WebGL Build Support module for browser builds).
