# 02: Warmth under cover

Type: build
Status: done
Blocked by: 01
Recommended model: sonnet

## What to build

From the [spec](../spec.md), sections "Cover" (Thoughts, Warmth, One constant) and "Player-facing behaviour" steps 6 to 8:

- The StatPart on Minimum comfortable temperature: -5°C while the pawn is spawned, asleep and covered, with a translated stat breakdown line. Added to the stat by a def patch.
- The cold-thought part of the postfix: if a covered pawn gained "Slept in the cold" but the temperature is within 5°C of its threshold, remove the thought. The threshold is recomputed as vanilla does, gene offsets included.
- One constant for the 5°C, shared by both.
- The lean-to's translated inspect line.
- Cases added to the Lean-To batch.

## Done when

- The build succeeds and the translation check passes.
- At 3°C below a colonist's cold comfort, they wake with "Slept in the cold" without a lean-to and without it under one. At 7°C below, both get it.
- While asleep under cover, the stat breakdown shows the -5°C line. Awake, or asleep in the open, it doesn't.
- At the same freezing temperature, hypothermia rises more slowly for a pawn asleep under cover than for one in the open.
- A gene that shifts cold comfort still moves the thought threshold under cover.
- The inspect pane shows the effect line.
- The batch covers each of the above.

## Comments

Done. Added `LeanToCover.WarmthC` (the one 5 C constant), `StatPart_LeanTo` on `ComfyTemperatureMin` (added by `Patches/ComfyTemperatureMin.xml`; -5 C while spawned, asleep and covered, with a translated breakdown line), the cold-thought half of the `ApplyBedThoughts` postfix (threshold recomputed as vanilla does, gene offsets included), and the inspect line on `Building_LeanTo`. Keys `LeanTo_StatLine` and `LeanTo_InspectLine`. Build and translation check pass.

Dev Tests: batch `leanto-warmth` (default set), run 20261206-193243-leanto-warmth-s1-4f9187f1, seed 1, 5 pass / 0 fail: canary; inspect ("Sleepers under it don't feel outside and are 5C warmer."); stat-line (covered asleep shows "Sleeping under a lean-to: -5C", stat 11.0 vs 16.0 in the open, no line in the open or when awake); hypothermia (ambient -14 C, severity 0.0377 covered vs 0.0503 open); cold-thought (3 below: covered 0 / open 1; 7 below: 1 / 1). Batch `leanto-warmth-genes` (new `biotech` mod set, mapped in `batchModSets`), run 20261206-193301-leanto-warmth-genes-s1-febe773b, 1 pass: gene MinTemp_SmallDecrease, 3 below the shifted threshold, covered 0 / open 1. Evidence under `E:\Coding\Templates\tools\rimworld-dev-tests\work\userdata\leanto\LeanToTests\`.

Notes: the first warmth run was red for the cold thought, as written test-first. Ambient temperature is forced by a test-only prefix on `Thing.AmbientTemperature` (`DevTests/AmbientOverride.cs`). The hypothermia case sits 20 C below the safe minimum because vanilla's rate has a floor (max of distance x 6.45e-5 and 0.00075) that hides the 5 C shift closer in. Unverified: animals asleep under cover (same code path, not run); the genes run logged one warning not covered by an allowance, not examined.
