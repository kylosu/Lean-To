# 08: Release readiness

Type: build
Status: ready-for-agent
Blocked by: 06, 07
Recommended model: sonnet

## What to build

From the [spec](../spec.md), sections "Translation", "Workshop images" and "Release checklist":

- Simplified Chinese and Russian translations, through the `rimworld-translate` skill.
- README and CHANGELOG from the Templates.
- About.xml description checked against the finished behaviour and run through `unslop`.
- Workshop preview image and description, following the Templates workshop page guide.
- The full harness run for this mod.

## Done when

- `rwtranslate.py status` shows zero untranslated and zero outdated strings for both languages, and `check` passes.
- README, CHANGELOG, About.xml and the Workshop copy pass the copy lint.
- The preview image is approved by the author.
- The full harness run passes, including `release-check`.
- Publishing is left to the author.

## Comments

Text parts done 2026-12-08 (no game launches).
- Done: Simplified Chinese and Russian translations (`rwt status` 0 untranslated, 0 outdated for both; `check` passes; glossary in `translation/glossary.md`). README.md, CHANGELOG.md (0.1.0), About.xml description and `steam-description.md`, all through `unslop`; copy lint passes. Copy says only that the mod is safe to add to an existing game, and makes no clean-removal claim (ticket 09). Compatibility claims limited to Big Bed Buff and VFE Classical. Workshop page and README have no GitHub badge because the repo has no confirmed remote URL; add it when the repo is published.
- Left: gallery (author), the full harness run including `release-check`, re-check translations and copy if ticket 09 changes any text, add Soft Warm Beds and Camping Tent to compatibility only after they are tested, and publishing (author).
- 2026-12-08: the Workshop preview (`About/Preview.png`) is a candidate awaiting the author's approval. It is the matched before/after of a sleeper on snow at dusk, without and under a lean-to, from the `leanto-showcase` batch (run 20261208-070047-leanto-showcase-s1-6caa6eb6; raw captures in `work/showcase/`, with a wide-lean-to pair and a bedroll pair for the gallery). Rebuild with `tools/workshop-preview.py`.
- 2026-12-08: the preview was restyled after Better Looking Overlays' preview, at the author's request: the before and after captures as die-cut stickers on a night-blue sunburst, an arrow between them, and the title with the subtitle "Sleep inside, outside". The roof now fills the footprint. Approved by the author on 2026-12-08 ("Approve preview"), SHA-256 `317F4BDB29B9B822`.
- 2026-12-08: at the author's request the preview now shows the `leanto-campfire` scene (a forest camp at night: lit campfire, a sleeper under a lean-to either side, a muffalo asleep above), as one sticker on the sunburst with the title and subtitle. Then, at the author's request, the scene fills the frame with no sunburst, the camp framed high above the title. Awaiting approval. The scene's still, a 4-second GIF and the raw recording are in ignored `work/campfire/`.
- 2026-12-08: an animated Workshop preview, `docs/images/workshop/preview.gif`, built by `tools/workshop-preview-gif.py` from a `leanto-campfire --record` clip: the PNG preview with only the flame moving, looping seamlessly in under a second. RimWorld's mod list reads only `About/Preview.png`, and the in-game uploader sends that PNG, so the GIF has to go up as the Workshop preview file through SteamCMD or `steam-workshop-utils`. Awaiting approval.
- 2026-12-08: the author kept the still: `About/Preview.png` (the full-frame campfire scene, SHA-256 `DD1D5032B30E074A`) is the approved preview ("nah lets just use the preview we had"). The animated GIF was dropped and removed, so the in-game uploader's PNG is the Workshop preview.
- 2026-12-08: full harness run passes, with the installed mod matching the working tree (approved preview included).
  - run-all on each batch's own mod set: 20261208-083002-run-all-s1-37fa8d03, 29 pass, 0 fail, 0 skip.
  - run-all with Big Bed Buff (20261208-083056-run-all-s1-2eb13e04) and VFE Classical (20261208-083147-run-all-s1-7a9b4979): 28 pass, 0 fail each. The one skip is the gene case, which needs Biotech and is moved off its own set by `--mods`; it passes in the per-batch run above.
  - perf: 20261208-082912-leanto-perf-s1-f7a8e6a0, PASS.
  - `release-check`: all 6 checks pass (no test runner in the install, patch roots and preview size, four perf budgets).
  - Each run logged one error, none naming LeanTo: the runner's deliberate diagnostic error.
  - The placement test's area search now stays out of the game's no-build map edge (commit b6aacf7); before that it skipped on crowded maps.
  - Left: gallery and publishing (author); Soft Warm Beds and Camping Tent stay off the compatibility list until tested (ticket 07).
- 2026-12-08: at the author's request the lean-to now insulates against heat too: +5°C on the maximum comfortable temperature while asleep under cover, and "Slept in the heat" removed within 5°C of the vanilla heat threshold. Copy, spec, translations (re-recorded) and the inspect line say "cold and heat". The heat breakdown line reads "+5°C" (the game's offset format drops the sign).
- 2026-12-08: compatibility run with the author's full mod list (1,577 mods, `--mods full`), on the heat build: placement 20261208-094247-leanto-placement-s1-b156372a 10/10, warmth 20261208-093114-leanto-warmth-s1-8b600a95 6/6, and earlier on the cold-only build sleep, warmth-genes, saves and perf all passed (20261208-0854-0859 runs). Logged errors were all other mods' (VQE The Generator, Mort's Ideologies, Gravship Fleet, Vehicle Framework), none naming LeanTo. The first failures were test setup, not the mod: Work Roles answers work priorities and job choice from its roles, the modpack's wooden bed also costs 40 cloth, and generated pawns differ in base comfort. The tests now handle each and disclose it.
  - The shared `new-game` batch can't pass Worldbuilder's world page, so full-list runs name Lean-To's batches instead of `run-all`.
  - Release run on the heat build: run-all 20261208-094619-run-all-s1-223594c6 30/30, perf 20261208-094710-perf-s1-bffee533 PASS, `release-check` 6/6.
- 2026-12-08: the Workshop preview was redone at the author's request. `About/Preview.png` (SHA-256 `FA76284A1239B2E0`) is the campfire camp under snow with the brush and wide log lean-tos. `docs/images/workshop/preview.gif` (`9F10334B78042517`, 919,960 bytes) loops the camp between snow and clear ground with the flame moving. Both are approved ("Snowy still"). Rebuild with `python tools/leanto_test.py run leanto-campfire --seed 1`, then `tools/workshop-preview.py` and `tools/workshop-preview-gif.py <captures>`. RimWorld's mod list and the in-game uploader use only the PNG, so the GIF goes up as the Workshop preview through SteamCMD or `steam-workshop-utils`.
