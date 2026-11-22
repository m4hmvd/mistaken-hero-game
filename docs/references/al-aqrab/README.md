# Al-Aqrab (The Scorpion) — sprite pack

The photo-reference version of Al-Aqrab: bald, clean-shaven, black long blazer and collared shirt, silver chain, scorpion neck tattoo, black trousers and polished shoes. The photos take precedence over the written brief's alternative hair, goatee and trench-coat description.

## Included

| Animation | Frames | Suggested FPS | Loop |
|---|---:|---:|---|
| Idle | 6 | 10 | Yes |
| Walk / run | 8 | 12 | Yes |
| Jump / fall | 6 | 10 | No |
| Power punch | 6 | 14 | No |
| Hurt / knockout | 5 | 10 | No |

31 individual transparent PNGs in frames/, plus five horizontal sheets in sheets/. Every frame uses a 128 × 128 cell, facing right. All five source sheets use the same export scale so the character does not change size between states.

## Unity import

1. Texture Type: Sprite (2D and UI).
2. Sprite Mode: Multiple for sheets, Single for individual frames.
3. Pixels Per Unit: 64.
4. Filter Mode: Point; Compression: None; mipmaps: off; Wrap: Clamp.
5. Mesh Type: Full Rect.
6. Slice sheets with Grid By Cell Size: 128 × 128; offset and padding: 0.
7. Pivot: Bottom (0.5, 0). Grounded soles are near pixel row 123.

The canvas contains four transparent pixels around every frame. Mirror the renderer for left-facing movement.

## Animation timing

- Idle and movement loop.
- Jump: 01 crouch, 02 takeoff, 03 apex, 04 descent, 05 landing, 06 recover. Drive airborne phases from your movement state.
- Punch: 01 guard, 02 windup, 03 strike, 04 follow-through, 05 retract, 06 recover. Suggested melee-hit window is frames 03–04; apply damage once per target per swing.
- Hurt: use frames 01–02 for a short hit reaction.
- Knockout: continue through frames 03–05; hold the final pose after defeat.

animations.json records frame counts, timing, pivots and phase indices. These are art assets and setup guidance; Unity combat logic and animation controllers are not included.

## Preview

Extract the whole ZIP and open preview.html in a browser. Each animation has play/pause, restart and loop controls; playback speed can be changed globally. The preview uses local files and requires no network access.

The exported sheets were visually inspected. Browser interaction was not checked in this session.

## Generation

Created with the built-in image generator using the supplied photos and existing game art as references. Full prompts are in generation-notes.txt; original generated sheets are preserved in sources/.

Export uses a common 0.225 nearest-neighbour scale with binary alpha and individual placement into equal cells. The compact side-lying knockout pose preserves his scale while fitting inside the cell.

