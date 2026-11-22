# Tamer El-Gayar — complete pixel sprite set

The green-tank-top Tamer design with his giant purple eggplant club, facing right.

| Animation | Frames | Sheet dimensions | FPS | Loop |
|---|---:|---|---:|---|
| Idle | 6 | 768 × 128 | 10 | Yes |
| Walk / run | 8 | 1024 × 128 | 12 | Yes |
| Jump / fall | 6 | 768 × 128 | 10 for preview | No |
| Eggplant attack | 6 | 768 × 128 | 14 | No |
| Hurt / knockout | 5 | 640 × 128 | 10 | No |

Every final sheet has ONE horizontal row, in chronological order from left to right. Cells are 128 × 128 pixels. All 31 frames are also included as individual PNGs.

## Preview

Extract the whole ZIP, then open preview.html in a browser. It reads the PNGs from sheets. Use the play, restart, loop and speed controls to inspect each action. The checkerboard and ground guide are part of the preview only.

## Unity import

1. Copy the sheets PNGs into your Unity Assets folder.
2. Texture Type: Sprite (2D and UI).
3. Sprite Mode: Multiple.
4. Pixels Per Unit: 64.
5. Mesh Type: Full Rect; Extrude Edges: 1.
6. Filter Mode: Point (no filter); Compression: None.
7. Disable mipmaps; set Wrap Mode: Clamp.
8. Sprite Editor > Slice > Grid By Cell Size: 128 × 128, zero offset and padding, Pivot Bottom (0.5, 0).
9. Apply, then add frames to Animation Clips in numeric order. Enable Loop Time for idle and walk/run.

Alternatively, slice by cell count using one row and the number of columns listed in the frame-count column above. Every final frame has at least four transparent pixels of margin. Ground contact is aligned near pixel row 123. At 64 PPU, each frame cell is two Unity units tall.

Keep your physics collider stable across animation states. Movement, jump height and knockback should be controlled by your game's movement code. The eggplant is included in the character sprites.

## Action phases

- Walk/run: an in-place stride cycle with the eggplant carried in both hands.
- Jump/fall: 01 crouch, 02 takeoff, 03 apex, 04 descent, 05 landing, 06 recovery. In gameplay, choose the phases from grounded state and vertical velocity rather than playing the whole sequence continuously.
- Eggplant attack: 01 ready, 02 windup, 03 downward strike, 04 low follow-through, 05 recovery, 06 ready. Frames 03–04 are the suggested active hit window.
- Hurt/knockout: 01 recoil, 02 stumble, 03 backward fall, 04 near ground, 05 ground defeat. The first two frames can serve as a short hurt response. Hold the last frame for knockout.

animations.json records the frame counts, rates and suggested phase indices. It is a reference manifest, not a Unity Animator controller.

## Source and method

Artwork was created with the built-in image generator, using the approved Tamer idle as the design reference. Final sheets were exported with uniform nearest-neighbour sampling within each action, fixed-size cells, grounded foot alignment and crisp binary alpha. Original generated canvases are in sources. Their source layout can differ from the final horizontal export.

Generation prompts and revision prompts are included in generation-notes.txt. The prior idle and its original generation notes are included as well.

The final PNGs were visually inspected and checked for dimensions, frame count and transparent margins. They have not been imported or played in Unity.

