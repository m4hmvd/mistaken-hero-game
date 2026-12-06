# Level 4 — what actually broke (25 Nov)

## Symptom
Press Play in Level04: the character is on screen at spawn, then instantly
falls out of view. A/D does nothing. Looks like "movement is broken".

## Cause (measured, not guessed)
1. **No ground colliders.** Level01's tilemaps carry
   `TilemapCollider2D` + `CompositeCollider2D` + static `Rigidbody2D`.
   Levels 02-07 shipped with **none of them**. The player free-falls:
   dump at frame 231 showed `pos.y = -2582`, `vel.y = -224`.
2. **Falling knocks the player out.** `PlayerHealth` sets
   `IsKnockedOut`, and `PlayerController.Update` returns early on that
   flag — so A/D is ignored. That is the "can't walk" part.
3. **Never grounded.** Ground tilemaps sat on layer 0 while
   `PlayerController.whatIsGround` is the Ground layer (mask 8 =
   layer 3). `groundCheck` was also at y = -0.75, far below the feet,
   deep inside the composite outline (no edge to hit). So jumping
   could never fire either.

## Fix applied
- `tools/add_tilemap_colliders.py`: adds TilemapCollider2D (used by
  composite) + CompositeCollider2D + static Rigidbody2D to every
  tilemap, and moves them to the Ground layer. Same recipe as Level 1.
- `EINB` collider matched to the real prefab: size (0.9024, 1.5562),
  offset (0.2173, 0.8132). `groundCheck` moved to (0.25, 0.076) — the
  feet, exactly like EinabMan.prefab.
- `EINB` tagged `Player` so checkpoint / pickup / hazard triggers fire
  (`CompareTag("Player")`), matching the scripts already in the repo.

## Verified
`Assets/Editor/AutoPilot.cs` drives play mode from `Temp/autopilot.cmd`
and writes `Temp/autopilot.out` (no mouse, no focus stealing):

    play requested
    player=ok name=EINB active=True pos=(12.840, -13.020) vel=(0.000, 0.000)
             body=Dynamic grounded=True playing=True

Before: `pos.y = -2582`, `grounded` nonexistent.
After: rests on the floor, `grounded=True`, camera renders the warehouse.

Still to confirm by hand: press Play, click the **Game view**, then A/D
and Space. Synthetic background keys do not reach Unity (it reads the
focused view), so this last step needs a real key press.
