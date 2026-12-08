# 09: Clean removal from a save

Type: build
Status: done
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

Done 2026-12-08.

Change: the lean-tos are now `thingClass` `Building` with a `CompLeanTo` comp (plain `CompProperties`). The comp adds the inspect line and saves nothing; comps are rebuilt from the def on load and never named in a save (checked in the decompiled `ThingWithComps.InitializeComps`/`ExposeData`). Cover (`LeanToCover.IsCovered`) and the place worker's lean-to-on-lean-to check now key on the def through `LeanToCover.IsLeanTo`, a per-def flag array built on first use. `Building_LeanTo` stays as an empty subclass so older saves load; it no longer overrides `GetInspectString`, so their inspect line comes from the comp too. No new translation keys.

Vanilla floor, from the decompiled source and a control run: `ScribeExtractor.SaveableFromNode` creates the instance, then `Thing.ExposeData` reads `def.HasThingIDNumber` straight after the def lookup, so any thing whose def is missing throws, whatever its class. Control: the pre-change save with `Class="LeanTo.Building_LeanTo"` text-replaced by `Class="Building"` logged 11 errors in 8 distinct messages (the probe folds repeats into xN), none naming a Lean-To class. That is the floor; the spec's "only a missing-def warning" was never reachable, and the spec's Compatibility line now says so.

Removal log (`tools/removal-check`, Harmony + Core + probe, 600 ticks, beds and all five colonists kept, no lean-to left):
- Before, save from run 20261208-063510-leanto-saves-s1-ac48b22b (fixture `leanto-pre09.rws`): 13 errors in 10 distinct messages. Per lean-to: "Could not find class LeanTo.Building_LeanTo while resolving node thing", "Could not load reference to Verse.ThingDef named LeanTo_LeanTo" (and `LeanTo_WideLeanTo`), "SaveableFromNode exception: NullReferenceException at Thing.ExposeData"; then "Exception registering Verse.Thing ... unique load ID [excepted]" x2, "... unique thing ID -1: same key" x1, "Could not resolve cross refs" x2, "Exception spawning loaded thing null" x2.
- After, save from run 20261208-063824-leanto-saves-s1-146b805b (fixture `leanto-post09.rws`): 11 errors in 8 distinct messages, identical to the control: the same list without the two "Could not find class" lines, with `Verse.Building` in place of `Verse.Thing`. The probe's new check "no error names a Lean-To class" fails on the old save and passes on the new.

Old save with the mod present: `removal_check.py leanto-pre09.rws --with-leanto` (new flag; Harmony, Core, Lean-To at this build, probe) loaded it with 0 errors. Both lean-tos came back as `LeanTo.Building_LeanTo`, both sleepers on them were covered at load (`LeanToCover.IsCovered` true), and each inspect pane shows the line once. The fixtures are kept in the harness's own save-data folder, `E:\Coding\Templates\tools\rimworld-dev-tests\work\userdata\leanto\fixtures\` (with `leanto-floor-vanilla-class.rws`, the control).

Dev Tests, seed 1, default set, after the change: `leanto-sleep` 20261208-063804-leanto-sleep-s1-b2709aa9 (4 pass), `leanto-warmth` 20261208-063818-leanto-warmth-s1-5467d3ea (5 pass), `leanto-placement` 20261208-063822-leanto-placement-s1-16cb5be5 (10 pass), `leanto-saves` 20261208-063824-leanto-saves-s1-146b805b (2 pass), `leanto-perf` 20261208-063826-leanto-perf-s1-67678c97 (3 pass: stat part 0.00179 ms added per 50 reads, postfix 0.00792 ms per 50 wake-ups, 50 cover lookups 0.00095 ms). Shared `perf` batch, `--mods perf` (Dubs), after the lean-to-build merge: 20261208-064539-perf-s1-42c5dd20, pass, `perf.mod-tick` 0.0007 ms/tick over 1800 ticks (ticket 07: 0.0005). New case `leanto.saves.no-mod-class` failed first on the old build (run 20261208-063702-leanto-saves-s1-25f95da0) and passes now (`LeanTo_LeanTo=Verse.Building`, `LeanTo_WideLeanTo=Verse.Building`). `PlacementBatch` looks lean-tos up by def instead of `OfType<Building_LeanTo>`.

Left as is: lean-tos saved before this change stay `Building_LeanTo` (re-saving keeps the class) until rebuilt, so removing the mod from such a save logs one extra "Could not find class" per old lean-to. The mod has not been released, so only test saves have them. A minified lean-to from an old save is likewise still `Building_LeanTo` when reinstalled.
Done 2026-12-08.

Change: the lean-tos are now `thingClass` `Building` with a `CompLeanTo` comp (plain `CompProperties`). The comp adds the inspect line and saves nothing; comps are rebuilt from the def on load and never named in a save (checked in the decompiled `ThingWithComps.InitializeComps`/`ExposeData`). Cover (`LeanToCover.IsCovered`) and the place worker's lean-to-on-lean-to check now key on the def through `LeanToCover.IsLeanTo`, a per-def flag array built on first use. `Building_LeanTo` stays as an empty subclass so older saves load; it no longer overrides `GetInspectString`, so their inspect line comes from the comp too. No new translation keys.

Vanilla floor, from the decompiled source and a control run: `ScribeExtractor.SaveableFromNode` creates the instance, then `Thing.ExposeData` reads `def.HasThingIDNumber` straight after the def lookup, so any thing whose def is missing throws, whatever its class. Control: the pre-change save with `Class="LeanTo.Building_LeanTo"` text-replaced by `Class="Building"` logged 11 errors in 8 distinct messages (the probe folds repeats into xN), none naming a Lean-To class. That is the floor; the spec's "only a missing-def warning" was never reachable, and the spec's Compatibility line now says so.

Removal log (`tools/removal-check`, Harmony + Core + probe, 600 ticks, beds and all five colonists kept, no lean-to left):
- Before, save from run 20261208-063510-leanto-saves-s1-ac48b22b (fixture `leanto-pre09.rws`): 13 errors in 10 distinct messages. Per lean-to: "Could not find class LeanTo.Building_LeanTo while resolving node thing", "Could not load reference to Verse.ThingDef named LeanTo_LeanTo" (and `LeanTo_WideLeanTo`), "SaveableFromNode exception: NullReferenceException at Thing.ExposeData"; then "Exception registering Verse.Thing ... unique load ID [excepted]" x2, "... unique thing ID -1: same key" x1, "Could not resolve cross refs" x2, "Exception spawning loaded thing null" x2.
- After, save from run 20261208-063824-leanto-saves-s1-146b805b (fixture `leanto-post09.rws`): 11 errors in 8 distinct messages, identical to the control: the same list without the two "Could not find class" lines, with `Verse.Building` in place of `Verse.Thing`. The probe's new check "no error names a Lean-To class" fails on the old save and passes on the new.

Old save with the mod present: `removal_check.py leanto-pre09.rws --with-leanto` (new flag; Harmony, Core, Lean-To at this build, probe) loaded it with 0 errors. Both lean-tos came back as `LeanTo.Building_LeanTo`, both sleepers on them were covered at load (`LeanToCover.IsCovered` true), and each inspect pane shows the line once. The fixtures are kept in the harness's own save-data folder, `E:\Coding\Templates\tools\rimworld-dev-tests\work\userdata\leanto\fixtures\` (with `leanto-floor-vanilla-class.rws`, the control).

Dev Tests, seed 1, default set, after the change: `leanto-sleep` 20261208-063804-leanto-sleep-s1-b2709aa9 (4 pass), `leanto-warmth` 20261208-063818-leanto-warmth-s1-5467d3ea (5 pass), `leanto-placement` 20261208-063822-leanto-placement-s1-16cb5be5 (10 pass), `leanto-saves` 20261208-063824-leanto-saves-s1-146b805b (2 pass), `leanto-perf` 20261208-063826-leanto-perf-s1-67678c97 (3 pass: stat part 0.00179 ms added per 50 reads, postfix 0.00792 ms per 50 wake-ups, 50 cover lookups 0.00095 ms). Shared `perf` batch, `--mods perf` (Dubs), after the lean-to-build merge: 20261208-064539-perf-s1-42c5dd20, pass, `perf.mod-tick` 0.0007 ms/tick over 1800 ticks (ticket 07: 0.0005). New case `leanto.saves.no-mod-class` failed first on the old build (run 20261208-063702-leanto-saves-s1-25f95da0) and passes now (`LeanTo_LeanTo=Verse.Building`, `LeanTo_WideLeanTo=Verse.Building`). `PlacementBatch` looks lean-tos up by def instead of `OfType<Building_LeanTo>`.

Left as is: lean-tos saved before this change stay `Building_LeanTo` (re-saving keeps the class) until rebuilt, so removing the mod from such a save logs one extra "Could not find class" per old lean-to. The mod has not been released, so only test saves have them. A minified lean-to from an old save is likewise still `Building_LeanTo` when reinstalled.