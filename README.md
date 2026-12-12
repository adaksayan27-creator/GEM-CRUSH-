# GEM-CRUSH

A 2D Match-3 puzzle game built with **Unity 6 (`6000.3.11f1`)** and the **Universal Render Pipeline (URP 2D)**. Match colorful gems on an 8×8 grid, create explosive special gems, trigger chain reactions, and reach the target score before running out of moves.

---

## Features

### Core Match-3 Gameplay (`GridManager.cs`, `Gem.cs`)
- **8×8 Interactive Grid**: Configurable grid dimensions (`rows`, `columns`, `cellSize`) centered in the scene. Initial board generation prevents accidental starting 3-in-a-row matches.
- **6 Gem Types**: `Blue`, `Green`, `Purple`, `Red`, `White`, and `Yellow`.
- **Click-to-Swap Controls**: Click a gem to select it (scales up to `1.3×`), then click an adjacent neighbor to swap. Swaps that do not produce a match (and do not involve a special gem) smoothly revert.
- **Smooth Cascades & Trails**: Matched gems clear, remaining gems drop down (`DropGemsSmooth`), and new gems fall in from above (`FillGridSmooth`) with `TrailRenderer` motion trails. Cascading matches resolve automatically.
- **Idle Hint System**: After 5 seconds of inactivity, the board detects a valid move (`GetValidMoves`) and pulses the two candidate gems (`SetHintGlow`).

### Special Gems & Chain Reactions
Matching 4 or more gems spawns special power-up gems with an orbiting golden trail (`GlowRotator`):
- **Horizontal Bonus** (4-gem horizontal match): Clears the entire row when matched or swapped.
- **Vertical Bonus** (4-gem vertical match): Clears the entire column when matched or swapped.
- **Mine** (5+ gem match): Clears a 3×3 area around its position and plays a VFX Graph explosion (`VisualEffect`).
- **Chain Reactions**: Special gems caught inside another special gem's blast radius detonate recursively, and swapping any special gem activates its effect immediately.

### Scoring, Moves & Auto-Play (`ScoreManager.cs`)
- **Score & Move Tracking**: Starts with `30` moves and a target score of `1000` (configurable in the Inspector). Normal gems award `10` points; special gems award `30` points.
- **Target Reached Auto-Play**: Reaching the target score activates `StartAutoPlay()`, automatically playing valid moves for any remaining moves before displaying the Win panel and triggering the world-space win `VisualEffect`.
- **Win / Game Over & Restart**: Displays `winPanel` or `gameOverPanel` when moves reach `0`, with scene reload support via `RestartButton.cs` / `ScoreManager.RestartGame()`.

### Visuals & Audio
- **URP 2D Lighting (`LightRotator.cs`)**: Orbits a `Light2D` in a circle while pulsing its intensity over time.
- **VFX Graph & Particles**: Uses `com.unity.visualeffectgraph` (`17.3.0`) for gem/mine destruction effects (`VFX_CellCrash.prefab`) and win celebrations.
- **Audio**: Supports looping background music and sound effects for gem swaps, moves, normal clears, and mine blasts.

---

## Project Structure

```text
My project/
├── Assets/
│   ├── Audio/                  # Custom audio clips (e.g., candy_crush_victory.mp3)
│   ├── GemHunterMatch/         # Unity 2D Gem Hunter Match sample pack (art, fonts, UI, sample scenes)
│   ├── Prefabs/
│   │   ├── GEMS/               # Gem & special gem prefabs (Blue, Green, Purple, Red, White, Yellow, HorizontalBonus, VerticalBonus, mine)
│   │   ├── Background.prefab
│   │   ├── MyLight.prefab
│   │   └── VFX_CellCrash.prefab
│   ├── Scenes/
│   │   └── SampleScene.unity   # Main custom Match-3 game scene
│   ├── Scripts/
│   │   ├── Gem.cs              # Gem data, selection, hint glow, special glow, and VFX playback
│   │   ├── GridManager.cs      # Grid generation, swapping, match detection, cascades, hints, and auto-play
│   │   ├── LightRotator.cs     # Orbiting & pulsing URP 2D light controller
│   │   ├── RestartButton.cs    # UI button helper to reload the active scene
│   │   └── ScoreManager.cs     # Score/move UI, win/game-over state, and auto-play trigger
│   ├── Settings/               # URP 2D renderer, volume profiles, and sprite atlases
│   └── sprites/                # Custom sprite assets
├── Packages/
│   └── manifest.json           # Unity package dependencies (URP, 2D Feature, Input System, VFX Graph, uGUI)
└── ProjectSettings/
    ├── EditorBuildSettings.asset
    └── ProjectVersion.txt      # Unity 6000.3.11f1
```

---

## Getting Started

### Prerequisites
- **Unity Hub**
- **Unity `6000.3.11f1`** (with 2D / URP support)

### Running the Project
1. Clone the repository:
   ```bash
   git clone https://github.com/adaksayan27-creator/GEM-CRUSH-.git
   ```
2. Open **Unity Hub**, click **Add**, and select the `My project` folder.
3. Open the project with **Unity `6000.3.11f1`**.
4. In the Project window, open `Assets/Scenes/SampleScene.unity`.
5. Press **Play** in the Unity Editor to play.

---

## Tech Stack
- **Engine**: Unity `6000.3.11f1`
- **Language**: C#
- **Rendering**: Universal Render Pipeline (`com.unity.render-pipelines.universal` `17.3.0`) & URP 2D Lighting
- **VFX & UI**: Unity VFX Graph (`17.3.0`), Unity UI (`com.unity.ugui` `2.0.0`), TextMeshPro
- **Input**: Unity Input System (`1.19.0`) & `OnMouseDown` 2D collider interaction
