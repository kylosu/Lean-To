# Lean-To artwork

Follows `E:/Coding/Templates/Steam/rimworld/rimworld-art-guide.md`. The object contract is in the [spec](../.scratch/lean-to/spec.md#artwork).

## Draw layer

`PawnUnused`, above the sleeper, chosen by the author on 2026-12-07 (ticket 04). `drawSize` equals the footprint.

## Design F: lengthways thatch slope, full width (approved)

One thatch slope runs the length of the bed. It rests on the ground along one long side and is raised on forked poles along an eave over the bed. It covers the bed's full width and hides the sleeper; the game's name label and sleep Zzz still draw over it, so an occupied lean-to reads as occupied without extra drawing. Depth comes from the shadow falling toward the camera, a thick near end and the poles along the eave.
- **South and north:** the slope lies along the left side. The north view uses the same drawing as south.
- **East:** the slope lies along the far side, and the eave faces the camera.
- **West:** the game mirrors east, and the design has no handed detail.

The colours are fixed: poles in the wood-log hue and dried thatch, with light from the upper left. The ink contour is about 2.5 px on the roof and about 1.5 px on the poles.

- **Source:** procedural, drawn with Pillow at 4x and reduced with Lanczos to 64 px per cell. No image model was used. The recipe is [`artwork/lean-to/draw_f.py`](../artwork/lean-to/draw_f.py), with the shared helpers in `draw_views.py` and `draw_leanto2.py`.
- **Export:** `python artwork/lean-to/draw_f.py <out>`, then copy the six PNGs to `Textures/Things/Building/Furniture/LeanTo/`.
- **References:** vanilla `Bedroll_south`, `Bedroll_east`, `BedrollDouble_south` and a male head, extracted with the Templates texture tool into ignored `work/art/ref/`.

Approved textures (SHA-256, first 16 hex digits):

| Texture | Hash |
| --- | --- |
| `LeanTo_south.png` | `72D3FC80812B59EA` |
| `LeanTo_north.png` | `72D3FC80812B59EA` |
| `LeanTo_east.png` | `85804ADFAB2D8774` |
| `WideLeanTo_south.png` | `98837248C9B60510` |
| `WideLeanTo_north.png` | `98837248C9B60510` |
| `WideLeanTo_east.png` | `188C55593D2A1C6E` |

In-game check: run `20261208-073548-leanto-draworder-s1-590d0493` (batch `leanto-draworder`) shows every view over the sleeping spot, bedroll and wooden bed and their doubles, in all four rotations.

## Selection and approval

| Date | Piece | Status | Author's words |
| --- | --- | --- | --- |
| 2026-12-07 | Lean-to `_south`, design D (short roof across the head end) | Selected from D and E, then superseded | "D: short roof" |
| 2026-12-07 | Lean-to, design F (lengthways slope) | Selected over D after the author asked for a lengthways roof | "maybe it should be lengthways not sideways", then "Lengthways F" |
| 2026-12-08 | All six textures, design F at half width | Approved after the in-game review sheet, then superseded | "Approve F" |
| 2026-12-08 | Design F widened to the full bed | Chosen after the half-width roof read as too small; the name label and Zzz show the sleeper | "full size, but how do we still show there is a pawn in it?", then "maybe we just draw the pawns name at the top and have the zzz visible over top?" |
| 2026-12-08 | All six textures, full-width design F, hashes above | Approved after the in-game review sheet | "Approve full width" |

Design D's recipe stays in `artwork/lean-to/draw_views.py` for reference.
