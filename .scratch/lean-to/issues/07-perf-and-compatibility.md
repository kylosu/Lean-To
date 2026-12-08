# 07: Timing and compatibility checks

Type: build
Status: ready-for-agent
Blocked by: 02, 03
Recommended model: sonnet

## What to build

From the [spec](../spec.md), sections "Compatibility" and "Testing seams" (Perf, Save):

- `perf.*` cases timing the StatPart across many pawns and the postfix per call, and a run of the harness `perf` batch. If the covered-cell check is slow, switch to the map grid the spec describes.
- Compatibility runs with Big Bed Buff (Workshop 3201556342), VFE Classical, Soft Warm Beds and Camping Tent. Cover the thought and warmth cases, and record whether effects stack or clash.
- Add the mod to an existing save, then remove it.

## Done when

- The perf cases and the harness `perf` batch pass, and their results are recorded under Comments.
- Each compatibility mod has a result under Comments: works, works with a known stacking effect, or a conflict with a proposed fix. Any conflict that needs code has its own ticket.
- Adding and removing the mod logs nothing beyond the missing-def warning on removal.
- The spec's "Compatibility" section is updated with the results.

## Comments

Partly done 2026-12-06. Still ready-for-agent: the save add/remove check and two absent mods are pending (below).

Perf (new batch `leanto-perf`, `DevTests/PerfBatch.cs`; `ModHarness.PerfSetup` puts 50 sleepers under lean-tos for the shared batch). Situation: 50 colonists asleep under lean-tos, so every read takes the covered branch. Budgets are mine and not yet approved by the user, and deliberately loose: StatPart under 0.5 ms for one pass of 50 comfort-stat reads, postfix under 0.5 ms for 50 wake-ups in one hour, 50 cover lookups under 0.1 ms.
- Run 20261206-200707-leanto-perf-s1-527319e7, 3 pass / 0 fail. `perf.stat-part`: 0.0429 ms with the part, 0.0343 without, so 0.0086 ms added per 50-read pass (0.00017 ms per read). `perf.apply-bed-thoughts`: 0.00396 vs 0.00328 ms per call, 0.00068 ms added, 0.034 ms for 50 wake-ups. `perf.cover-lookup`: 0.0043 ms per 50 lookups.
- Shared `perf` batch, `--mods perf` (Dubs), run 20261206-200733-perf-s1-d0382c53, pass: `perf.mod-tick` 0.0005 ms/tick over 1800 ticks.
- The covered-cell check is a per-cell thing-list scan and is far under budget, so the map grid from the spec is not needed.

Compatibility (sets `bigbedbuff` and `vfe-classical` added to `devtests.json`; `leanto-sleep` and `leanto-warmth` run under each, seed 1, no log errors):
- Big Bed Buff: sleep 20261206-200753-leanto-sleep-s1-17233dad (4 pass), warmth 20261206-200805-leanto-warmth-s1-edb92533 (5 pass). Works, no stacking or clash: its transpiler adds its own bed buff inside the method, our postfix only removes `SleptOutside` and `SleptInCold`. The batches sleep on spots and ground, so its big-bed path was not exercised.
- VFE Classical with Vanilla Expanded Framework: sleep 20261206-200831-leanto-sleep-s1-90e419c8 (4 pass), warmth 20261206-200848-leanto-warmth-s1-a98395b6 (5 pass). Works, no clash. The `vfe-classical` set needs Core after `ludeon.rimworld` or the launcher refuses it.
- Soft Warm Beds and Camping Tent: PENDING. Not in the Workshop folder; the user needs to subscribe before they can be tested. Slept in the Cold Rework likewise.
- No conflicts, so no new tickets.

Save add/remove: NOT verified. The shared harness can't swap the mod list between loads (a run's set is fixed, and it has no load-an-existing-save mode; Loot Scavenging's `tools/removal-check` is a separate developer probe mod). Static check: the mod has no `ExposeData`, game, map or thing comps, hediffs or thought defs, and its patches change only in-memory defs, so the only saved item is the lean-to building, which vanilla drops with its missing-def warning. To close it, port Loot Scavenging's `tools/removal-check` (a new probe mod, so ask first) and check the log for anything beyond that warning.

Save remove check, 2026-12-06 (`tools/removal-check/`, ported from Loot Scavenging; new batch `leanto-saves` in `DevTests/SavesBatch.cs`). Run 20261206-204042-leanto-saves-s1-6cd91f99 (1 pass) saved a game with a lean-to over a Bed and a wide lean-to over a DoubleBed, a colonist asleep in each, and reloaded it with Lean-To active: both lean-tos and both sleepers came back. `removal_check.py` then loaded that save with only Harmony, Core and the probe, ran 600 ticks and quit (shared lease taken first, own save-data folder, no RimWorld running, probe removed afterwards). Result: the map loads, ticks and keeps both beds and all five colonists, but the log is NOT limited to a missing-def warning: 10 errors, 0 for anything but the two lean-to buildings. Each building logs "Could not find class LeanTo.Building_LeanTo while resolving node thing" and "Could not load reference to ThingDef named LeanTo_LeanTo" (or `LeanTo_WideLeanTo`), then a `Thing.ExposeData` NullReferenceException, "Exception registering Verse.Thing ... with unique load ID", "Could not resolve cross refs" and "Exception spawning loaded thing null" from `Map.FinalizeLoading`. The two buildings are dropped and nothing else is harmed. Cause: the saved `<thing Class="LeanTo.Building_LeanTo">` names our custom class, so vanilla cannot fall back to a plain Building the way it does for a def-only Building. Proposed fix, needing the author's go-ahead: make the lean-tos plain `Building` (`thingClass` Building) and put the inspect line in a `CompProperties`-free alternative such as a `StatPart` or an `InspectTabs`-less patch to `Building.GetInspectString`, so a save holds no mod class. Not done here; it changes how saves store the building, so it is a separate ticket.
- "Add to an existing save": the harness cannot make a save without Lean-To (its runner ships inside the mod), so this is covered only by the static argument above: the mod saves no state of its own, and adding it leaves a save unchanged.
- Still open from Done-when: Soft Warm Beds and Camping Tent (not installed), and the removal-log item, which fails as above until the building class is changed.
- 2026-12-08: the removal-log item is settled by ticket 09. A thing whose def is missing always throws in vanilla `Thing.ExposeData`, so "only a missing-def warning" was never reachable; since 09 the removal log matches the vanilla-class control (no error names a Lean-To class), and the spec's Compatibility section says so. Left for this ticket: Soft Warm Beds and Camping Tent, which need the author to subscribe to them (or drop them from Done-when).
