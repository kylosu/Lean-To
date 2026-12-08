# 14: Snow overlay

Type: build
Status: done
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

Done 2026-12-08.

- `CompLeanTo` keeps a transient `snowy` bool (set in `PostSpawnSetup`, rechecked in `CompTickRare`; `SnowDepth` 0.4 on any occupied cell) and calls `DirtyMapMesh` when it flips; `PostPrintOnto` prints the overlay while snowy. `tickerType` Rare is on `LeanTo_LeanToBase`. The overlay graphics live in `SnowOverlays` (a `StaticConstructorOnStartup` class, so vanilla's graphics-on-main-thread warning stays quiet): a `Graphic_Multi` per size from a `GraphicData` whose `drawOffset` lifts it 0.0096 above the building. Six placeholder textures (flat white rounded mask, transparent edge) under `Textures/Things/Building/Furniture/LeanTo/Snow/`; west mirrors east. The comp has no `PostExposeData`, so nothing new is saved.
- New batch `leanto-snow` (`DevTests/SnowBatch.cs`) reads the overlay quads out of the map mesh (each section's layers), not the comp flag. Cases: all six defs x four rotations at depth 1 flag snowy and print 24 quads; 0.39 shows nothing, 0.4 on one cell alone shows it; depth 0 clears within a rare tick; spawned on snow it shows at once; rare-tick perf over 100 lean-tos; a capture case.
- Red first: with a stub `Snowy => false`, run 20261208-155145-leanto-snow-s1-07f6a1a9 failed the four overlay cases (perf and capture passed trivially). Implemented: 20261208-155219-leanto-snow-s1-ffeb3a18 6/6 and, after moving the graphics into `SnowOverlays`, 20261208-162115-leanto-snow-s1-657e6a27 6/6. Perf: 0.011 ms for one rare tick of all 100 lean-tos (0.0001 ms each; budget 0.5 ms for the lot).
- Other batches on the first implementation, seed 1: `leanto-sleep` 20261208-155612-leanto-sleep-s1-dbb141ff 4/4; `leanto-warmth` 20261208-155936-leanto-warmth-s1-d4110db9 11/11; `leanto-placement` 20261208-160302-leanto-placement-s1-ec8d03a6 14/14; `leanto-saves` 20261208-160625-leanto-saves-s1-c0c9a639 2/2 (and 20261208-162129-leanto-saves-s1-153bb5d1 2/2 on the final DLL); `leanto-perf` 20261208-160948-leanto-perf-s1-b81ed77d 3/3; `leanto-warmth-genes` (biotech) 20261208-161313-leanto-warmth-genes-s1-fca5b90c 1/1. No startup errors naming LeanTo. Those batches were not rerun after the `SnowOverlays` change, which only moves where the graphics are built.
- Screenshot: one capture of all 24 (three tiers, both sizes, four rotations, depth 1) and one after melting, from run 20261208-155219; kept in ignored `work/captures/snow-on.png` and `snow-melted.png`. The test asserts 24 quads before and 0 after the melt; the picture shows all 24 white masks on the right footprints. The progress panel shows in the corner.
- Removal check (`tools/removal-check`): `leanto-pre09.rws` with Lean-To loaded: both lean-tos cover their sleepers, inspect line once, 0 errors (that run also logged vanilla's startup warning about `CompLeanTo` holding a Graphic, which the `SnowOverlays` change removed); `leanto-post09.rws` with Lean-To loaded: 0 errors, all checks pass; `leanto-post09.rws` without Lean-To: 8 distinct errors (11 counting repeats), identical to ticket 09's floor, none naming a Lean-To class.
- Build and translation check pass (10 untranslated per language, the ticket 16 backlog).
- Not verified: the overlay after an in-game save and reload (nothing new is saved and the overlay is rebuilt on spawn); real art is ticket 15.
