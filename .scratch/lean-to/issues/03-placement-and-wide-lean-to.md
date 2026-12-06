# 03: Placing over beds, and the wide lean-to

Type: build
Status: ready-for-agent
Blocked by: 01
Recommended model: sonnet

## What to build

From the [spec](../spec.md), sections "Buildings", "Verified vanilla behaviour" (Placement, Sizes) and "Player-facing behaviour" steps 1 to 5 and 9:

- The 2x2 wide lean-to (`LeanTo_WideLeanTo`) with the spec's stats and cost, using a flat placeholder texture.
- The place worker for both sizes. It allows empty ground, or an exact match over a bed, bed blueprint or bed frame of the same footprint and rotation. It rejects partial overlap, other edifices and another lean-to, with translated messages. Defaulting the cursor to the bed's rotation is optional.
- Minifiable, so a lean-to can be uninstalled and reinstalled.
- Placement cases added to the Lean-To batch.

## Done when

- The build succeeds and the translation check passes.
- Both sizes appear in Architect > Furniture after the sleeping spots.
- A lean-to goes over a sleeping spot, bedroll and wooden bed, and a wide lean-to over their double versions, in all four rotations.
- A bed built under a standing lean-to and a lean-to built over a standing bed both survive. Removing the bed leaves the lean-to standing.
- Partial overlap, a wall, a mismatched rotation and lean-to on lean-to are rejected with their messages.
- A colonist asleep in a double bed under a wide lean-to gets the ticket 01 thought result.
- Uninstall and reinstall work.
- The batch covers each of the above.

## Comments
