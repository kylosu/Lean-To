# 11: Brush and log lean-to defs

Type: build
Status: done
Blocked by: 10
Recommended model: sonnet

## What to build

From the [spec](../spec.md), section "Variants and snow" > "Tiers" and "Architect menu":

- Four new defs on `LeanTo_LeanToBase`: `LeanTo_BrushLeanTo`, `LeanTo_WideBrushLeanTo`, `LeanTo_LogLeanTo` and `LeanTo_WideLogLeanTo`, with the cost, work, HP, insulation and flammability from the tiers table. Labels and descriptions say what each tier is ("brush lean-to", "log lean-to" and the wide versions).
- Two `DesignatorDropdownGroupDef`s, one per size, holding brush, wood and log.
- Placeholder art: point the new defs at the wood textures, tinted with `color` so they can be told apart, until tickets 12 and 13.
- Leave the wood defs' defNames and stats unchanged.
- Extend the DevTests: warmth thresholds per tier (cold and heat), and placement with each tier over each bed size and over every other tier.

## Done when

- The build and translation check pass. New def text is in English; Simplified Chinese and Russian DefInjected entries are left for ticket 16 and show up in `rwt status`.
- Architect > Furniture shows two dropdown buttons, each with three tiers in order brush, wood, log.
- Brush: "Slept in the cold" is removed at 2°C below cold comfort but not at 4°C. Log: removed at 7°C but not at 9°C. Same for heat. The stat line shows -3°C and -8°C.
- Any tier over any other tier is rejected; each tier over a bed of its size is allowed.
- The existing batches still pass.

## Comments

Done 2026-12-08.

- Four defs on `LeanTo_LeanToBase` (brush and log, both sizes) with the spec's cost, work, HP, flammability and `<comps Inherit="False">` insulation (3 and 8 C); labels and descriptions in the defs. Two `DesignatorDropdownGroupDef`s (`LeanTo_LeanToGroup`, `LeanTo_WideLeanToGroup`); the wood defs gained only `designatorDropdown`, defNames and stats unchanged. Order brush, wood, log comes from the defs' file order (equal uiOrder). Placeholder art: the wood textures tinted by `color` (brush green, log brown).
- Build and translation check pass; `rwtranslate status` shows 10 untranslated per language (4 labels, 4 descriptions, 2 group labels) for ticket 16.
- New cases: warmth `brush-cold-thought`, `brush-heat-thought`, `log-cold-thought`, `log-heat-thought` (1 C either side of the tier's insulation: 2 / 4 C and 7 / 9 C; stat line -3 and -8 on the cold ones); placement `tier-defs`, `tier-dropdowns`, `tier-over-tier` (all 36 pairs), `tier-over-beds` (each tier over a bed of its size, 4 rotations). `Thought` and `LeanToKit.SpawnLeanTo` take a def.
- The first placement run, 20261208-152504-leanto-placement-s1-ce848919, failed `tier-over-tier` (13/14): the same def over itself gets vanilla's "Identical thing already exists here." not the lean-to message, as the existing rejects case already allows. Test corrected (an identical def needs only a rejection), no mod change.
- Runs, seed 1, default set unless named: `leanto-placement` 20261208-152550-leanto-placement-s1-ee75f8e8 14/14; `leanto-warmth` 20261208-152607-leanto-warmth-s1-e4bc8718 11/11; `leanto-sleep` 20261208-153117-leanto-sleep-s1-52c0542f 4/4; `leanto-warmth-genes` (biotech) 20261208-153156-leanto-warmth-genes-s1-b6f8d79c 1/1; `leanto-saves` 20261208-153230-leanto-saves-s1-c4488f3b 2/2; `leanto-perf` 20261208-153316-leanto-perf-s1-ada7a55d 3/3. No startup errors naming LeanTo. Session closed.
- The Architect check is the resolved designator tree (`tier-dropdowns`): two `Designator_Dropdown`s with the tiers in order and no loose lean-to entries. Not checked by screenshot.
- In a worktree the DevTests csproj needs `-p:RimWorldDevTestsProps=E:/Coding/Rimworld/RimWorldDevTests/RimWorldDevTests.props`.
