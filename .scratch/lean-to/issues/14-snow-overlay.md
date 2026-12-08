# 14: Snow overlay

Type: build
Status: ready-for-agent
Blocked by: 10
Recommended model: sonnet

## What to build

From the [spec](../spec.md), section "Variants and snow" > "Snow overlay":

- `tickerType` Rare on `LeanTo_LeanToBase`. On a rare tick, `CompLeanTo` checks whether any of the lean-to's cells has snow depth of 0.4 or more. It keeps the result in a transient bool (not saved, recomputed on spawn) and, when the result changes, marks the lean-to's map mesh dirty.
- While snowy, print the overlay for the lean-to's size and rotation just above the building's altitude, with west mirrored from east like the building.
- Placeholder overlay textures (a flat white roof-shaped mask) under `Things/Building/Furniture/LeanTo/Snow/` until ticket 15.
- Cases: snow depth forced to 1 on the cells shows the overlay; set to 0, it clears within a rare tick. A perf case for the rare tick over 100 lean-tos.

## Done when

- The build and translation check pass.
- The overlay shows on all three tiers and both sizes in all four rotations once snow passes 0.4, and clears when it melts. Checked by a screenshot.
- Nothing new is saved: an 0.1.0 save loads cleanly, and the removal check shows no new errors.
- The perf case stays within budget.

## Comments
