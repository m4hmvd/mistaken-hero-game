# Asfour civilian animation set

Recreated from the approved civilian reference: brown hair, red heart-pattern shirt, silver undershirt, dark navy trousers and white/blue shoes. All actions face right. The run trousers were recolored to match the other actions while retaining the verified near/far leg poses.

| Action | Frames | FPS | Playback | Preview | Transparent sheet |
|---|---:|---:|---|---|---|
| Idle | 6 | 10 | Loop | [GIF](idle-preview.gif) | [PNG](idle-strip.png) |
| Run | 8 | 12 | Loop | [GIF](run-preview.gif) | [PNG](run-strip.png) |
| Jump / fall | 6 | 10 | Once | [GIF](jump-preview.gif) | [PNG](jump-strip.png) |
| Power punch | 6 | 14 | Once | [GIF](attack-preview.gif) | [PNG](attack-strip.png) |
| Hurt / knockout | 5 | 10 | Once | [GIF](hurt-preview.gif) | [PNG](hurt-strip.png) |

Jump and hurt use 10 FPS because their requested frame counts did not specify timing. GIFs repeat for review and round timings to their supported intervals; Unity clips and the packaged WebP timelines carry the action timing. Attack includes a purple impact effect on the extended punch.

## Assets and import

Runtime sheets: `Assets/Characters/Asfour/Sprites/Asfour_{Idle,Run,Jump,Attack,Hurt}.png`. Each strip uses equal 128 x 128 cells, 64 PPU, point filtering, uncompressed RGBA and bottom-center pivots. Contact ground is four pixels above the canvas bottom. Flight retains its clearance. Existing texture GUIDs and sprite IDs were preserved.

Prepared clips: `Assets/Characters/Asfour/Animations/{idle,run,jump,attack,hurt}.anim`. The existing controller now contains all five states with Idle as default. Gameplay transitions are not configured in this asset set.

The editor utility at `Assets/Characters/Asfour/Editor/AsfourAnimationSetImporter.cs` can import and sample all 31 poses from **Tools > Einab Man > Import Asfour Animation Set**. It compiled successfully against the installed Unity 2021.3 assemblies. Unity import and playback could not run: the installed editor exited because it has no active license. Texture metadata and clip files are prepared, pending Unity import.

## Review and limitations

- [All 31 poses](clips/contact-sheet.png), [packaged frames and timelines](clips/animation-clips.json), [numeric QA](qa.json).
- Final run leg alternation passed using declared near/far navy colors: near, near, far, far, far, far, near, near. Opposite half-cycle poses have opposite leads.
- Torso drift measured 0.51 px for Idle and 1.05 px for Run, below the 2 px threshold. No action has opaque pixels touching a cell edge.
- Remaining heuristic warnings: Idle has similar breathing poses (frames 1/2 and 4/5; silhouette overlap threshold 0.95) and a seam score of 2.7 against threshold 1.5. Run phase coverage labels several support/passing poses as narrow rather than contact. These remain review flags; they are not an all-clear for motion quality.
- Sprite-gen's separate automatic stride analysis did not verify stride. The explicit near/far palette check supplies the leg-order evidence above. Export previews do not establish Unity playback.

## Generation route

Artwork used the built-in image generation tool. No video provider was connected. Sprite Pipeline, Sprite Gen and Agent Sprite Forge helpers supplied pose planning, slicing, alpha cleanup, registration, motion checks and preview packaging. H3/video guidance informed limb and root checks; no H3 or other video generation is claimed. Ponytail ultra guided the integration work.

[Saved prompts](prompts.json) record the generation and palette correction. A constant scale per action preserves anatomical scale through crouching, flight and falling; poses were not individually stretched to fill their cells.
