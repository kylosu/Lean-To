# 15: Snow overlay art

Type: build
Status: done
Blocked by: 12, 13, 14
Recommended model: sonnet

## What to build

From the [spec](../spec.md), section "Variants and snow" > "Artwork":

- `LeanToSnow_north`, `_east`, `_south` and `WideLeanToSnow_*`: white snow with a cool blue shadow, matching vanilla snow, on the roof's upper surface only, transparent elsewhere. One set shared by all three tiers.
- A review sheet: all three tiers in both sizes, with and without snow, on a snowy map at map zoom.
- Record approvals in `docs/artwork.md` and replace the placeholder.

## Done when

- All six overlay textures are approved by the author and recorded in `docs/artwork.md`.
- The overlay sits on every tier's roof without spilling past its edge.
- The in-game look is checked once on a snowy map.

## Comments

2026-12-08, the author's decisions after the first candidates (A smooth blanket, B patchy drifts):

- **Two levels, not one shared overlay.** Light snow (deepest cell >= 0.4) is style B, heavy (>= 0.75) is style A. 0.75 is vanilla's thick-snow boundary: `Verse.WeatherBuildupUtility.GetBuildupCategory` in the installed 1.7.5031 rev1344 returns Medium below 0.75 and Thick from it. Snow progresses and regresses, heavy to light to none. Replaces "six overlay textures" in the ticket above: it is now 36 (`<TierTex>Snow_Light|Heavy_south|north|east`, six TierTex values). The six shared placeholders are gone.
- **Why one edge had no snow.** The shared overlay was clipped to the eroded intersection of all three tiers' alpha and inset 2.6 px, which left a bare strip along the eave, and the east surface stopped 6 px short of the foot end. Each tier now has its own overlays, clipped only to its own roof (alpha eroded 1.5 px, so about 1 px of the 2.5 px ink outline stays visible; the surface polygon inset 1 px; the forks on the eave carved out), reaching the eave line and the foot end. Light snow's baseline was raised a little so drifts reach the eave in places. The snow now also covers the log and bough ends at the east foot end, as the author asked.
- **Spill check** (`python artwork/lean-to/draw_snow.py <out>`): 0 overlay pixels over zero roof alpha in all 36 textures. A few hundred pixels per texture sit over partly transparent roof edge pixels, the antialiased rim of the silhouette.
- **Roof alpha.** The wood and log roofs had partial alpha inside the outline (straw and furrow strokes replaced the body's alpha, leaving about 200 to 240), so the bed showed through. Fixed in the recipes and reinstalled; only alpha changed. Hashes are in `docs/artwork.md`; the brush art was unaffected.
- **Review material:** `work/art/snow/review_levels.png` (each tier and size, south/north/east, none/light/heavy, 2x on a snowy ground colour) and the in-game capture `work/captures/snow-levels.png` (all six defs in four rotations, light and heavy in a checkerboard so each tier and size shows both; on soil with snow depth set, so the ground itself is not white). Both are ignored by git. Awaiting the author's approval; the Status is left for them.
- **Code:** `CompLeanTo` keeps a transient `Level` (None, Light, Heavy), recomputed on spawn and every rare tick, and dirties the map mesh only when it changes. `SnowOverlays` builds a light and a heavy `Graphic_Multi` per lean-to def at startup, naming them from the def's texPath. Batch `leanto-snow` was rewritten test-first: red run 20261208-200329-leanto-snow-s1-de593d4b (stub level, no new textures: 1 of 6 gameplay cases passed), then green 20261208-200459-leanto-snow-s1-62b335bd (6/6 plus the capture). The first implementation run 20261208-200428-leanto-snow-s1-4f87e12c failed only because the test counted empty submeshes as overlay textures; fixed in the test, not the mod. `leanto-saves` 20261208-200515-leanto-saves-s1-6758b92f 2/2 and `leanto-draworder` 20261208-200518-leanto-draworder-s1-df2329d1 4/4 (evidence only).
- 2026-12-08: the author approved the two-level, per-tier overlays ("Approve") from `work/art/snow/review_levels.png` and the in-game capture. Recorded in `docs/artwork.md` (set hash `18076B4AB66BEDAA`).
