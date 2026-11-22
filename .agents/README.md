# Project skills

These project-local skills are routed by `../AGENTS.md`. Ponytail uses ultra mode by default for project work; image requests also load the relevant art skills and briefs. Read only the workflows appropriate to the task. New skills are discoverable on the next agent turn.

| Source | Installed skills |
|---|---|
| [DietrichGebert/ponytail](https://github.com/DietrichGebert/ponytail) | `ponytail` (project default: **ultra**) |
| [OpenAI game-studio](https://github.com/openai/plugins/tree/main/plugins/game-studio) | `sprite-pipeline` |
| [aldegad/sprite-gen](https://github.com/aldegad/sprite-gen) | `sprite-gen` (includes its Python source, scripts, documentation and license) |
| [gary149/h3-game-sprites](https://github.com/gary149/h3-game-sprites) | `h3-game-sprites` |
| [0x0funky/agent-sprite-forge](https://github.com/0x0funky/agent-sprite-forge) | `generate2dsprite`, `generate2dmedia`, `video2dsprite`, `generate2dmap`, `codeart2d` |

## Supporting files

The OpenAI skill references `../../scripts/` and `../../references/`; its three helpers are in `scripts/` and its detailed workflow is in `references/sprite-pipeline.md`. Upstream licenses are in `licenses/` or the corresponding skill folder. `skill-sources.json` records source repositories and hashes. Original upstream skill instructions are preserved.

## Runtime capabilities

Installing these files does not configure a media service, API credentials or a Python environment. The built-in image generator remains the default artwork route. Use the bundled workspace Python runtime rather than the Windows Store alias when necessary.

Video generation requires an available video tool or an explicitly authorized provider. H3 also references a separate `h3-video` skill not bundled in its repository; do not assume it is installed. Video processing requires ffmpeg/ffprobe, and some sprite-gen features require img2webp or RIFE. Check the selected workflow's dependencies before use. Image-to-video is unavailable in the current session; still-image, pose planning, frame packaging and PNG analysis remain usable.

## Art briefs

Character requests load `../docs/art-prompt.md`; environment requests load `../docs/environment-prompt.md` (both paths relative to this folder). Mixed work loads both. Preserve choices already established by the user, including civilian versus transformed Asfour.
