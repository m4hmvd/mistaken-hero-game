# Project File Structure & Asset Organization

Guidelines for team members on where to place files and how to organize the Unity project.

---

## Directory Overview

All game files must be placed inside the `Assets/` directory in their respective folders. Do not save files or loose assets directly in the root of `Assets/`.

```text
Assets/
├── Audio/            # Audio files (Music and SFX)
├── Characters/       # All character assets organized by character
│   ├── Asfour/       # Sprites, Animations, and Prefabs for Asfour
│   ├── FaresElAsab/  # Sprites, Animations, and Prefabs for Fares
│   └── ...
├── Environment/      # Backgrounds, Props, and Tilesets
│   ├── Backgrounds/  # Parallax background strips
│   ├── Props/        # Interactive world props and obstacles
│   └── Tilesets/     # 64x64 modular rule tiles and palettes
├── Items/            # Pickups (grapes, powerups), weapons, collectibles
│   ├── Prefabs/
│   └── Sprites/
├── Materials/        # 2D physics materials (.physicsMaterial2D) and shaders
├── Prefabs/          # Global system prefabs (GameManager, Cameras)
├── Reference/        # Visual reference media
├── Scenes/           # Unity scene files (.unity)
├── Scripts/          # C# source code (Player, Enemies, UI, Core)
└── UI/               # Typography, HUD sprites, and menu widgets
    ├── Fonts/        # Fonts and TextMeshPro font assets
    ├── Prefabs/      # UI widgets and popups
    └── Sprites/      # UI icons, buttons, dialog boxes
```

---

## Asset Placement Rules

### 1. Scenes (`Assets/Scenes/`)
- `Main.unity`: The central shared scene for the game build. Do not work directly in this file while developing features.
- `Sandbox_[YourName].unity`: Personal testing scene. Use your sandbox to build and test features in isolation before assembling them into the main scene.

### 2. Prefabs (`Assets/Prefabs/`)
- Every interactive or visual game element must be turned into a Prefab.
- Group prefabs by category (`Characters`, `Environment`, `Items`, `UI`).
- When modifying a prefab, edit the prefab asset directly, not an instance inside a shared scene.

### 3. Scripts (`Assets/Scripts/`)
- Place C# scripts in the folder matching their system domain.
- Script filenames must match the class name exactly:
  - Class `PlayerMovement` -> File `PlayerMovement.cs` inside `Assets/Scripts/Player/`.
  - Class `HealthPickup` -> File `HealthPickup.cs` inside `Assets/Scripts/Items/`.

### 4. Audio (`Assets/Audio/`)
- Put looped music tracks in `Audio/Music/`. Set Load Type in Unity Inspector to `Streaming`.
- Put short sound effects (jumps, hits, clicks) in `Audio/SFX/`. Set Load Type to `Decompress On Load`.

### 5. Characters (`Assets/Characters/`)
- All assets for a specific character live inside `Assets/Characters/[CharacterName]/`:
  - `Assets/Characters/[CharacterName]/Sprites/`: 64-bit sprite sheets (`.png`) generated from [AI Art Prompt System](art-prompt.md).
  - `Assets/Characters/[CharacterName]/Animations/`: Animation clips (`.anim`) and Animator controllers (`.controller`).
  - `Assets/Characters/[CharacterName]/`: Assembled character Prefabs (`.prefab`).
- Ensure texture import settings in Unity adhere to project-wide best practices:
  - Texture Type: `Sprite (2D and UI)`
  - Sprite Mode: `Multiple`
  - Pixels Per Unit (PPU): `64` (matches 1 Unity physics meter)
  - Mesh Type: `Full Rect`
  - Filter Mode: `Point (no filter)` (required for crisp 64-bit pixel art)
  - Compression: `None`
  - Sprite Editor Slicing: `Grid By Cell Count` with Pivot set to `Bottom`

### 6. Environments (`Assets/Environment/`)
- When generating modular tilesets, parallax backgrounds, or level props using AI, follow the unified XML prompt template in [Environment Art Prompt System](environment-prompt.md).
- Save tileset palettes inside `Assets/Environment/Tilesets/`, parallax layers inside `Assets/Environment/Backgrounds/`, and props inside `Assets/Environment/Props/`.
- Maintain identical `PPU = 64` across all environment tiles so platforms align 1:1 with the 64x64 Unity Tilemap Grid and character colliders.

### 7. Items & Pickups (`Assets/Items/`)
- Place 64-bit collectible sprite sheets (grapes, energy drinks, soda cans) in `Assets/Items/Sprites/`.
- Assemble functional item Prefabs with BoxCollider2D (Is Trigger) and item scripts in `Assets/Items/Prefabs/`.

### 8. User Interface (`Assets/UI/`)
- Place UI sprite slices (HUD borders, dialogue boxes, buttons) in `Assets/UI/Sprites/`.
- Place TextMeshPro font assets and pixel fonts in `Assets/UI/Fonts/`.
- Store canvas prefabs (HealthBar, PauseMenu, DialogueBox) in `Assets/UI/Prefabs/`.

---

## Naming Conventions

Maintain consistent naming across all project files:

| Asset Type           | Convention                       | Example                                     |
| :------------------- | :------------------------------- | :------------------------------------------ |
| C# Scripts           | `PascalCase`                     | `PlayerController.cs`, `EnemyPatrol.cs`     |
| Prefabs              | `PascalCase`                     | `Player.prefab`, `GrapePickup.prefab`       |
| Scenes               | `PascalCase`                     | `Main.unity`, `Sandbox_Youssef.unity`       |
| Sound Effects        | `sfx_snake_case`                 | `sfx_jump.wav`, `sfx_damage.wav`            |
| Music                | `mus_snake_case`                 | `mus_level1_theme.mp3`, `mus_game_over.mp3` |
| Sprites              | `spr_snake_case` or `PascalCase` | `spr_player_run.png`, `spr_grape.png`       |
| Physics Materials    | `PascalCase`                     | `BouncyPlatform.physicsMaterial2D`          |
| Animator Controllers | `PascalCase`                     | `PlayerAnimator.controller`                 |

---

## What Not to Put in `Assets/`

- Non-engine documents, university paperwork, and contribution logs belong in `docs/`.
- Temporary build outputs, exports, or raw design files (e.g., Photoshop `.psd` backups or notes) should be kept outside `Assets/` to avoid unnecessary Unity re-imports.

