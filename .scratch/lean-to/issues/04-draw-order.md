# 04: Draw order with a placeholder

Type: prototype
Status: done
Blocked by: 03
Recommended model: sonnet

## What to build

From the [spec](../spec.md), section "Draw order (first art decision)":

- In game, capture both draw options with the placeholder textures: below the sleeper (`BuildingOnTop`) and above it (`PawnUnused` or higher).
- Capture each option over a sleeping spot, bedroll and wooden bed, and the wide lean-to over the double versions. Include all four rotations, a pawn asleep, and a pawn walking past behind and in front.
- Put the captures on a comparison sheet at normal zoom for the author.
- Note any overlap problems with neighbouring furniture.

## Done when

- The author has chosen a draw layer, and the choice is recorded under Comments with their words and the date.
- The chosen layer is set in both defs, and the spec's "Draw order" section is updated to the decision.
- Any `drawSize` overhang the choice needs is recorded for tickets 05 and 06.

## Comments

### 2026-12-06 agent capture (no decision made)

Captured both options in game with the placeholder textures (now a flat brown with a darker head-end band and outline; still clearly a placeholder). Batch `leanto-draworder` (DevTests/DrawOrderBatch.cs, outside run-all) switches both defs' `altitudeLayer` at runtime between `BuildingOnTop` and `PawnUnused` and takes screenshots at the closest default zoom (camera size 11, about 65 px per cell at 1440p). Run 20261206-201154-leanto-draworder-s1-9ffc6f90, 18 screenshots; raw captures and sheets are outside git: `C:\Users\Kyle\AppData\Local\Temp\claude\s\483061393301\scratchpad\draw-order\` (`sheet-rotations.png`, `sheet-walk-overhang.png`, `raw\`). Scenes: lean-to over sleeping spot, bedroll and wooden bed, wide over the doubles, all four rotations, sleepers in every bed, end tables touching the east side and foot end; pawns standing in the lean-to cells, beside it and crossing a bare-ground lean-to; art overhang of 0.25 and 0.5 cell.

Observations:
- Below (`BuildingOnTop`): heads, bodies, blankets and the Zzz stay visible in every bed and rotation; the lean-to reads as a bed-coloured slab under the sleeper. It never hides a sleeper or a walker. Pawns drawn over it look like they stand on it, not under it. The lean-to still draws above the bed and above neighbouring furniture (`Building`), so any overhang covers the edge of an adjacent end table.
- Above (`PawnUnused`): the opaque placeholder hides the sleeper's head and body completely; only the name label and Zzz remain. A pawn crossing or standing on a lean-to cell vanishes under it. It reads as a roof, but with a flat opaque texture nothing shows who is asleep or selected (selection brackets and labels still draw). The real art would need a transparent or cut-away head end to be usable.
- Neighbours: with `drawSize` equal to the footprint there is no overlap in either option. With overhang, both options cover the edge of adjacent furniture (end tables). Only "above" also covers pawns standing next to it: at 0.25 cell the head or feet of a pawn at the end are clipped, at 0.5 cell it is clearly clipped. "Below" never covers pawns.
- Pawns path around beds (bed path cost), so a walker never crosses a lean-to over a bed in stride; only standing pawns (or a lean-to over bare ground) overlap. This limits where "above" can hide a walker.
- Head band matched the sleeper's head end in all four rotations (South top, North bottom, East left, West right by mirroring).
- `drawSize` overhang needed: below needs none; it only needs overhang for a roof-eave look, up to 0.25 cell per side stays clear of neighbours' visibility. Above needs none to read as cover (the footprint already hides the sleeper), and any overhang clips adjacent pawns, so keep it at the footprint or a partly transparent edge.
- Caveat: placeholder is opaque and uniform; the above verdict mostly reflects that. Dusk lighting (20:10) darkens all shots equally.

Awaiting author's choice.

### 2026-12-07 decision

The author chose "Above the sleeper" when asked which draw layer to use, after the comparison sheets. Both defs now use `PawnUnused` (shared parent `LeanTo_LeanToBase`), and the spec's "Draw order" section records the decision. For tickets 05 and 06: `drawSize` stays at the footprint (no overhang), and the art must keep the sleeper's head area open or see-through, since an opaque texture at this layer hides the sleeper.
