# 10: Per-def insulation

Type: build
Status: ready-for-agent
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
