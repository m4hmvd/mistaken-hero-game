# Officer Taysir — complete pixel sprite set

White police uniform, facing right. Includes the approved idle and four new actions.

| Animation | Frames | Sheet size | Suggested FPS | Loop |
|---|---:|---|---:|---|
| Idle | 6 | 768 × 128 | 10 | Yes |
| Walk / run | 8 | 1024 × 128 | 12 | Yes |
| Jump / fall | 6 | 768 × 128 | 10 for preview | No |
| Punch | 6 | 768 × 128 | 14 | No |
| Hurt / knockout | 5 | 640 × 128 | 10 | No |

All sheets contain one horizontal row. Every cell is 128 × 128 pixels, ordered left to right. There are 31 individual frames in the frames folder.

## Preview

Extract the whole ZIP, then open preview.html in a browser. It loads the PNGs from the sheets folder. Each animation has play, restart and loop controls. The checkerboard and floor guide belong to the preview only.

## Unity import

1. Copy the PNGs in sheets into your Unity Assets folder.
2. Texture Type: Sprite (2D and UI).
3. Sprite Mode: Multiple.
4. Pixels Per Unit: 64.
5. Mesh Type: Full Rect; Extrude Edges: 1.
6. Filter Mode: Point (no filter).
7. Compression: None; Generate Mip Maps: off; Wrap Mode: Clamp.
8. Sprite Editor: Slice > Grid By Cell Size > 128 × 128; zero offset and padding; Pivot Bottom (0.5, 0).
9. Apply, then place frames in numeric order in Animation Clips. Enable Loop Time only for idle and walk/run.

The same result can be sliced by cell count: one row and 6 / 8 / 6 / 6 / 5 columns respectively.

Grounded silhouettes use a shared sole baseline near row 123 with four transparent pixels below. At 64 PPU a cell is two Unity units tall; the standing character is approximately 1.75 units tall. Use a stable physics collider rather than changing it to follow each sprite silhouette.

## Action timing

- Walk/run is an in-place cycle; move the player using your existing movement code.
- Jump/fall frames: 01 crouch, 02 takeoff, 03 apex, 04 descent, 05 landing, 06 recovery. In gameplay, choose these phases from vertical velocity and grounded state. The sprites do not include world movement.
- Punch frames: 01 ready, 02 windup, 03 strike, 04 follow-through, 05 retract, 06 recover. Frame 03 is the suggested start of the hit window.
- Hurt/knockout frames: 01 recoil, 02 stumble, 03 fall, 04 down, 05 knockout. Hold the final frame for defeat; use the first two frames for a short hurt response.

animations.json records frame counts, rates and suggested phase indices. It is a reference manifest, not a Unity Animator controller.

## Source and method

The artwork was generated using the built-in image generator, preserving the approved character reference. The new actions were exported with uniform nearest-neighbour sampling into fixed-size cells and crisp binary alpha. Generated source images and prompts are included for later revisions. The existing idle files are included unchanged.

The final PNGs were visually inspected and their dimensions and transparency checked. This set has not been imported or played inside Unity.

