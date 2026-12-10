---
idea: kylosu/mod-ideas#28
game: RimWorld 1.7
status: ready # draft | ready | building | shipped | parked
---

# Lean-To spec

## Summary

A wooden lean-to you build over a bed, a sleeping spot or bare ground. A pawn asleep under it doesn't get "Slept outside", and its cold comfort and hypothermia threshold drop by 5°C while it sleeps there. "Slept on ground" is untouched. It costs wood, needs no research and fits 1x2 and 2x2 beds. It's for animal, tribal and naked starts that spend their first nights in the open.

## Goals

- No "Slept outside" for a pawn asleep on a covered cell, in a bed or on the ground.
- 5°C of insulation against cold and heat while asleep under cover, applied to "Slept in the cold", "Slept in the heat", hypothermia and heatstroke. (Heat added 2026-12-08 at the author's request.)
- "Slept on ground" stays exactly as vanilla gives it.
- Buildable on day one by any colony: fixed wood cost, no research, no construction skill.
- Two sizes: a lean-to for 1x2 beds and a wide lean-to for 2x2 beds.
- Safe to add to and remove from an existing save.

## Non-goals

- A room, roof or wall. The lean-to does not change rooms, roofs, the Outdoors need, indoor temperature, rain or light.
- ~~Heat protection ("Slept in the heat").~~ Added 2026-12-08; see Goals.
- 1x1 cover for cribs and animal sleeping spots.
- Mod settings in the first release. The 5°C value is a constant in one place. (From 0.2.0 each tier sets its own value on its def; see "Variants and snow".)
- Caravan or world-map use.
- RimWorld 1.6.

## Player-facing behaviour

1. Architect > Furniture lists **lean-to** (1x2) and **wide lean-to** (2x2), right after the sleeping spots.
2. Placing one shows a ghost of the lean-to. It can go on empty ground, or exactly over a bed of the same footprint. A bed that only partly overlaps, a wall or other edifice, or another lean-to blocks placement with a message.
3. Rotation decides which end is covered: the lean-to's head end matches a bed's head end when both face the same way. Over a bed, the lean-to faces the same way as the bed or the opposite way (decided 2026-12-10: the player picks which end the roof rises over).
4. A colonist builds it from wood: 25 for the lean-to, 40 for the wide one.
5. Pawns sleep under it as normal. A bed can be built or moved under a standing lean-to, and the lean-to stays if the bed is removed.
6. A pawn waking from sleep under cover has no "Slept outside". On a sleeping spot or bare ground it still gets "Slept on ground". If the night was cold or hot, the cold or heat thought only appears when the temperature was more than 5°C past the pawn's normal comfort.
7. While asleep under cover, the pawn's Minimum comfortable temperature breakdown shows a "Sleeping under a lean-to: -5°C" line and its Maximum comfortable temperature breakdown a "+5°C" line. They disappear when the pawn wakes.
8. The lean-to's inspect pane says what it does: "Sleepers under it don't feel outside, and cold and heat bother them 5°C less."
9. It can be uninstalled and reinstalled like other furniture. It burns.

## Design and decisions

### Verified vanilla behaviour

Checked 2026-12-06 in the installed RimWorld 1.7.5028 rev893 `Assembly-CSharp.dll`, decompiled with `ilspycmd`.

- **Sleep thoughts.** `Toils_LayDown.ApplyBedThoughts(Pawn actor, Building_Bed bed)` is private static. It removes the six sleep memories, then:
  - gives `SleptInCold` when `actor.AmbientTemperature` is below the threshold. The threshold is `actor.def.GetStatValueAbstract(ComfyTemperatureMin)` plus active gene offsets. This is the race def, not the pawn's stat, so apparel and StatParts don't affect it.
  - for non-wild pawns, gives `SleptOutside` when `actor.GetRoom().PsychologicallyOutdoors`.
  - gives `SleptOnGround` when `bed == null` or the bed's `CostListAdjusted()` is empty. Sleeping spots cost nothing, so they count; bedrolls and beds don't.
- **Ground sleeping.** `ApplyBedRelatedEffects` calls `ApplyBedThoughts` with `bed == null` when there's no bed. The bare-ground path goes through the same method.
- **Hypothermia.** `HediffGiver_Heat` compares `pawn.AmbientTemperature` with `pawn.SafeTemperatureRange()`. That is `ComfortableTemperatureRange()` minus 10°C, which reads `p.GetStatValue(ComfyTemperatureMin, true, 1)`. The value is cached for one tick, so a StatPart takes effect within a tick of falling asleep or waking.
- **Placement.** `GenConstruct.CanPlaceBlueprintOver` lets a non-edifice building go over a building whose `canBuildNonEdificesUnder` is true, which is the default. It also lets an edifice go over a non-edifice. `GenSpawn.SpawningWipes` wipes only edifice-on-edifice, so a bed and a non-edifice lean-to don't remove each other in either order. Power conduits (`isEdifice` false, `altitudeLayer` Conduits, Standable) are the vanilla precedent. Vanilla also allows two non-edifices to overlap, so the place worker must block lean-to on lean-to.
- **Sizes.** Sleeping spot, bedroll and beds are 1x2. Double sleeping spot, double bedroll and double bed are 2x2. Sleeping spots draw at `FloorEmplacement`; beds at `Building`. Sleeping pawns draw at `LayingPawn`, which is above `BuildingOnTop` and below `Pawn`.

### Cover

- **What "covered" means.** A pawn is under cover when its current cell has a lean-to on it. The rule is the same for beds, double beds and ground sleeping, so no bed-to-lean-to link is stored and nothing goes into saves.
- **Lookup.** Scan the cell's thing list (`map.thingGrid.ThingsListAtFast`) for a thing whose def is a lean-to (one with `CompLeanTo`, looked up in a cached per-def flag; ticket 09). It's a short list. If the perf case shows otherwise, switch to a `MapComponent` bool grid maintained on spawn and despawn.
- **Thoughts.** A Harmony postfix on `Toils_LayDown.ApplyBedThoughts`. If the actor is covered:
  - remove `SleptOutside`;
  - if it gained `SleptInCold` but `AmbientTemperature` is at or above the vanilla cold threshold minus 5°C, remove it; likewise `SleptInHeat` at or below the heat threshold plus 5°C. The postfix recomputes the threshold the same way vanilla does.
  - Never touch `SleptOnGround`.
- **Insulation.** `StatPart_LeanTo` on `ComfyTemperatureMin` (-5°C) and, with `heat` set, on `ComfyTemperatureMax` (+5°C), added by def patches, when the pawn is spawned, asleep (`!Awake()`) and covered. `ExplanationPart` returns the translated breakdown line. Because safe-min derives from comfy-min, this delays hypothermia, and heatstroke on the max side, by the same 5°C. It applies to any pawn, so animals asleep on a covered cell get the insulation too (they have no sleep moods).
- **One constant.** The 5°C lives in one static field used by both the postfix and the StatPart. From 0.2.0 this becomes a per-def value; see "Variants and snow".

### Buildings

| | Lean-to | Wide lean-to |
| --- | --- | --- |
| defName | `LeanTo_LeanTo` | `LeanTo_WideLeanTo` |
| Size | 1x2 | 2x2 |
| Cost | 25 WoodLog | 40 WoodLog |
| WorkToBuild | 600 | 900 |
| MaxHitPoints | 80 | 120 |

Shared: `thingClass` `Building` with comp `LeanTo.CompLeanTo` (inspect line, saves nothing; ticket 09), so a save names no Lean-To class; `LeanTo.Building_LeanTo` stays as an empty class so older saves load, `building.isEdifice` false, `clearBuildingArea` false, passability Standable, pathCost 0, Flammability 1, Beauty 0, minifiable, techLevel Neolithic, no research, constructionSkillPrerequisite 0, designationCategory Furniture, `defaultPlacingRot` South (matching sleeping spots), `Graphic_Multi`.

- **Fixed wood cost, not stuff.** The idea is "out of wood", and a fixed cost lets the art use fixed colours: bark, poles, a leaf or thatch roof. Stuff tinting would turn it into a greyscale tinted object with a mask and lose the thatch.
- **Place worker** `PlaceWorker_LeanTo`: allowed on empty cells; allowed over an existing bed (or bed blueprint or frame) whose `def.size` and position match the lean-to's footprint exactly. Rejected over any other edifice, over part of a bed, and over another lean-to. Over a bed it also requires the bed's rotation; defaulting the cursor's rotation to the bed's is a nice-to-have if the designator allows it. Rejection reasons are translated.
- **Inspect string**: one translated line stating the effect and the 5°C value.

### Draw order (first art decision)

Decided 2026-12-07 (ticket 04): the lean-to draws **above the sleeper**, at `PawnUnused`. Sleeping pawns draw at `LayingPawn`, so the roof covers the head end and reads as shelter.

- An opaque texture at this layer hides the sleeper and any pawn standing on a lean-to cell. Decided 2026-12-08: the roof covers the whole bed anyway, because a partial roof read as a plank beside the sleeper. The game's name label and sleep Zzz draw over the roof and show that someone is under it; the mod draws nothing extra.
- `drawSize` stays at the footprint. Any overhang clips pawns standing beside the lean-to and the edge of neighbouring furniture.
- The other option, below the sleeper at `BuildingOnTop`, kept every sleeper visible but read as a slab under them, not shelter.

## Artwork

Follow `E:/Coding/Templates/Steam/rimworld/rimworld-art-guide.md`. Keep the approval records and prompts in this repo's `docs/artwork.md` once art starts.

### Object contract

| Property | Lean-to |
| --- | --- |
| Identity | A primitive A-frame or single-slope shelter of poles with a leaf, thatch or bark roof. It reads as "shelter" at normal zoom, not as a bed, a tent or a wall. |
| Geometry | Two or three visible poles and one roof surface over the whole bed, resting on the ground along one long side and raised on poles along the other (design F in `docs/artwork.md`). A handful of parts, no small ornament. |
| Materials | Fixed colour: wood poles in the vanilla wood-log hue, a roof of dried leaves or thatch. Saturation at or below 0.7 at the saturated end. No mask. |
| Camera | Vanilla top-down three-quarter view, like the bedroll. |
| Variants | `_north`, `_east`, `_south`. West is mirrored from east, so east has no handed detail. |
| Placement | Lean-to 1x2, wide lean-to 2x2. `drawSize` equals footprint unless the draw-order check needs overhang. The head end matches the bed's head end in each rotation. |
| Light | Soft light from the upper left, about 10–11 o'clock. |
| Contour | Black, unbroken, 2–3px at 64 pixels per cell; about 1.5px on poles thinner than 8px. |

### Textures

| Path under `Textures/` | Size (64 px per cell) |
| --- | --- |
| `Things/Building/Furniture/LeanTo/LeanTo_north`, `_east`, `_south` | 64 x 128 for north and south, 128 x 64 for east |
| `Things/Building/Furniture/LeanTo/WideLeanTo_north`, `_east`, `_south` | 128 x 128 |
| Menu icons | Use the def's resolved icon at first. Add `_MenuIcon` textures only if the icon reads poorly. |

Exported dimensions are multiples of four. If the draw-order check needs overhang, the canvas grows with `drawSize` and the footprint stays the same.

### Process

1. **Draw-order check** with a flat placeholder (above).
2. **References**: extract the vanilla `Bedroll`, `SleepSpot`, `BedrollDouble` and `DoubleSleepSpot` textures with `E:/Coding/Templates/tools/rimworld-textures/extract.py`. The author profile's `E:/AI/rimworld-lora/extracted` folder was not found on 2026-12-06. Same-role rendering reference: the bedroll for contour, shading and camera.
3. **Master view**: the lean-to `_south`, which shows the most roof and the open foot end. Compare it beside the bedroll and sleeping spot at the same pixels per cell, with a pawn's head at the sleeping position. The author selects it, then approves it.
4. **Other views**: `_north` and `_east` from the approved master, drawn from one plan and elevation so the roof slope and pole count agree. Check east reads correctly mirrored.
5. **Wide lean-to**: derive from the approved lean-to, the same roof material and pole construction, spanning two cells.
6. **Review sheet** at map zoom: each view over a sleeping spot, a bedroll and a wooden bed, on soil and on snow, with a pawn asleep.
7. **Record approval**: the texture hash, the author's words and the date for each piece.

### Workshop images

Preview image, gallery images and page illustrations follow `E:/Coding/Templates/Steam/workshop-page-guide.md`, after the sprites are approved. Suggested preview: a pawn asleep under a lean-to on a snowy first night, beside one sleeping in the open, with the two mood lists.

## Variants and snow (0.2.0)

Agreed with the author on 2026-12-08 in a grilling session. Tickets 10 to 15. Everything above still describes 0.1.0 and the wood tier.

### Tiers

Three tiers, each in both sizes: **brush** (boughs and brush over poles), **wood** (the 0.1.0 lean-to) and **log** (split logs). They are a step up over a colony's first weeks: brush on day one, logs once wood is plentiful.

| Tier | defName 1x2 / 2x2 | 1x2 cost / work / HP | 2x2 cost / work / HP | Insulation | Flammability |
| --- | --- | --- | --- | --- | --- |
| Brush | `LeanTo_BrushLeanTo` / `LeanTo_WideBrushLeanTo` | 10 wood / 250 / 40 | 15 wood / 400 / 60 | 3°C | 1.4 |
| Wood | `LeanTo_LeanTo` / `LeanTo_WideLeanTo` (unchanged) | 25 / 600 / 80 | 40 / 900 / 120 | 5°C | 1.0 |
| Log | `LeanTo_LogLeanTo` / `LeanTo_WideLogLeanTo` | 50 / 1200 / 160 | 80 / 1800 / 240 | 8°C | 0.8 |

- **Separate defs, not stuff.** Each tier has its own shape and art, which stuff tinting can't give, and RimWorld has no brush material. All six share `LeanTo_LeanToBase`.
- **The wood tier keeps its defNames and stats**, so lean-tos in existing saves are unchanged.
- **All tiers cost wood.** Brush costs a little so it isn't free cover; no hay or other farmed material, so every tier is buildable on day one.
- **No research** for any tier; the log tier is gated by cost and work only.
- **No deterioration.** Brush's drawbacks are low HP and high flammability.
- **Same rules everywhere else.** Placement, cover, "Slept outside" and "Slept on ground" behave identically for every tier. Any lean-to blocks any other on the same cells, so upgrading means deconstructing the old one first.

### Per-def insulation

- The insulation moves from the `LeanToCover.InsulationC` constant to a field on a new `CompProperties_LeanTo` (`insulationC`), set per def. The base keeps 5 as the default. A child def's `comps` items add to the parent's, so brush and log replace the list with `<comps Inherit="False">` and their own `CompProperties_LeanTo` (ticket 10).
- The thought postfix, both StatParts and the inspect line read the insulation of the lean-to on the pawn's cell (`LeanToAt`), against cold and heat alike, as in 0.1.0.
- Switching the comp's properties class saves nothing new: the comp still has no `PostExposeData`, so saves stay as they are.

### Architect menu

- Two `DesignatorDropdownGroupDef`s, one per size, each listing brush, wood and log. Architect > Furniture shows two buttons where 0.1.0 showed two entries. uiOrder stays 2005 (1x2) and 2006 (2x2) for all members.

### Snow overlay

- **Visual only.** Snow adds no insulation.
- **Two levels** (decided 2026-12-08): none, light and heavy. The level is set by the deepest snow (`map.snowGrid.GetDepth`) on any cell of the lean-to: light from 0.4, heavy from 0.75, which is vanilla's thick-snow boundary (`WeatherBuildupUtility.GetBuildupCategory`, checked in 1.7.5031: `depth < 0.75` is Medium, otherwise Thick). Snow progresses and regresses: heavy melts to light, then to none.
- Checked on a rare tick (`tickerType` Rare on the base def). The comp keeps a transient level, not saved and recomputed on spawn; when the level changes it marks the lean-to's map mesh dirty so the overlay prints, swaps or clears. The overlay prints with the building, just above its altitude.
- **One overlay set per tier and size, two levels each**: `Things/Building/Furniture/LeanTo/Snow/<TierTex>Snow_Light_<view>` and `<TierTex>Snow_Heavy_<view>`, `_south`, `_north` and `_east`, where TierTex is `LeanTo`, `WideLeanTo`, `BrushLeanTo`, `WideBrushLeanTo`, `LogLeanTo` or `WideLogLeanTo`: 36 textures. The tiers no longer share an overlay: the shared one had to be clipped to the intersection of all three roofs, which left a bare strip along the eave and stopped the east surface 6 px short of the foot end. Each overlay is clipped only to its own tier's roof. `SnowOverlays` builds the graphics at startup per lean-to def, naming the textures from the def's `graphicData.texPath`; the comp holds no graphic.
- Light is patchy drifts, heavy a smooth blanket (candidates B and A in `artwork/lean-to/draw_snow.py`).

### Artwork

Same object contract and process as "Artwork" above, per tier:

| Tier | Identity and materials |
| --- | --- |
| Brush | Leafy boughs and brush laid over two or three thin poles; ragged green-brown edge, visibly flimsier than wood. |
| Wood | Approved design F, unchanged. |
| Log | Split logs laid side by side as the roof on stout poles; heavier contour, bark ends visible, reads as sturdier. |

- Textures: `BrushLeanTo_*`, `WideBrushLeanTo_*`, `LogLeanTo_*`, `WideLogLeanTo_*`, `_north`, `_east`, `_south`, 12 new, sizes as in the Textures table. All three tiers share design F's silhouette so the snow overlay fits.
- Snow overlay: white snow with a cool blue shadow, matching vanilla snow, only on the roof's upper surface and clipped to that tier's own roof, reaching the eave line and the east foot end and leaving about 1 px of the ink outline visible; transparent elsewhere.
- Review sheet at map zoom: all three tiers side by side over a sleeping spot, a bedroll and a bed, on soil and on snow, with and without the overlay.

### Testing

- Insulation per tier: at 2°C below cold comfort brush removes "Slept in the cold" and at 4°C below it doesn't; at 7°C below log removes it and at 9°C below it doesn't. Same for heat. The stat line shows each tier's value.
- Placement: every tier on every tier is rejected; each tier over a bed of its size works.
- Snow: depth 0.5 shows the light overlay and 1 the heavy one, each from its own tier's and size's textures; back down to 0.5 returns to light and to 0 clears, each within a rare tick; 0.4 and 0.75 on one cell alone cross the thresholds. Visual check by screenshot.
- Save: an 0.1.0 save with wood lean-tos loads with no errors and the lean-tos keep working.
- Perf: the per-def lookup adds nothing measurable to the existing budgets; the rare tick over 100 lean-tos stays under the perf budget.

## Compatibility

- RimWorld 1.7 only. Harmony required. No DLC required.
- Ideology: the `SleptInRoomWithSlave` check stops on outdoor rooms, and a lean-to doesn't change rooms, so there's no interaction.
- Biotech genes keep working: the postfix recomputes the cold threshold with gene offsets, as vanilla does.
- Modded beds work if they are `Building_Bed` with a 1x2 or 2x2 footprint. Other sizes can still be slept under if a pawn's cell is covered, but placement over them is blocked.
- Other mods that patch `ApplyBedThoughts`, such as Big Bed Buff (Workshop 3201556342) and VFE Classical, need a check that both run together. Bed-insulation mods such as Soft Warm Beds and Slept in the Cold Rework may stack warmth or change the cold thought. Camping Tent needs a check that a lean-to inside a tent changes nothing.
- Removing the mod from a save: lean-tos become missing defs and are dropped; beds, sleepers and the rest of the map are unharmed. No saved state of its own (no `ExposeData`, game, map or saved thing-comp data, hediffs or thought defs; the patches change only in-memory defs), and since ticket 09 a saved lean-to is a vanilla `Building`, so the save names no Lean-To class. The log is not a single warning: vanilla itself logs 5 errors per building whose def is missing (could not load the ThingDef reference, a `Thing.ExposeData` NullReferenceException, then load-ID registration, cross-ref and spawn errors from the same null def), plus a duplicate thing-ID error for each such building after the first: 11 errors in 8 distinct messages for one lean-to and one wide lean-to. That is the floor for any building whose def is missing and is what Lean-To now logs (ticket 09). Lean-tos saved before ticket 09 are `LeanTo.Building_LeanTo` and log one extra "Could not find class" each if the mod is later removed.
- Results (ticket 07, 2026-12-06, sets `bigbedbuff` and `vfe-classical` in `DevTests/devtests.json`):
  - Big Bed Buff (transpiler on `ApplyBedThoughts`): works, no stacking or clash. Its inserted `UpdateThought` adds its own bed mood buff before our postfix; ours touches only `SleptOutside` and `SleptInCold`. `leanto-sleep` (4 cases) and `leanto-warmth` (5 cases) pass with both loaded and the log has no errors. Those cases sleep on spots and ground, so Big Bed Buff's bed path was not exercised.
  - VFE Classical (postfix `TellBedAboutThoughts` on `ApplyBedThoughts`, with Vanilla Expanded Framework): works, no clash. It only notifies the bed's comps; same two batches pass, log clean.
  - Soft Warm Beds and Camping Tent: pending. Not installed, and testing needs the user to subscribe to them.
- Timing (50 covered sleepers, Stopwatch): StatPart adds 0.009 ms to a 50-read pass, the postfix 0.00068 ms per call (0.034 ms for 50 wake-ups), a cover lookup 0.00009 ms. The per-cell thing scan is fast enough; no map grid.

## Translation

- English, Simplified Chinese and Russian at release. `translation.json` uses prefix `LeanTo_` with the hardcoded-text check on.
- Def text (labels, descriptions) is in the defs. C# text (the stat breakdown line, inspect line and placement messages) goes through `Translate()`.

## Testing seams

Use the shared harness in `E:/Coding/Rimworld/RimWorldDevTests`, with this mod's cases in `DevTests/`. Read the harness agent guide and its `beds` and `placement` recipes first.

- **Thoughts**: a colonist asleep outdoors on a sleeping spot, a bedroll and bare ground, each with and without a lean-to. Check `SleptOutside` and `SleptOnGround` after waking. Expected: the lean-to removes only `SleptOutside`.
- **Cold**: set the temperature 3°C below the pawn's cold comfort. Expected: `SleptInCold` without a lean-to and none with one. At 7°C below, both get it.
- **Hypothermia**: the stat breakdown shows -5°C only while asleep under cover. Hypothermia severity rises more slowly under cover at the same temperature.
- **Heat**: the max breakdown shows +5°C only while asleep under cover; `SleptInHeat` at 3°C above heat comfort without a lean-to only, at 7°C above both.
- **Placement**: over a 1x2 and a 2x2 bed in all four rotations; a bed built under a standing lean-to; partial overlap, wall and lean-to on lean-to rejected; the bed and lean-to both survive in either build order; reinstalling works.
- **Wild pawns and animals**: no errors; animals get insulation only.
- **Perf**: `perf.*` cases timing the StatPart across many pawns, and the postfix per call, plus the harness `perf` batch. `release-check` fails without them.
- **Save**: add the mod to an existing save, then remove it, with no errors beyond what vanilla logs for a missing building def (`tools/removal-check`; the floor is in "Compatibility").

## Release checklist

- Approved art for every view and both sizes, with an in-game review.
- Workshop preview and description (About.xml copy rerun through `unslop`).
- Simplified Chinese and Russian translations complete.
- Perf cases and the full harness run passed.
- README and CHANGELOG from the templates.
