# 11: Brush and log lean-to defs

Type: build
Status: ready-for-agent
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
