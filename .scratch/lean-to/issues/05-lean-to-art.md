# 05: Lean-to art (1x2)

Type: build
Status: ready-for-agent
Blocked by: 04
Recommended model: sonnet

## What to build

From the [spec](../spec.md), section "Artwork", following the Templates RimWorld art guide:

- Extract the vanilla Bedroll and SleepSpot references with the Templates texture extractor.
- Generate the `_south` master view against the object contract. Use the bedroll as the rendering reference and the ticket 04 draw layer and framing.
- Once the author selects and approves the master, derive `_north` and `_east` from it. East must read correctly mirrored as west.
- Make a review sheet at map zoom: each view over a sleeping spot, a bedroll and a wooden bed, on soil and snow, with a pawn asleep.
- Start `docs/artwork.md` with the contract, accepted prompts and approval records.
- Replace the placeholder texture.

## Done when

- All three views are approved by the author, with each texture's hash, the author's words and the date in `docs/artwork.md`.
- The contour, saturation and dimensions meet the spec's contract, or any deviation is reported beside the candidate.
- The in-game look is checked once with the approved textures loaded.

## Comments
