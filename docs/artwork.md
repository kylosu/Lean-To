# Lean-To artwork

Follows `E:/Coding/Templates/Steam/rimworld/rimworld-art-guide.md`. The object contract is in the [spec](../.scratch/lean-to/spec.md#artwork).

## Draw layer

`PawnUnused`, above the sleeper, chosen by the author on 2026-12-07 (ticket 04). `drawSize` equals the footprint.

## Design D: short thatch roof

A single-slope thatch roof over the head end. Its back edge rests on the ground and its front eave is raised on forked poles. It covers the back of the sleeper's head and leaves the face visible under the eave. Fixed colours in the wood-log hue, with dried thatch. Light comes from the upper left, and the ink contour is about 2.5 px on the roof and about 1.5 px on the poles.

- **Source:** procedural, drawn with Pillow at 4x and reduced with Lanczos to 64 px per cell. No image model was used. The recipe is [`artwork/lean-to/draw_leanto2.py`](../artwork/lean-to/draw_leanto2.py), which holds the shared helpers and the master candidates. [`artwork/lean-to/draw_views.py`](../artwork/lean-to/draw_views.py) draws every view and both sizes from one plan: a 24 px roof depth, a 5 px eave and a 12 px pole drop. The wide lean-to adds a middle pole.
- **Export:** `python artwork/lean-to/draw_views.py <out>`, then copy the six PNGs to `Textures/Things/Building/Furniture/LeanTo/`.
- **References:** vanilla `Bedroll_south`, `SleepSpot_south` and a male head, extracted with the Templates texture tool into ignored `work/art/ref/`.

### Selection and approval

| Date | Piece | Status | Author's words |
| --- | --- | --- | --- |
| 2026-12-07 | Lean-to `_south`, design D | Selected from candidates D (short roof) and E (deep roof) | "D: short roof" |

Candidate textures, not yet approved (SHA-256, first 16 hex digits):

| Texture | Hash |
| --- | --- |
| `LeanTo_south.png` | `B5D6AA54F3D93F38` |
| `LeanTo_north.png` | `92A30350D210AFCF` |
| `LeanTo_east.png` | `A330F4C5762D1658` |
| `WideLeanTo_south.png` | `4E8A1C70814D68B0` |
| `WideLeanTo_north.png` | `3582C3D13EF83554` |
| `WideLeanTo_east.png` | `EF6808347478F5B0` |

In-game check: run `20261207-182356-leanto-draworder-s1-20a5f439` (batch `leanto-draworder`) shows every view over the sleeping spot, bedroll and wooden bed and their doubles. The roof sits at the sleeper's head end in all four rotations, and west mirrors east correctly.
