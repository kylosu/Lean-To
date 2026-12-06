# 01: Lean-to removes "Slept outside", end to end

Type: build
Status: done
Blocked by: none
Recommended model: sonnet

## What to build

From the [spec](../spec.md), sections "Verified vanilla behaviour" and "Cover":

- The Dev Tests setup for this mod in `DevTests/`, following Makers and Takers' batches as prior art. Read AGENTS.md "Testing" and the harness agent guide first, then its `beds` recipe.
- The 1x2 lean-to (`LeanTo_LeanTo`) with the spec's stats and cost. It is a non-edifice building with a flat placeholder texture, buildable on empty ground. Its rotation and draw layer are set as the spec's "Buildings" section says. Placement over beds and the place worker come in ticket 03.
- The covered-cell check: a lean-to on the pawn's current cell.
- The Harmony postfix on `Toils_LayDown.ApplyBedThoughts` that removes "Slept outside" for a covered pawn and never touches "Slept on ground".
- The Lean-To Dev Tests batch.

## Done when

- The build succeeds and the translation check passes.
- In game, a colonist asleep outdoors on a sleeping spot under a lean-to wakes with "Slept on ground" and without "Slept outside". Without the lean-to they get both.
- A colonist asleep on bare ground under a lean-to gets the same result.
- A wild pawn or animal asleep under one logs no errors.
- The batch covers each of the above.

## Comments

Done. Added the lean-to def (`LeanTo_LeanTo`, 1x2, 25 WoodLog, non-edifice, BuildingOnTop, flat placeholder PNGs), `LeanToCover.IsCovered` (cover = a `Building_LeanTo` on the pawn's cell), the `ApplyBedThoughts` postfix (removes only `SleptOutside`), the Dev Tests setup (`DevTests/`, `tools/leanto_test.py`, lease in `deploy.ps1`) and batch `leanto-sleep`.

Run 20261206-192630-leanto-sleep-s1-d5545e63 (seed 1, default set), overall PASS, 4 pass / 0 fail, no startup errors naming LeanTo. Evidence: `E:\Coding\Templates\tools\rimworld-dev-tests\work\userdata\leanto\LeanToTests\20261206-192630-leanto-sleep-s1-d5545e63\`.
- `leanto.sleep.canary` pass: def loaded, 1x2, 25 wood, not an edifice, no research, postfix attached.
- `leanto.sleep.spot` pass: real sleep on a sleeping spot, covered `outside=0 onGround=1`, uncovered `outside=1 onGround=1`.
- `leanto.sleep.ground` pass: same on bare ground, same counts.
- `leanto.sleep.wild-no-errors` pass: wild man and muffalo on a lean-to cell, no exception, no Slept outside.

Unverified: wild pawns were checked by calling `ApplyBedThoughts` directly, not by a real sleep. The lean-to was spawned over the spot with `GenSpawn` (place worker is ticket 03). Cold threshold, StatPart and inspect string are tickets 02 and later.
