# 10: Per-def insulation

Type: build
Status: done
Blocked by:
Recommended model: sonnet

## What to build

From the [spec](../spec.md), section "Variants and snow" > "Per-def insulation":

- Add `CompProperties_LeanTo` with `insulationC` (default 5) and point `LeanTo_LeanToBase`'s comp at it. The comp still saves nothing.
- Replace `LeanToCover.InsulationC` with the insulation of the lean-to on the pawn's cell in the `ApplyBedThoughts` postfix, both StatParts (`ComfyTemperatureMin` and, with `heat`, `ComfyTemperatureMax`) and the inspect line.
- The wood tier keeps 5°C, so 0.1.0 behaviour doesn't change.
- Make the warmth batch's thresholds come from the def's value, so ticket 11 can run them per tier.

## Done when

- The build succeeds and the translation check passes.
- The existing `leanto-sleep`, `leanto-warmth` and `leanto-warmth-genes` batches pass unchanged.
- A dev-only def or test override with a different `insulationC` moves the thought threshold and the stat line by that amount.
- An 0.1.0 save with lean-tos loads with no new errors.

## Comments

Done 2026-12-08.

- `CompProperties_LeanTo` (in `CompLeanTo.cs`) with `insulationC`, default 5; the base def's comp sets 5 explicitly. `LeanToCover` now caches each def's props (`Props(def)`, null for non-lean-tos) and gives `Insulation(pawn)` for the lean-to on the pawn's cell; the `InsulationC` constant is gone. The thought postfix, both StatParts and the inspect line read it.
- XML inheritance appends a child's `comps` items to the parent's, so a tier with other insulation (ticket 11) must declare `<comps Inherit="False">` with its own `CompProperties_LeanTo`, or it gets two lean-to comps.
- Tests: the warmth batch reads the wood def's insulation for its thresholds (insulation - 2 and + 2, still 3 and 7 C for wood), and `Thought` takes the insulation so ticket 11 can run it per tier. New case `leanto.warmth.def-insulation` raises the wood def's `insulationC` to 8 for the case and restores it: stat line "-8C", 6 below cold: covered 0 / open 1, 10 below: 1 / 1.
- Runs, seed 1, default set unless named: `leanto-warmth` 20261208-134959-leanto-warmth-s1-423fce6a 7/7; `leanto-sleep` 20261208-135022-leanto-sleep-s1-c18965a9 4/4; `leanto-warmth-genes` (biotech) 20261208-135025-leanto-warmth-genes-s1-14f6b14e 1/1; `leanto-saves` 20261208-135040-leanto-saves-s1-9b8892e5 2/2. No startup errors naming LeanTo.
- Not checked directly: loading a save written by 0.1.0. The saves batch round-trips a save on this build; comps save nothing and the defNames are unchanged, so a 0.1.0 save has the same content.
