# Fares — Hot Sauce Spray and Noodle Lasso (v2)

Updated art package for both requested abilities. It includes the existing movement states, an eight-frame noodle attack and separate effect sprites that can move, stretch and expire independently in Unity.

## Contents

| Character sheet | Frames | Cell size | Suggested FPS |
|---|---:|---|---:|
| Idle | 6 | 128 × 128 | 10 |
| Walk / run | 8 | 128 × 128 | 12 |
| Jump / fall | 6 | 128 × 128 | 10 for preview |
| Hot Sauce Spray | 6 | 128 × 128 | 14 |
| Noodle Lasso | 8 | 128 × 128 | 12 |
| Hurt / knockout | 5 | 128 × 128 | 10 |

There are 39 character frames, all available as individual PNGs. Each sheet has one horizontal row.

| Effect | Frames | Cell / texture size |
|---|---:|---|
| Hot-sauce liquid jet | 4 | 64 × 32 |
| Temporary sauce puddle | 6 | 64 × 32 |
| Noodle loop: open, tighten, grip | 3 | 32 × 32 |
| Stretchable noodle strand | Single texture | 64 × 16 |

All 13 timed effect frames are included individually in effect-frames. Original generated canvases and prompts are included.

## Preview

Extract the whole ZIP and open preview.html in a browser.

- Play Hot Sauce Spray to see direct contact and a temporary puddle.
- Move Asfour with the position slider to step out of the hazard or move out of lasso range.
- Change the preview hazard lifetime to inspect its appear, linger and fade phases.
- Play Noodle Lasso to see cast, catch, tighten and pull. A missed lasso retracts.
- Pause to inspect a pose; Reset restores health and positions.
- sprite-preview.html shows every character/effect frame sequence separately.

The browser preview demonstrates the timing. Connect the listed events to your Unity damage, hazard and movement components. Preview damage numbers and lifetime are illustrative settings.

## Character import

Texture Type Sprite (2D and UI), Sprite Mode Multiple, PPU 64, Mesh Full Rect, Extrude Edges 1, Filter Point, Compression None, mipmaps off, Wrap Clamp.

Slice with Grid By Cell Size 128 × 128, zero offset/padding, Pivot Bottom (0.5, 0). All character frames have four transparent pixels of margin and grounded soles near row 123. Enable looping for idle and walk/run; use event-driven phase holds for the abilities.

## Hot Sauce Spray

The existing bottle-aim animation is reused for the sauce-spray action. The separate liquid jet replaces the earlier flaming-chili visual.

1. Play character frames 01–02 to aim.
2. Hold character frame 03 while emitting sauce. Loop effect jet frames 02–03 after its start frame.
3. Attach the jet to the bottle nozzle. attachments.json gives nozzle positions in each character cell. Jet pivot is (4/64, 0.5).
4. End emission when entering character frame 04; play the jet's final trailing frame and character frames 04–06.
5. On ground contact, spawn a separate hot-sauce-hazard object at that world position.
6. Puddle frames 01–02 appear; loop 03–04 for the configured lifetime; play 05–06 to fade away.
7. Use your health/damage system for Asfour contact with the jet and the active puddle. Stop the hazard trigger when fading begins; remove the effect after fading. Keep damage amount, tick interval and lifetime configurable.

Import jet and puddle sheets as Multiple sprites at PPU 64, Point, no compression. Slice 64 × 32. Jet pivot: Custom (0.0625, 0.5). Puddle pivot: Bottom.

## Noodle Lasso

The bottle is stowed during this state. Fares holds an opened noodle packet and grips a short noodle end. The long tether is separate so its reach can change.

1. Character frame 01 readies the noodles, 02 winds up, 03 casts.
2. Extend a noodle tip/whip hitbox toward Asfour while holding frame 04. If it misses, retract and recover.
3. On confirmed contact, attach the tip to Asfour's body/collider and enter frame 05.
4. Pull Asfour toward a safe standoff distance from Fares while playing/holding frames 06–07.
5. Update tether endpoints every frame so the noodle stays attached to the moving hand and target.
6. Release on frame 08 or on a break/miss/interruption, and restore the target's normal movement control.
7. Return to the normal idle state, where the bottle is equipped again.

Use effects/noodle-strand.png as the texture for a LineRenderer with Stretch texture mode. Import it as a Default texture, Point, Clamp, mipmaps off and no compression. Adjust line width so the visible noodle is a few screen pixels thick.

Import noodle-loop.png as a Multiple sprite sheet, slice 32 × 32, Custom pivot (0.125, 0.5). Frame 01 is open during cast, 02 tightens on contact, 03 holds the grab. Scale/position the loop around the target's torso to suit its collider.

## Attachment coordinates

attachments.json records the visible nozzle/noodle-end positions per frame. Coordinates start at each 128 × 128 cell's top-left. With PPU 64 and a bottom-center pivot:

- local X = (pixel X - 64) / 64
- local Y = (128 - pixel Y) / 64

Mirror local X when the character faces left. These artwork attachment points can be used as starting positions for animated child transforms.

## Sources and checks

New artwork was created with the built-in image generator using the existing Fares design. Final files use nearest-neighbour technical export, equal cells, shared scale within each sheet and crisp binary alpha. The original full pack remains available separately.

The character and effect images were visually inspected and checked for dimensions, frame count and transparent margins. The noodle texture intentionally reaches the left/right texture edges. The Asfour image in preview-only is a display copy of the existing character art for the browser demonstration.

Browser interaction checks could not be completed because the browser security policy blocked opening local files. The preview is included for local use after extraction. This package supplies art and integration guidance; Unity gameplay components are not included.

