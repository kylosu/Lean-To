# 16: 0.2.0 release readiness

Type: build
Status: ready-for-agent
Blocked by: 11, 12, 13, 14, 15
Recommended model: sonnet

## What to build

From the [spec](../spec.md), sections "Variants and snow", "Translation" and "Release checklist":

- Simplified Chinese and Russian for the new defs' labels and descriptions and any new keys, through the `rimworld-translate` skill.
- CHANGELOG 0.2.0, and README, About.xml and `steam-description.md` updated for the three tiers and the snow overlay, through `unslop`.
- Gallery images for the tiers and snow, if the author wants them. The approved preview stays unless the author asks otherwise.
- The full harness run, `perf` and `release-check`.

## Done when

- `rwtranslate.py status` shows zero untranslated and zero outdated strings for both languages, and `check` passes.
- The copy passes the copy lint and names each tier's insulation correctly.
- The full harness run, perf and `release-check` pass.
- Publishing is left to the author.

## Comments
