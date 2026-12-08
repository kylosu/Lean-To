# Lean-To artwork

Follows `E:/Coding/Templates/Steam/rimworld/rimworld-art-guide.md`. The object contract is in the [spec](../.scratch/lean-to/spec.md#artwork).

## Draw layer

`PawnUnused`, above the sleeper, chosen by the author on 2026-12-07 (ticket 04).

## Canvas, draw size and offsets (since 2026-12-08)

The south and north textures are taller than the footprint by the roof's rise (64x150 and 128x172), and the east textures longer by the same amount (150x64 and 172x128), so the roof keeps its slanted far edge while its low corner covers the head of the bed. The defs draw each lean-to at 1.2 times that canvas, so beds a little larger than vanilla's stay covered: `drawSize` (1.2,2.8125) for the 1x2 and (2.4,3.225) for the wide, with `drawOffsetSouth`/`North` of 0.20625 (wide 0.4125) cells toward the head and `drawOffsetEast`/`West` of the same size toward the east texture's padded end. The snow overlays take the building's `drawSize` and offsets in code (`SnowOverlays.Make`).

The shade under the roof is translucent (`INTERIOR_ALPHA` 150), so the bed shows through it, and every eave pole runs from the eave to the ground, standing `POLE_OUT` (2.5 px) outside the eave line so the far poles show beside the roof edge. The recipes share these values; `draw_snow.py` reads `LIFT` and `POLE_OUT` from `draw_f.py`.

In-game check: run `20261208-203203-leanto-draworder-s3` (batch `leanto-draworder`) shows every tier and size over its bed in all four rotations.

## Design F: lengthways thatch slope, full width (approved)

One thatch slope runs the length of the bed. It rests on the ground along one long side and is raised on forked poles along an eave over the bed. It fills the footprint edge to edge and hides the sleeper; the game's name label and sleep Zzz still draw over it, so an occupied lean-to reads as occupied without extra drawing. Depth comes from the pitch: the eave rises 22 px above the ground edge on the 1x2 and 44 px on the wide size (the same slope), the thatch courses rise with it, and the near end shows the shaded ground under the roof with the front pole standing in it. A triangle of bare ground shows at the far corner. In the east views the eave stands the same height above the near edge, and the shaded ground under it shows between the poles.
- **South:** the slope lies along the left side and opens to the right.
- **North:** south mirrored, so it opens to the left. Turned round, the closed side moves to the other long side, and two lean-tos facing opposite ways open toward each other round a fire.
- **East:** the slope lies along the far side, and the eave faces the camera.
- **West:** the game mirrors east, and the design has no handed detail.

The colours are fixed: poles in the wood-log hue and dried thatch, with light from the upper left. The ink contour is about 2.5 px on the roof and about 1.5 px on the poles.

- **Source:** procedural, drawn with Pillow at 4x and reduced with Lanczos to 64 px per cell. No image model was used. The recipe is [`artwork/lean-to/draw_f.py`](../artwork/lean-to/draw_f.py), with the shared helpers in `draw_views.py` and `draw_leanto2.py`.
- **Export:** `python artwork/lean-to/draw_f.py <out>`, then copy the six PNGs (at the canvas sizes above) to `Textures/Things/Building/Furniture/LeanTo/`.
- **References:** vanilla `Bedroll_south`, `Bedroll_east`, `BedrollDouble_south` and a male head, extracted with the Templates texture tool into ignored `work/art/ref/`.

Approved textures (SHA-256, first 16 hex digits):

| Texture | Hash |
| --- | --- |
| `LeanTo_south.png` | `8B7EF245335AB69D` |
| `LeanTo_north.png` | `0A60520E8FE59749` |
| `LeanTo_east.png` | `E4BD9E0955810163` |
| `WideLeanTo_south.png` | `0F909E2D95AD9D40` |
| `WideLeanTo_north.png` | `43D218721B81256D` |
| `WideLeanTo_east.png` | `4E62760496080964` |

Opaque roofs (2026-12-08): the straw, seam and furrow strokes were drawn with a partial alpha that replaced the roof's own, so interior roof pixels sat at about 200 to 240 alpha and the bed showed through slightly. The recipes now force the roof body opaque before masking it with the outline. Only the alpha changed: no pixel's transparent or opaque outline moved, and the colours of pixels opaque in both versions differ by at most 11 levels of 255 (mean under 0.25). The wood and log hashes in this file are the new ones; the brush art had no partial strokes, so its six files are byte for byte the same.

In-game check of the earlier, shallower pitch: run `20261208-074133-leanto-draworder-s1-cbb3011d` (batch `leanto-draworder`) showed every view over the sleeping spot, bedroll and wooden bed and their doubles, in all four rotations. The steeper pitch is checked with the brush and log art (tickets 12 and 13).

## Brush and log tiers (approved)

The same design F outline, pitch, open near end, poles and forks as the wood lean-to; only the roof changes, sheared to the slope like the thatch.
- **Brush:** overlapping green leaf clusters with a few stems showing, a ragged eave and cut stem ends along the near edge.
- **Log:** round bark-covered logs side by side, running the length of the bed, with ring ends along the near edge.

- **Source:** procedural, the same way as the wood art. The recipe is [`artwork/lean-to/draw_tiers.py`](../artwork/lean-to/draw_tiers.py); it mirrors `draw_f.py`'s geometry (`LIFT`, `INTERIOR`), so a change to the wood geometry needs the same change there.
- **Export:** `python artwork/lean-to/draw_tiers.py <out>`, then copy the twelve PNGs to `Textures/Things/Building/Furniture/LeanTo/`.

| Texture | Hash | Texture | Hash |
| --- | --- | --- | --- |
| `BrushLeanTo_south.png` | `390654CF6489BCEA` | `LogLeanTo_south.png` | `F230F94AD15B0E59` |
| `BrushLeanTo_north.png` | `ACD93E1CC51F6F00` | `LogLeanTo_north.png` | `5B16A83E7ED3317C` |
| `BrushLeanTo_east.png` | `8DAAF1129338C529` | `LogLeanTo_east.png` | `E359B3A6AB45325A` |
| `WideBrushLeanTo_south.png` | `9DA10B2138AACA97` | `WideLogLeanTo_south.png` | `9400D1F68FF5A6B7` |
| `WideBrushLeanTo_north.png` | `3E0964C2B0E5997A` | `WideLogLeanTo_north.png` | `8697AFD2CC5D5BF3` |
| `WideBrushLeanTo_east.png` | `995F1A2E3AE48AF7` | `WideLogLeanTo_east.png` | `73005BBEF71C55AC` |

## Snow overlay (approved)

Snow on the roof, drawn over the lean-to while snow lies on it. Two levels: light snow (depth 0.4 or more) shows patchy drifts thinning toward the eave with the roof showing through; heavy snow (0.75 or more, the game's thick-snow boundary) is a smooth blanket. Melting steps back down the same way. Each tier and size has its own overlays, clipped to its own roof so the snow reaches the eave and the east foot end and never spills past the outline. White snow with a cool blue shadow, light from the upper left.

- **Source:** procedural; the recipe is [`artwork/lean-to/draw_snow.py`](../artwork/lean-to/draw_snow.py), built from the same roof geometry as `draw_f.py` and `draw_tiers.py`.
- **Export:** `python artwork/lean-to/draw_snow.py <out>`, then copy the 36 PNGs (`<Tier>Snow_Light|Heavy_south|north|east.png`) to `Textures/Things/Building/Furniture/LeanTo/Snow/`.
- **Approved set:** SHA-256 of the 36 files concatenated in name order (`cat *.png | sha256sum` in that folder), first 16 hex digits: `A78B50440106705E` (since the bed-cover change below; was `18076B4AB66BEDAA`).
- **In-game check:** run `20261208-200459-leanto-snow-s1-62b335bd` (batch `leanto-snow`) shows both levels on every tier and size.

## Selection and approval

| Date | Piece | Status | Author's words |
| --- | --- | --- | --- |
| 2026-12-07 | Lean-to `_south`, design D (short roof across the head end) | Selected from D and E, then superseded | "D: short roof" |
| 2026-12-07 | Lean-to, design F (lengthways slope) | Selected over D after the author asked for a lengthways roof | "maybe it should be lengthways not sideways", then "Lengthways F" |
| 2026-12-08 | All six textures, design F at half width | Approved after the in-game review sheet, then superseded | "Approve F" |
| 2026-12-08 | Design F widened to the full bed | Chosen after the half-width roof read as too small; the name label and Zzz show the sleeper | "full size, but how do we still show there is a pawn in it?", then "maybe we just draw the pawns name at the top and have the zzz visible over top?" |
| 2026-12-08 | All six textures, full-width design F | Approved after the in-game review sheet, then stretched at the author's request | "Approve full width" |
| 2026-12-08 | All six textures, design F filling the footprint | Stretched to the footprint edges after the author marked the expected extent on the preview | "I'd expect the lean to to cover more of the sleeping spot like this" |
| 2026-12-08 | Workshop preview `About/Preview.png` (`317F4BDB29B9B822`), built by `tools/workshop-preview.py` | Approved; styled after Better Looking Overlays' preview at the author's request | "Approve preview" |
| 2026-12-08 | North views mirrored from south | Made for the campfire scene the author asked for, with both lean-tos opening toward the fire | "with the inside of the leanto facing the fire" |
| 2026-12-08 | Workshop preview rebuilt from the campfire scene (`leanto-campfire`), full frame with the title and subtitle, no sunburst | Approved (`DD1D5032B30E074A`); the animated version below was dropped | "I think that should be the preview as well", then "maybe we make the preview this image with the current text? remove the sunburst?", then "nah lets just use the preview we had" |
| 2026-12-08 | Animated Workshop preview `docs/images/workshop/preview.gif` (`tools/workshop-preview-gif.py`): the PNG preview with only the flame moving, a 0.93 s seamless loop, 787 KB | Declined; the GIF and its script were removed | "what if we just have a very short loop of the flame animation, like 1s that loops perfectly?" |
| 2026-12-08 | All six textures, design F at a steeper pitch (eave 22 px, wide 44 px, thatch sheared to the slope), hashes above | Approved after the author found the slope too shallow; chosen from lifts 3, 10, 16 and 22, the wide size at the same pitch | "Im worried the angle is too flat, the slope of the roof looks too shallow", then "lift 22, but I felle like the texture also needs to match", "Same pitch (44)" and "Approve" |
| 2026-12-08 | Brush lean-to `_south` master, candidate A (leafy boughs; `33C5493B234C0B4F`) | Selected from A, B and C, then redrawn on the wood art's poles and forks; approved at the old pitch, to be redrawn at the new one | "Brush A, log Round A, however the sticks are wrong for some reason? The supports", then "Approve both" |
| 2026-12-08 | Log lean-to `_south` master, candidate A (round logs; `1060BF06A68D4EB9`) | Selected from A, B and C, then redrawn on the wood art's poles and forks; approved at the old pitch, to be redrawn at the new one | same as above |
| 2026-12-08 | All twelve brush and log textures at the steeper pitch, hashes above | Approved from the six-view sheet beside the wood set | "Approve all" |
| 2026-12-08 | Snow overlay, both levels, per tier and size (set `18076B4AB66BEDAA`) | Light = patchy drifts (B), heavy = smooth blanket (A), after the author asked for both and pointed out a bare eave strip on the first shared overlay | "both cant it progress and regress? Also why is the one edge of the south/north facing missing snow?", then "Approve" |
| 2026-12-08 | All eighteen textures and the snow set: translucent shade under the roof, full-length eave poles, a canvas past the head end so the slanted roof covers the bed, drawn at 1.2x (hashes above) | Approved after the in-game draw-order batch; the author rejected a squared-off far edge and suggested the 1.2x scale for larger beds | "The shadow under the lean to isnt a shadow", "the first pole (the bottom one) is long but the other two are very short", "they should cover the top of the beds", "make it keep its original angle on the top side just make it cover the bed", "if we just uniformly scale the artwork by 1.2x it will be fine", then "Approve" |
| 2026-12-08 | Workshop preview `About/Preview.png` (`FA76284A1239B2E0`): the campfire scene redone under snow with the brush lean-to (light snow) and the wide log lean-to (heavy snow), built by `tools/workshop-preview.py` | Approved; replaces `DD1D5032B30E074A` | "it would also be cool if the scene changed to snow and showed the new snow artwork", "Update the leantos with the new improved ones as well", then "Snowy still" |
| 2026-12-08 | Animated Workshop preview `docs/images/workshop/preview.gif` (`9F10334B78042517`, 919,960 bytes), built by `tools/workshop-preview-gif.py` from lossless captures: the camp alternating between snow and clear ground, a 9 s loop with the flame moving throughout, 896x504 | Approved; redoes the declined GIF, whose low quality came from the recorded clip and its palette | "Dont reduce the colour so much I can see banding on the muffalo", "I want the scene to alternate between snow and normal", "with a nice transition and loop", "if you are going to have it be raining or snowing that needs to be animated too" (falling snow removed), then "Snowy still" |

Design D's recipe stays in `artwork/lean-to/draw_views.py` for reference.
