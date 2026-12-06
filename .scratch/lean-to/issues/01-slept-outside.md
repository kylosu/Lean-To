# 01: Lean-to removes "Slept outside", end to end

Type: build
Status: ready-for-agent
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
