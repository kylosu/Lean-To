# 03: Placing over beds, and the wide lean-to

Type: build
Status: done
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

Done. Added the wide lean-to (`LeanTo_WideLeanTo`, 2x2, 40 WoodLog, work 900, 120 HP, flat placeholder PNGs), an abstract parent def `LeanTo_LeanToBase` shared by both sizes (uiOrder 2005 and 2006, minifiable via FurnitureBase), `PlaceWorker_LeanTo`, and the `LeanTo_Place*` keys. The worker allows empty ground or an exact same-footprint, same-rotation bed (built, blueprint or frame); it rejects partial overlap, wrong rotation, other edifices and another lean-to with translated messages. Defaulting the cursor rotation to the bed's was skipped (optional).

Batch `leanto-placement` (DevTests/PlacementBatch.cs), run 20261206-200339-leanto-placement-s1-28ef8391 (seed 1, default set, merged tree incl. ticket 02): 10 pass / 0 fail. Evidence: `E:\Coding\Templates\tools\rimworld-dev-tests\work\userdata\leanto\LeanToTests\20261206-200339-leanto-placement-s1-28ef8391\`.
- canary: wide def 2x2, 40 wood, 900/120, non-edifice, minifiable, place worker on both.
- architect-order: Furniture order is SleepingSpot, DoubleSleepingSpot, LeanTo_LeanTo, LeanTo_WideLeanTo, Bed, ...
- ground-all-rotations: both sizes accepted on bare ground in all 4 rotations.
- over-beds-all-rotations: 72 checks (lean-to over sleeping spot, bedroll, wooden bed; wide over the doubles; built, blueprint, frame; 4 rotations), all accepted.
- rejects: partial overlap, wall, wrong rotation (all 4 beds' rotations, 1x2 and 2x2), lean-to on lean-to (standing and blueprint) rejected, with the mod's own messages and three distinct ones.
- bed-built-under-lean-to, lean-to-built-over-bed, bed-removed-lean-to-stays: real colonist blueprint, frame, build; both stand; deconstructing the bed leaves the lean-to.
- uninstall-reinstall: a colonist uninstalled a wide lean-to over a double bed and reinstalled it; both stand.
- wide-sleep: double bed under a wide lean-to, covered outside=0 onGround=0, open double bed outside=1 onGround=0.

Regression on the merged tree: `leanto-sleep` PASS (run 20261206-200410-leanto-sleep-s1-77813c47) and `leanto-warmth` PASS 5/5 (run 20261206-200413-leanto-warmth-s1-e2d219f6). `leanto-warmth-genes` (biotech set) not rerun.

Failures found and fixed on the way: the Architect test read the unsorted designator list (now sorted by Order); an even-sized footprint shifts a cell when turned, so a wrong rotation read as partial overlap (the worker now reports wrong rotation when turning to the bed's rotation at the same spot would cover it exactly); the reinstall fixture sat too near the map edge. A bed standing under a lean-to built over it was lost until `clearBuildingArea` was set to false (the spec lists it, and the first def omitted it); the stage log now shows Bed+Blueprint, Bed+Frame, Bed+LeanTo with the bed kept. That is the only change between the failing and passing runs, so it is the inferred cause rather than a traced one.

Unverified: how the flat placeholder reads in game (art is tickets 04 to 06); the Architect tab was checked through the resolved designator order, not by looking at it; building a bed partly under a standing lean-to is allowed by design.
