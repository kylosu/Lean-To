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
