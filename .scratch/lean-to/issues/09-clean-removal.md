# 09: Clean removal from a save

Type: build
Status: ready-for-agent
Blocked by: none
Recommended model: opus

## What to build

Ticket 07's removal check found that loading a save after Lean-To is removed logs 10 errors, not only the missing-def warning the spec expects (spec "Compatibility": "lean-tos become missing defs and are dropped"). Each saved lean-to is stored as `<thing Class="LeanTo.Building_LeanTo">`. Without the mod, the game cannot resolve that class. It logs "Could not find class", "Could not load reference to ThingDef", a `Thing.ExposeData` NullReferenceException, a load-ID registration exception, "Could not resolve cross refs" and "Exception spawning loaded thing null". Both lean-tos are dropped and nothing else is harmed. Details and run ids are in ticket 07's Comments.

- Make a saved lean-to name no class of this mod. A likely route: `thingClass` `Building`, the inspect line from a comp (`CompProperties` with a `LeanTo` comp class that saves nothing), and the cover check keyed on the def through a `DefModExtension` or a cached def set instead of `is Building_LeanTo`. Check in the installed game source what a missing def plus a vanilla class actually logs, and find whether a comp class is written to saves.
- If vanilla itself logs more than a warning for any building whose def is missing, record that as the floor and get as close to it as possible.
- Existing saves made with the current build must still load with the mod present: lean-tos saved as `LeanTo.Building_LeanTo` must keep working. Keep the class as a thin compatibility subclass, or convert on load.

## Done when

- The build succeeds and the translation check passes.
- `tools/removal-check` on a save from the new build logs only what vanilla logs for a missing building def. The log lines are recorded under Comments.
- A save from the previous build (`Building_LeanTo`) loads with the mod present, and its lean-tos still give cover.
- `leanto-sleep`, `leanto-warmth`, `leanto-placement` and `leanto-saves` pass. Perf cases are rerun if the cover check changed.

## Comments
