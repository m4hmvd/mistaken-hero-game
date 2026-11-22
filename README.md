# The Mistaken Hero: Einab Man

A 2D pixel-art action-adventure comedy platformer inspired by *El Ragel El Einab*, developed for university project Group 8 (Marking TA: Shado).

---

## Development Environment & Engine Version

> [!IMPORTANT]
> Required Unity Editor Version: `2021.3.10f1` (LTS)  
> Every team member must install and use this exact version through Unity Hub. Using different Unity versions will lead to corrupted scene files, mismatched package manifests, and merge conflicts.

- Unity Version: `2021.3.10f1`
- Render Pipeline / Template: 2D
- Target Platform: PC / Standalone
- Version Control: Git + Git LFS

---

## Team & Work Directory

Each team member documents what they build and work on inside [`docs/contributors/`](docs/contributors/).

| Member          | Student ID | Contribution Log                                     |
| :-------------- | :--------- | :--------------------------------------------------- |
| Youssef Adel    | 258270     | [View Log](docs/contributors/youssef258270.md)       |
| Yousef Mohiey   | 248679     | [View Log](docs/contributors/yousefmohiey248679.md)  |
| Mahmoud Mostafa | 257678     | [View Log](docs/contributors/mahmoud257678.md)       |
| Youssef Hassan  | 250498     | [View Log](docs/contributors/youssefhassan250498.md) |
| Ziad Ayman      | 258948     | [View Log](docs/contributors/ziad258948.md)          |
| Ali             | 231389     | [View Log](docs/contributors/ali231389.md)           |
| Ali Elhossany   | 240862     | [View Log](docs/contributors/alielhossany240862.md)  |

To log your progress: open your dedicated file in [`docs/contributors/`](docs/contributors/) and record your completed work under the relevant category.

---

## Project Architecture

All game assets live under `Assets/` following Unity 2D conventions.
- For folder rules and asset naming, see [File Structure Guide](docs/file-structure.md).
- For character sprite sheet generation prompts, see [Character Art Prompt System](docs/art-prompt.md).
- For tilesets, parallax backgrounds, and props prompts, see [Environment Art Prompt System](docs/environment-prompt.md).

```text
Assets/
├── Audio/            # Audio files (Music and SFX)
├── Characters/       # All characters organized by folder (Sprites & Animations)
│   ├── Asfour/
│   ├── FaresElAsab/
│   └── ...
├── Environment/      # Tilesets, parallax backgrounds, and props
├── Items/            # Collectibles (grapes, power-ups) and item prefabs
├── Materials/        # 2D physics materials and shaders
├── Prefabs/          # Global reusable game objects and templates
├── Reference/        # Visual reference media
├── Scenes/           # Unity scene files (.unity)
├── Scripts/          # C# source code (Player, Enemies, UI, Core)
└── UI/               # Typography, HUD, and menu widgets
```

---

## Workflow Rules

### 1. Unity Scenes Rule
> [!WARNING]
> Do not have two people edit the same `.unity` scene file at the same time. Git cannot cleanly merge Unity scene YAML files.  
> - Build features as Prefabs in `Assets/Prefabs/`.  
> - Test in individual sandbox scenes (`Scenes/Sandbox_YourName.unity`), then instantiate prefabs into the main scene.

### 2. Git Routine
Before starting work:
```bash
git checkout main
git pull origin main
git checkout -b feature/your-feature-name
```

When work is ready:
```bash
git add .
git commit -m "Add: Grape pickup collectible prefab and scoring script"
git push -u origin feature/your-feature-name
```
Then create a Pull Request on GitHub.

### 3. Git LFS Notice
Large binary files (sprites, audio, models) are tracked by Git LFS. Ensure Git LFS is installed before pushing.
