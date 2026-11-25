# Level 4 (Scorpion Warehouse) — Build Plan

Branch: `youssef/level-4`. Code rule: new/changed code follows labs only
(`mistaken-hero-game-refs/Labs/LAB-CODE.md`). Working architecture stays:
namespaces, `PlayerHealth` checkpoint API, `EnemyHealth` events.

## What Level 4 contains (from Level04.unity, 46 objects)

Warehouse: Ground, 6× Henchman, alaqrb (boss), 2× Checkpoint Beacon,
3× Freight Gate Closed, 2× Gate Lever Ready, crates, pads, catwalk,
warehouse interior art. One direct script ref: ParallaxLayer.

## Reuse inventory (do NOT rebuild)

| Prebuilt | Reuse for |
|---|---|
| `EinabMan.prefab` | player (already labs-like controller) |
| `Level 4 Scorpion Warehouse.prefab` (tileset) | level art |
| `Gate.cs` (MoveTowards slide + sprite swap = Lab 5 BrickBreak pattern) | all 3 freight gates, alaqrb crate |
| `Checkpoint.cs` + `PlayerHealth.SetCheckpoint/RespawnAtCheckpoint` | both beacons (Lab 5 checkpoint pattern, no manager needed) |
| `DeadlyDrop.cs` / `FallZone.cs` | pits / hazard zones |
| `EnemyHealth.cs` (`gateToOpen` opens gate on death) | alaqrb → crate/gate |
| `DialogueTrigger.cs` (already labs-style: trigger + tag + used flag) | guard activation, intro talk |
| `GuardLogic.cs` | henchman behavior (keep, simplify later) |
| `GrapePickup.cs` | pickups (coin pattern Lab 7) |
| `Einab HUD.prefab` | HUD (currently only in Level07 — needs adding) |

## Problems found (evidence, not guesses)

1. **Gate levers unwired.** Nothing calls `Gate.Open()` for levers —
   only `EnemyHealth.Die`, `Level1Manager`, `RooftopRelayPuzzle` call it.
2. **`GuardLogic.StartFight()` never called.** `isActive=false` means
   guards stand still until something activates them.
3. **No support objects in scene.** No DialogueManager, AudioManager,
   HUD, or LevelManager objects in Level04.
4. **Banned-pattern scripts in use:** `ParallaxLayer` (only direct scene
   script ref), `EnemyHealth` events, `GuardLogic` Gizmos/ClosestPoint.
   They work — rewrite only if they break or the course requires it.

## Tasks, one by one

### 1. Checkpoints (beacons)
- Reuse: `Checkpoint.cs` on both beacons (triggered CircleCollider2D),
  `PlayerHealth` API. Lab 5 pattern.
- Verify in Unity: run through beacon 1 → fall in a pit →
  respawn at beacon 1, not level start. Then beacon 2 same.

### 2. Gate levers (NEW small script, labs-style)
- New `Lever.cs`: `public Gate gate; bool used;`
  `OnTriggerEnter2D` + `CompareTag("Player")` → `gate.Open()`,
  once. Same shape as `DialogueTrigger` (proven in repo).
- Wire in Inspector: drag each Freight Gate into its lever's slot.
- Verify: touch lever → gate slides (MoveTowards) or swaps sprite,
  collider off, player passes. Both levers.

### 3. Kill-alaqrb → reward
- Reuse: alaqrb already has `EnemyHealth`; set its `gateToOpen`
  to the crate/gate in Inspector. Zero new code (Lab 6 pattern).
- Verify: kill alaqrb → crate/gate opens. Check player bullets
  damage it (`TakeDamage` path, Lab 9).

### 4. Henchman activation
- Reuse: `DialogueTrigger` or a proximity trigger calling
  `GuardLogic.StartFight()` (Lab 9 NPC-trigger pattern).
- Verify: before trigger guards idle; after trigger they chase
  within `chaseRange`, attack within `attackRange`.

### 5. Henchman labs-cleanup (optional, needs your call)
- Keep behavior identical. Candidates: drop Gizmos (editor-only),
  replace `ClosestPoint` range check with plain x-distance
  (Lab 6 WalkingEnemy style). Only if course demands it.

### 6. Camera + background
- Reuse: `CameraFollow` (Lab 4 pattern, needs Target + min/max
  set for this level). `ParallaxLayer` works but is NOT labs —
  decision needed: keep visuals or rebuild as static Lab 1
  sorting layers. Default: keep, flag in PR.

### 7. HUD + audio in scene
- Reuse: add `Einab HUD.prefab` instance, `AudioManager` object
  (static + DontDestroyOnLoad, Lab 7), scene in Build Settings
  numbering (Lab 8). Verify: coins count, health bar shrinks,
  music plays, death → Game Over only when lives out.

## Order

1 → 2 → 3 → 4 → 7 → playtest → 5/6 only if needed.
Each task: apply → you playtest on PC → next. Nothing merges
to `main` without your test.

## GDD cross-check (Phase 2 campaign doc, read 25 Nov)

Route match: entry → E2 × 2 → switch → [CHECKPOINT] → boss → clue → exit.
Beacon 2 sits deep in the level (y=-27) = pre-arena checkpoint. Fits.

Gaps the GDD exposes for later tasks:
- E2s are slingshot ranged in the GDD; our Henchmen are melee chasers.
  Task 4 must decide: convert or approve melee. Boss Al-Aqrab spec:
  6 HP, 1-heart punch, 0.8s warn, 1.2s recovery (flowchart 5).
- Switch, document, and exit all need E-interaction. Check
  `PlayerAbilities` for an interact path before building Task 2.
- Zero cutscenes allowed in Level 4: boss intro + arena gate via
  trigger only. Checkpoint-saved objectives stay done on respawn.

## Non-goals

No rewrites of working scripts for style alone. No new packages,
no Input System, no pooling, no ScriptableObjects.
Anything outside labs gets flagged in the PR with its reason.
