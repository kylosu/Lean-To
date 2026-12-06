# 02: Warmth under cover

Type: build
Status: ready-for-agent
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
