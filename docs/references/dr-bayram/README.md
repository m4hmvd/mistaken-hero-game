# Dr. Bayram — complete pixel sprite set

Based on the supplied character references: long unruly brown hair, round glasses, short beard, light-blue lab coat, green T-shirt, navy jeans, brown shoes, white gloves and a cyan-capped purple formula bottle. Facing right, matching the existing game sprite format.

| Animation | Frames | Sheet dimensions | Suggested FPS | Loop |
|---|---:|---|---:|---|
| Idle | 6 | 768 × 128 | 10 | Yes |
| Walk / run | 8 | 1024 × 128 | 12 | Yes |
| Jump / fall | 6 | 768 × 128 | 10 for preview | No |
| Formula-bottle throw | 6 | 768 × 128 | 14 | No |
| Hurt / knockout | 5 | 640 × 128 | 10 | No |

Every sheet has one horizontal row, read left to right, with identical 128 × 128 cells. All 31 frames are included separately in frames.

A standalone bottle projectile is included in props/dr-bayram-formula-projectile.png. Its canvas is 32 × 32; the visible bottle is approximately 18 pixels high.

## Preview

Extract the complete ZIP and open preview.html in a browser. Keep the sheets and props folders beside the preview file. Use the play, restart, loop and speed controls to inspect each action. The checkerboard and ground guide are preview-only.

## Unity import — character sheets

1. Copy the sheets PNGs into Assets.
2. Texture Type: Sprite (2D and UI).
3. Sprite Mode: Multiple.
4. Pixels Per Unit: 64.
5. Mesh Type: Full Rect; Extrude Edges: 1.
6. Filter Mode: Point (no filter); Compression: None.
7. Disable mipmaps; Wrap Mode: Clamp.
8. Sprite Editor > Slice > Grid By Cell Size: 128 × 128, zero offset and padding, Pivot Bottom (0.5, 0).
9. Apply and arrange frames in numeric order in Animation Clips. Enable Loop Time for idle and walk/run.

Alternatively, slice by cell count: one row and 6, 8, 6, 6 or 5 columns respectively.

The character silhouettes use transparent margins of at least four pixels. Grounded contact is aligned near row 123, leaving four transparent pixels below. At 64 PPU a frame cell is two Unity units tall. Use a stable physics collider across animation states.

## Unity import — projectile

Import props/dr-bayram-formula-projectile.png as Sprite (2D and UI), Sprite Mode Single, PPU 64, Pivot Center, Point filter and no compression. It does not need slicing.

## Action timing

- Walk/run: an in-place stride; the game's movement code controls world travel.
- Jump/fall: 01 crouch, 02 takeoff, 03 apex, 04 descent, 05 landing, 06 recovery. Select the phases from grounded state and vertical velocity in gameplay.
- Bottle throw: 01 ready holding bottle, 02 windup holding bottle, 03 release with open empty hand, 04 empty-hand follow-through, 05 reload from coat pocket, 06 ready with bottle.
- Spawn the separate projectile at the throwing hand using an Animation Event on frame 03. The projectile's flight and collision belong to its own game object; it is not painted into the character sheet.
- Hurt/knockout: 01 recoil, 02 stumble, 03 fall, 04 near ground, 05 defeat. The first two frames can serve as a short hurt response. Hold frame 05 for knockout.

animations.json records counts, frame rates, phase indices and the projectile release frame. It is a reference manifest for integration.

## Source and method

Artwork was created using the built-in image generator from the supplied face/costume photographs and the game's existing pixel-art style. Other actions use the generated idle as their design reference.

Original generated canvases are included in sources. Final exports use uniform nearest-neighbour sampling within each action, fixed-size cells, foot alignment and crisp binary alpha. Source contact-sheet arrangements differ from the final horizontal strips. Generation prompts are included in generation-notes.txt.

The final PNGs were visually inspected and checked for frame counts, dimensions and transparent margins. They have not been imported or played inside Unity.

