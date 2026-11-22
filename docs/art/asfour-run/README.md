# Asfour run correction

Replaces the repeated foreground-leg half-cycle. One continuous 8-frame right-facing cycle, red heart shirt, navy trousers, no prop or VFX. Generated with the built-in image tool, using Agent Sprite Forge's NEAR/FAR pose guide, then a temporary orange foreground leg to inspect the whole stride. A color-only image edit restored navy denim.

## Playback and import

![Run](run-preview.gif)

![Near/far diagnostic](near-far-preview.gif)

The orange leg is the NEAR leg throughout the diagnostic. It moves ahead, under the hips, behind, then recovers ahead. The second half leads with the FAR leg. Runtime: 1024x128 RGBA, eight 128x128 cells, 12 FPS, PPU 64. Existing metadata and sprite IDs were preserved. The existing run clip already references all eight frames and loops.

## Checks

The full-size color-coded source passes the declared-color leg-alternation check in all four opposite-phase pairs, with zero unclear phases. Final torso drift is 0.56px against a 2px limit. Flight frames retain sole clearance above the contact baseline. Numeric measurements do not prove anatomy or game behavior. Unity playback was not checked.

### Warnings retained verbatim

- color-coded working source: `phase_coverage` WARN; value: `[["contact","narrow","narrow","flight"],["narrow","narrow","narrow","flight"]]`; threshold: `null`; files: [object Object]. half 1 has no wide-stride contact frame
- color-coded working source: `torso_drift` WARN; value: `9.86`; threshold: `2`; files: [object Object]. range of the torso x in game px; scale_frames --root-lock torso-x removes it
- color-coded working source: `row_baseline` WARN; value: `6.06`; threshold: `0.5`; files: [object Object]. ground line of each sheet row; scale_frames --row-baseline aligns them
- final runtime strip: `phase_coverage` WARN; value: `[["contact","narrow","narrow","flight"],["narrow","narrow","narrow","flight"]]`; threshold: `null`; files: [object Object]. half 1 has no wide-stride contact frame

The raw working source's row-baseline and torso-drift warnings were addressed when packing and registering the final strip. The remaining final phase-coverage warning labels the far-leg landing as narrow; the pose has the far foot forward and near heel behind/lifted. Review the preview in Unity before shipping. Full reports, including limitations and thresholds: [qa.json](qa.json).

## Generation contract

Approved civilian Asfour identity from Asfour_Idle.png. Eight poses guided by .agents/skills/generate2dsprite/references/animation-planning.md: near contact, near down, near passing, flight toward far contact, far contact, far down, far passing, flight toward near contact. Name limbs NEAR/FAR, keep NEAR drawn in front. Temporary NEAR leg bright orange and FAR leg dark navy, arms bare skin. Require NEAR foot right of pelvis in frame 0, under pelvis in frame 1, left of pelvis in frames 2-5, then recovering to the right in frames 6-7. Preserve character, scale and root; transparent background, no props, floor, labels or guide lines.

Recolor edit: change only the orange trouser leg to slightly lighter navy denim; preserve all silhouettes, joint positions and occlusion, especially the near leg bent backward in frame 4. One shared source scale and row contact level; torso registered with integer x offsets after measurement. No per-pose height normalization.

Skill sources and project routing: [project skills](../../../.agents/README.md) and [AGENTS.md](../../../AGENTS.md). Video generation and Unity preview were not available in this run.
