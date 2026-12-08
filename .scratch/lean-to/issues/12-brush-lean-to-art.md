# 12: Brush lean-to art

Type: build
Status: done
Blocked by: 11
Recommended model: sonnet

## What to build

From the [spec](../spec.md), sections "Artwork" and "Variants and snow" > "Artwork":

- `BrushLeanTo_north`, `_east`, `_south` and `WideBrushLeanTo_*`: leafy boughs and brush over thin poles, visibly flimsier than wood. Keep design F's silhouette so the shared snow overlay fits, and match the approved wood art's contour, light and camera.
- Start from the 1x2 `_south` as the master; the author selects and approves it before the other views and the wide size.
- A review sheet beside the wood lean-to and the vanilla sleeping spot and bedroll, at map zoom, with a pawn asleep.
- Record approvals (hash, the author's words, date) in `docs/artwork.md`, and replace the placeholder.

## Done when

- All six textures are approved by the author and recorded in `docs/artwork.md`.
- Brush reads as cheaper than wood and as the same family at map zoom.
- The in-game look is checked once with the textures loaded.

## Comments

- 2026-12-08: In-game look checked with the textures loaded. Run `20261208-185216-leanto-draworder-s1-62d4a3d1` (`leanto-draworder`, new `leanto.draworder.tiers` case): overall PASS, no log errors naming LeanTo. Brush, wood and log lean-tos, 1x2 and 2x2, over beds with sleepers in all four rotations at map zoom (captures in ignored `work/captures/run-185216/`, best one `work/captures/tiers-ingame.png`). The brush tier shows its own texture in every rotation and both sizes, with no tinted wood, no pink or missing textures, west mirrors east, and the roof slope and open near end read correctly.
