using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorldDevTests;
using Verse;
using Verse.AI;

namespace LeanTo.DevTests;

/// <summary>Ticket 03: both lean-to sizes, the place worker over beds, build order and reinstall.</summary>
public sealed class PlacementBatch : LeanToBatch
{
    private const string P = "leanto.placement.";
    private const string Canary = P + "canary", Architect = P + "architect-order", Ground = P + "ground-all-rotations",
        OverBeds = P + "over-beds-all-rotations", Rejects = P + "rejects", BedUnder = P + "bed-built-under-lean-to",
        LeanOver = P + "lean-to-built-over-bed", RemoveBed = P + "bed-removed-lean-to-stays", Reinstall = P + "uninstall-reinstall",
        WideSleep = P + "wide-sleep", TierDefs = P + "tier-defs", TierDropdowns = P + "tier-dropdowns", TierOnTier = P + "tier-over-tier",
        TierOverBeds = P + "tier-over-beds";

    // Ticket 11: every tier of each size, in the order the Architect dropdown shows them, with the spec's cost, work, HP and flammability.
    private static readonly string[] Small = { "LeanTo_BrushLeanTo", "LeanTo_LeanTo", "LeanTo_LogLeanTo" };
    private static readonly string[] Large = { "LeanTo_WideBrushLeanTo", "LeanTo_WideLeanTo", "LeanTo_WideLogLeanTo" };
    private static readonly (string def, int wood, float work, float hp, float flam, float insulation)[] Tiers =
    {
        ("LeanTo_BrushLeanTo", 10, 250, 40, 1.4f, 3), ("LeanTo_LeanTo", 25, 600, 80, 1f, 5), ("LeanTo_LogLeanTo", 50, 1200, 160, 0.8f, 8),
        ("LeanTo_WideBrushLeanTo", 15, 400, 60, 1.4f, 3), ("LeanTo_WideLeanTo", 40, 900, 120, 1f, 5), ("LeanTo_WideLogLeanTo", 80, 1800, 240, 0.8f, 8),
    };

    private const string Lean = "LeanTo_LeanTo", Wide = "LeanTo_WideLeanTo";

    public override string Id => "leanto-placement";
    public override int RunAllOrder => 20;
    public override int SegmentCount => 1;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(Canary, Levels.Mechanical, "the wide lean-to is loaded: 2x2, 40 WoodLog, non-edifice, minifiable, no research; both sizes have the place worker"),
        new PlannedCase(Architect, Levels.Mechanical, "in Architect > Furniture both sizes come after the sleeping spots and before the beds"),
        new PlannedCase(Ground, Levels.PlayerWorkflow, "both sizes can be placed on empty ground in all four rotations"),
        new PlannedCase(OverBeds, Levels.PlayerWorkflow, "a lean-to is accepted over a sleeping spot, bedroll and wooden bed, a wide one over their double versions, as built bed, blueprint and frame, in all four rotations"),
        new PlannedCase(Rejects, Levels.PlayerWorkflow, "partial overlap, a wall, a mismatched rotation and lean-to on lean-to are rejected, with the mod's messages"),
        new PlannedCase(BedUnder, Levels.PlayerWorkflow, "a bed built by a colonist under a standing lean-to: both stand"),
        new PlannedCase(LeanOver, Levels.PlayerWorkflow, "a lean-to built by a colonist over a standing bed: both stand"),
        new PlannedCase(RemoveBed, Levels.PlayerWorkflow, "deconstructing the bed leaves the lean-to standing"),
        new PlannedCase(Reinstall, Levels.PlayerWorkflow, "a wide lean-to over a double bed is uninstalled and reinstalled over the bed by a colonist"),
        new PlannedCase(TierDefs, Levels.Mechanical, "the brush and log tiers of both sizes have the spec's wood cost, work, hit points, flammability and insulation, no research, the place worker; wood is unchanged"),
        new PlannedCase(TierDropdowns, Levels.Mechanical, "Architect > Furniture has two dropdown buttons (lean-to, wide lean-to), each holding brush, wood and log in that order"),
        new PlannedCase(TierOnTier, Levels.PlayerWorkflow, "every tier of either size is rejected over a standing lean-to of any tier, with the lean-to message"),
        new PlannedCase(TierOverBeds, Levels.PlayerWorkflow, "each tier is accepted over a built bed of its size (bed or double bed) in every rotation"),
        new PlannedCase(WideSleep, Levels.PlayerWorkflow, "asleep in a double bed under a wide lean-to: no Slept outside, no Slept on ground; an open double bed gives Slept outside"),
    };

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        var map = ctx.Map;
        Kit.RemoveStartingColonists(ctx);
        var area = LeanToKit.AreaAwayFromEdge(ctx, 24, 14);
        yield return Wait.Ticks(1);
        int z = area.CenterCell.z;
        var fixture = new IntVec3(area.minX + 3, 0, z);          // placement checks are made here, one fixture at a time
        var fixtureZone = CellRect.CenteredOn(fixture, 3);

        // ---- canary --------------------------------------------------------------------------------------------------------
        var c = ctx.Begin(Canary);
        var wide = Kit.DefOrNull(Wide);
        var lean = Kit.DefOrNull(Lean);
        c.Step(wide != null, "the wide lean-to def is loaded");
        if (wide != null)
        {
            c.Expect("size", "(2,2)").Observe("size", wide.Size.ToString());
            c.Step(wide.Size == new IntVec2(2, 2), "it is 2x2");
            var cost = wide.costList?.FirstOrDefault();
            c.Expect("cost", "40 WoodLog").Observe("cost", cost == null ? "none" : $"{cost.count} {cost.thingDef.defName}");
            c.Step(wide.costList?.Count == 1 && cost.thingDef == ThingDefOf.WoodLog && cost.count == 40, "it costs 40 wood logs");
            c.Step(!wide.building.isEdifice, "it is not an edifice");
            c.Step(wide.Minifiable, "it can be uninstalled");
            c.Step(wide.researchPrerequisites == null || wide.researchPrerequisites.Count == 0, "it needs no research");
            c.Step(wide.GetStatValueAbstract(StatDefOf.WorkToBuild) == 900 && wide.GetStatValueAbstract(StatDefOf.MaxHitPoints) == 120, "work 900, 120 hit points");
            c.Step(wide.PlaceWorkers?.Any(w => w.GetType().Name == "PlaceWorker_LeanTo") == true, "it has the lean-to place worker");
        }
        c.Step(lean != null && lean.Minifiable, "the lean-to can be uninstalled");
        c.Step(lean?.PlaceWorkers?.Any(w => w.GetType().Name == "PlaceWorker_LeanTo") == true, "the lean-to has the lean-to place worker");
        c.Conclude();

        // ---- architect order -----------------------------------------------------------------------------------------------
        if (ctx.Applies(Architect))
        {
            var a = ctx.Begin(Architect);
            IEnumerable<Designator> Flat(IEnumerable<Designator> ds) => ds.SelectMany(d => d is Designator_Dropdown dd ? Flat(dd.Elements) : new[] { d });
            // The Architect tab sorts by each designator's Order (a def's uiOrder); the resolved list itself is unsorted.
            var order = Flat(DefDatabase<DesignationCategoryDef>.GetNamed("Furniture").AllResolvedDesignators)
                .OrderBy(d => d.Order).OfType<Designator_Build>().Select(d => d.PlacingDef.defName).ToList();
            int Pos(string n) => order.IndexOf(n);
            a.Observe("furniture", string.Join(", ", order.Take(14)));
            a.Expect("order", "sleeping spots < both lean-tos < beds");
            bool listed = Pos(Lean) >= 0 && Pos(Wide) >= 0;
            a.Step(listed, "both sizes are in Architect > Furniture");
            if (listed)
            {
                int lastSpot = new[] { "SleepingSpot", "DoubleSleepingSpot" }.Max(Pos);
                int firstBed = new[] { "Bed", "DoubleBed", "Bedroll", "BedrollDouble" }.Select(Pos).Where(p => p >= 0).DefaultIfEmpty(int.MaxValue).Min();
                a.Step(Pos(Lean) > lastSpot && Pos(Wide) > lastSpot, "both come after the sleeping spots");
                a.Step(Pos(Lean) < firstBed && Pos(Wide) < firstBed, "both come before the beds and bedrolls");
            }
            a.Conclude();
        }

        // ---- empty ground --------------------------------------------------------------------------------------------------
        if (ctx.Applies(Ground))
        {
            var g = ctx.Begin(Ground);
            PlacementKit.Clear(ctx, fixtureZone);
            var failures = new List<string>();
            foreach (var rot in PlacementKit.Rotations)
                foreach (var d in new[] { Lean, Wide })
                {
                    var r = PlacementKit.CanPlace(ctx, d, fixture, rot);
                    if (!r.Accepted) failures.Add($"{d} {rot}: {r.Reason}");
                }
            g.Expect("failures", "none").Observe("failures", failures.Count == 0 ? "none" : string.Join("; ", failures));
            g.Step(failures.Count == 0, "both sizes are accepted on empty ground facing north, east, south and west");
            g.Conclude();
        }

        // ---- over beds, every rotation ------------------------------------------------------------------------------------
        if (ctx.Applies(OverBeds))
        {
            var o = ctx.Begin(OverBeds);
            var failures = new List<string>();
            int checks = 0;
            foreach (var rot in PlacementKit.Rotations)
            {
                void Group(string[] beds, string lt)
                {
                    foreach (var bed in beds)
                    {
                        var kinds = new List<(string name, Func<Thing> make)>
                        {
                            ("built", () => PlacementKit.SpawnBed(ctx, bed, fixture, rot)),
                            ("blueprint", () => PlacementKit.SpawnBedBlueprint(ctx, bed, fixture, rot)),
                        };
                        if (Kit.Def(bed).frameDef != null) kinds.Add(("frame", () => PlacementKit.SpawnBedFrame(ctx, bed, fixture, rot)));
                        foreach (var (name, make) in kinds)
                        {
                            PlacementKit.Clear(ctx, fixtureZone);
                            var thing = make();
                            var r = PlacementKit.CanPlace(ctx, lt, fixture, rot);
                            checks++;
                            if (!r.Accepted) failures.Add($"{lt} over {name} {bed} {rot}: {r.Reason}");
                            // Facing the opposite way over the same cells is accepted too; an even footprint shifts a cell when it turns.
                            var bedRect = GenAdj.OccupiedRect(fixture, rot, Kit.Def(bed).Size);
                            var flipped = bedRect.Cells.FirstOrDefault(c => GenAdj.OccupiedRect(c, rot.Opposite, Kit.Def(lt).Size) == bedRect);
                            var rf = PlacementKit.CanPlace(ctx, lt, flipped, rot.Opposite);
                            checks++;
                            if (!rf.Accepted) failures.Add($"{lt} {rot.Opposite} over {name} {bed} {rot}: {rf.Reason}");
                        }
                    }
                }
                Group(PlacementKit.SingleBeds, Lean);
                Group(PlacementKit.DoubleBeds, Wide);
            }
            PlacementKit.Clear(ctx, fixtureZone);
            ctx.Setup($"Developer spawned each bed as a building, a blueprint and a frame at {fixture}, one at a time, and asked vanilla's placement check for the lean-to ({checks} checks)");
            o.Expect("failures", "none").Observe("failures", failures.Count == 0 ? "none" : string.Join("; ", failures.Take(6)) + (failures.Count > 6 ? $" (+{failures.Count - 6})" : ""));
            o.Observe("checks", checks.ToString());
            o.Step(failures.Count == 0, "the lean-to is accepted over every bed it matches, in every rotation");
            o.Conclude();
        }

        // ---- rejections ---------------------------------------------------------------------------------------------------
        if (ctx.Applies(Rejects))
        {
            var j = ctx.Begin(Rejects);
            string Msg(string key) => key.Translate().ToString();
            var seen = new Dictionary<string, string>();

            void Expect(string label, AcceptanceReport r, string messageKey)
            {
                seen[label] = PlacementKit.Describe(r);
                j.Observe(label, seen[label]);
                if (messageKey == null) j.Step(!r.Accepted && !string.IsNullOrEmpty(r.Reason), $"{label}: rejected with a message");
                else j.Step(!r.Accepted && r.Reason == Msg(messageKey) && !r.Reason.StartsWith("LeanTo_"), $"{label}: rejected with the lean-to's own translated message ({messageKey})");
            }

            // Partial overlap.
            PlacementKit.Clear(ctx, fixtureZone);
            PlacementKit.SpawnBed(ctx, "Bed", fixture, Rot4.South);
            Expect("partial: lean-to shifted one cell along a bed", PlacementKit.CanPlace(ctx, Lean, fixture + new IntVec3(0, 0, 1), Rot4.South), "LeanTo_PlacePartialBed");
            Expect("partial: wide lean-to over a 1x2 bed", PlacementKit.CanPlace(ctx, Wide, fixture, Rot4.South), "LeanTo_PlacePartialBed");
            PlacementKit.Clear(ctx, fixtureZone);
            PlacementKit.SpawnBed(ctx, "DoubleBed", fixture, Rot4.South);
            Expect("partial: lean-to over half of a double bed", PlacementKit.CanPlace(ctx, Lean, fixture, Rot4.South), "LeanTo_PlacePartialBed");

            // Wall.
            PlacementKit.Clear(ctx, fixtureZone);
            GenSpawn.Spawn(ThingMaker.MakeThing(ThingDefOf.Wall, ThingDefOf.WoodLog), fixture, map);
            Expect("wall: lean-to over a wall", PlacementKit.CanPlace(ctx, Lean, fixture, Rot4.South), null);
            Expect("wall: wide lean-to over a wall", PlacementKit.CanPlace(ctx, Wide, fixture, Rot4.North), null);
            PlacementKit.Clear(ctx, fixtureZone);

            // Mismatched rotation.
            foreach (var rot in PlacementKit.Rotations)
            {
                PlacementKit.Clear(ctx, fixtureZone);
                PlacementKit.SpawnBed(ctx, "Bed", fixture, rot);
                Expect($"rotation: lean-to {rot.Opposite} over a bed facing {rot}", PlacementKit.CanPlace(ctx, Lean, fixture, rot.Opposite), "LeanTo_PlaceWrongRotation");
                PlacementKit.Clear(ctx, fixtureZone);
                PlacementKit.SpawnBed(ctx, "DoubleBed", fixture, rot);
                for (int k = 1; k < 4; k++)
                    Expect($"rotation: wide lean-to {new Rot4((rot.AsInt + k) % 4)} over a double bed facing {rot}", PlacementKit.CanPlace(ctx, Wide, fixture, new Rot4((rot.AsInt + k) % 4)), "LeanTo_PlaceWrongRotation");
            }

            // Lean-to on lean-to.
            PlacementKit.Clear(ctx, fixtureZone);
            PlacementKit.SpawnLeanTo(ctx, Lean, fixture, Rot4.South);
            Expect("lean-to: identical lean-to on a standing one", PlacementKit.CanPlace(ctx, Lean, fixture, Rot4.South), null);
            Expect("lean-to: shifted lean-to on a standing one", PlacementKit.CanPlace(ctx, Lean, fixture + new IntVec3(0, 0, 1), Rot4.South), "LeanTo_PlaceOverLeanTo");
            Expect("lean-to: wide lean-to on a standing lean-to", PlacementKit.CanPlace(ctx, Wide, fixture, Rot4.South), "LeanTo_PlaceOverLeanTo");
            PlacementKit.Clear(ctx, fixtureZone);
            PlacementKit.SpawnBedBlueprint(ctx, Lean, fixture, Rot4.South);
            Expect("lean-to: shifted lean-to on a lean-to blueprint", PlacementKit.CanPlace(ctx, Lean, fixture + new IntVec3(0, 0, 1), Rot4.South), "LeanTo_PlaceOverLeanTo");
            PlacementKit.Clear(ctx, fixtureZone);

            var distinct = new[] { "partial: lean-to shifted one cell along a bed", "rotation: lean-to " + Rot4.North + " over a bed facing " + Rot4.South, "lean-to: shifted lean-to on a standing one" }
                .Where(seen.ContainsKey).Select(k => seen[k]).Distinct().Count();
            j.Step(distinct == 3, "partial overlap, rotation and lean-to on lean-to give three different messages");
            j.Conclude();
        }

        // ---- tiers (ticket 11) ---------------------------------------------------------------------------------------------
        if (ctx.Applies(TierDefs))
        {
            var t = ctx.Begin(TierDefs);
            foreach (var (name, wood, work, hp, flam, ins) in Tiers)
            {
                var d = Kit.DefOrNull(name);
                t.Step(d != null, $"{name} is loaded");
                if (d == null) continue;
                string got = $"{d.costList?.Count} cost lines, {d.costList?.FirstOrDefault()?.count} {d.costList?.FirstOrDefault()?.thingDef.defName}, work {d.GetStatValueAbstract(StatDefOf.WorkToBuild)}, hp {d.GetStatValueAbstract(StatDefOf.MaxHitPoints)}, flammability {d.GetStatValueAbstract(StatDefOf.Flammability)}, insulation {LeanToCover.Props(d)?.insulationC}";
                t.Expect(name, $"1 cost lines, {wood} WoodLog, work {work}, hp {hp}, flammability {flam}, insulation {ins}").Observe(name, got);
                t.Step(d.costList?.Count == 1 && d.costList[0].thingDef == ThingDefOf.WoodLog && d.costList[0].count == wood, $"{name} costs {wood} wood logs");
                t.Step(d.GetStatValueAbstract(StatDefOf.WorkToBuild) == work && d.GetStatValueAbstract(StatDefOf.MaxHitPoints) == hp, $"{name}: work {work}, {hp} hit points");
                t.Step(Kit.Near(d.GetStatValueAbstract(StatDefOf.Flammability), flam, 0.001f), $"{name}: flammability {flam}");
                t.Step(LeanToCover.Props(d)?.insulationC == ins, $"{name}: insulation {ins} C");
                t.Step(d.comps.Count(cp => cp is CompProperties_LeanTo) == 1, $"{name} has exactly one lean-to comp");
                t.Step(d.Minifiable && !d.building.isEdifice && (d.researchPrerequisites == null || d.researchPrerequisites.Count == 0), $"{name}: uninstallable, not an edifice, no research");
                t.Step(d.PlaceWorkers?.Any(w => w.GetType().Name == "PlaceWorker_LeanTo") == true, $"{name} has the lean-to place worker");
                t.Step(d.size == (Large.Contains(name) ? new IntVec2(2, 2) : new IntVec2(1, 2)), $"{name} has its size's footprint");
            }
            t.Conclude();
        }

        if (ctx.Applies(TierDropdowns))
        {
            var a = ctx.Begin(TierDropdowns);
            var furniture = DefDatabase<DesignationCategoryDef>.GetNamed("Furniture").AllResolvedDesignators;
            var drops = furniture.OfType<Designator_Dropdown>()
                .Select(dd => dd.Elements.OfType<Designator_Build>().Select(b => b.PlacingDef.defName).ToList())
                .Where(l => l.Any(n => n.StartsWith("LeanTo_"))).ToList();
            string Show(List<string> l) => string.Join(" > ", l);
            a.Expect("dropdowns", string.Join(" | ", new[] { Show(Small.ToList()), Show(Large.ToList()) }));
            a.Observe("dropdowns", string.Join(" | ", drops.Select(Show)));
            a.Step(drops.Count == 2, "two lean-to dropdown buttons");
            a.Step(drops.Any(l => l.SequenceEqual(Small)), "one holds brush, wood, log lean-to in that order");
            a.Step(drops.Any(l => l.SequenceEqual(Large)), "one holds brush, wood, log wide lean-to in that order");
            a.Step(!furniture.OfType<Designator_Build>().Any(b => b.PlacingDef.defName.StartsWith("LeanTo_")), "no lean-to also appears as a loose Furniture entry");
            a.Conclude();
        }

        if (ctx.Applies(TierOnTier))
        {
            var j = ctx.Begin(TierOnTier);
            var all = Small.Concat(Large).ToArray();
            var failures = new List<string>();
            string want = "LeanTo_PlaceOverLeanTo".Translate().ToString();
            foreach (var standing in all)
            {
                PlacementKit.Clear(ctx, fixtureZone);
                PlacementKit.SpawnLeanTo(ctx, standing, fixture, Rot4.South);
                foreach (var placing in all)
                {
                    var r = PlacementKit.CanPlace(ctx, placing, fixture, Rot4.South);
                    if (r.Accepted || (placing != standing && r.Reason != want)) failures.Add($"{placing} over {standing}: {PlacementKit.Describe(r)}");
                }
            }
            PlacementKit.Clear(ctx, fixtureZone);
            ctx.Setup($"Developer spawned each of the six lean-tos at {fixture} in turn and asked vanilla's placement check for all six over it ({all.Length * all.Length} checks)");
            j.Expect("failures", "none").Observe("failures", failures.Count == 0 ? "none" : string.Join("; ", failures.Take(6)));
            j.Step(failures.Count == 0, "every tier over every tier, same size or not, is rejected (the lean-to message, or vanilla's own for an identical def)");
            j.Conclude();
        }

        if (ctx.Applies(TierOverBeds))
        {
            var o = ctx.Begin(TierOverBeds);
            var failures = new List<string>();
            int checks = 0;
            foreach (var rot in PlacementKit.Rotations)
                foreach (var (bed, tiers) in new[] { ("Bed", Small), ("DoubleBed", Large) })
                    foreach (var tier in tiers)
                    {
                        PlacementKit.Clear(ctx, fixtureZone);
                        PlacementKit.SpawnBed(ctx, bed, fixture, rot);
                        var r = PlacementKit.CanPlace(ctx, tier, fixture, rot);
                        checks++;
                        if (!r.Accepted) failures.Add($"{tier} over {bed} {rot}: {r.Reason}");
                    }
            PlacementKit.Clear(ctx, fixtureZone);
            ctx.Setup($"Developer spawned a bed and a double bed at {fixture} in each rotation and asked vanilla's placement check for each tier of the matching size ({checks} checks)");
            o.Expect("failures", "none").Observe("failures", failures.Count == 0 ? "none" : string.Join("; ", failures.Take(6)));
            o.Step(failures.Count == 0, "each tier is accepted over a bed of its size in every rotation");
            o.Conclude();
        }

        // ---- real builds: bed under a lean-to, lean-to over a bed, removing the bed, reinstalling -------------------------
        bool builds = ctx.Applies(BedUnder) || ctx.Applies(LeanOver) || ctx.Applies(RemoveBed) || ctx.Applies(Reinstall);
        if (builds)
        {
            var origin = new IntVec3(area.minX + 9, 0, z);
            PlacementKit.Clear(ctx, fixtureZone);
            var cellA = origin;                                    // standing lean-to, bed blueprint
            var cellB = origin + new IntVec3(5, 0, 0);             // standing bed, lean-to blueprint
            var cellD = origin + new IntVec3(3, 0, 6);             // wide lean-to over a double bed, uninstall then reinstall
            var worker = Kit.Worker(ctx, origin + new IntVec3(5, 0, -4), WorkTypeDefOf.Construction, SkillDefOf.Construction);
            PlacementKit.ProvideWood(ctx, origin + new IntVec3(5, 0, -3), 450);
            PlacementKit.ProvideOtherCosts(ctx, origin + new IntVec3(5, 0, -3), Kit.Def("Bed"), ThingDefOf.WoodLog, 1);
            // A work-role mod (Work Roles, in the author's full list) answers GetPriority from its own roles and gave the builder
            // Construction 0, so it idled. The builder stands in for a colonist whose role includes building.
            if (worker.workSettings.GetPriority(WorkTypeDefOf.Construction) == 0)
                ctx.Setup("Another mod reports the builder's Construction priority as 0; a test-only postfix on Pawn_WorkSettings.GetPriority reports 1 for this pawn only");
            WorkPriorityOverride.Install(worker, WorkTypeDefOf.Construction);
            Traverse.Create(worker.workSettings).Field("workGiversDirty").SetValue(true);
            yield return Wait.Ticks(2);

            var leanA = PlacementKit.SpawnLeanTo(ctx, Lean, cellA, Rot4.South);
            var bedB = PlacementKit.SpawnBed(ctx, "Bed", cellB, Rot4.South);
            ctx.Setup($"Developer spawned a standing lean-to at {cellA} and a standing wooden bed at {cellB}; the blueprints and the building are real");

            // Bed built under the standing lean-to.
            var bedDef = Kit.Def("Bed");
            var okA = GenConstruct.CanPlaceBlueprintAt(bedDef, cellA, Rot4.South, map, false, null, null, ThingDefOf.WoodLog);
            if (okA.Accepted) GenConstruct.PlaceBlueprintForBuild(bedDef, cellA, map, Rot4.South, Faction.OfPlayer, ThingDefOf.WoodLog);
            // Lean-to built over the standing bed.
            var leanDef = Kit.Def(Lean);
            var okB = GenConstruct.CanPlaceBlueprintAt(leanDef, cellB, Rot4.South, map);
            if (okB.Accepted) GenConstruct.PlaceBlueprintForBuild(leanDef, cellB, map, Rot4.South, Faction.OfPlayer, null);

            Building_Bed BedAt(IntVec3 cell) => cell.GetThingList(map).OfType<Building_Bed>().FirstOrDefault();
            Building LeanAt(IntVec3 cell) => cell.GetThingList(map).OfType<Building>().FirstOrDefault(t => t.def.defName == Lean);

            // What stands on the bed's cell as the lean-to goes from blueprint to frame to building, so a lost bed shows when.
            var stages = new List<string>();
            string Signature() => string.Join("+", cellB.GetThingList(map).Where(t => t.def.category is ThingCategory.Building or ThingCategory.Ethereal).Select(t => t.def.defName).OrderBy(n => n));
            string last = null;
            // Only when the worker idles with work pending; in a vanilla game it never does, so nothing is ordered.
            int orders = 0;
            var prioritize = PlacementKit.PrioritizeWhenIdle(worker, area, () => orders++);
            Action track = () => { prioritize(); var sig = Signature(); if (sig != last) { stages.Add(sig); last = sig; } };
            var built = Wait.Until(() => BedAt(cellA) != null && LeanAt(cellB) != null, 14000, track);
            yield return built;
            // When the colonist leaves a job unfinished, the game's own verdict on each blueprint or frame says why.
            string Why(IntVec3 cell)
            {
                var parts = new List<string>();
                foreach (var t in cell.GetThingList(map).Where(t => t is Blueprint || t is Frame).ToList())
                {
                    JobFailReason.Clear();
                    bool can = GenConstruct.CanConstruct(t, worker, true, false);
                    var blocker = GenConstruct.FirstBlockingThing(t, worker);
                    string frame = t is Frame f ? $", materials {(f.IsCompleted() ? "complete" : "missing " + string.Join(", ", f.TotalMaterialCost().Where(c => f.ThingCountNeeded(c.thingDef) > 0).Select(c => $"{f.ThingCountNeeded(c.thingDef)} {c.thingDef.defName}")))}, work left {f.WorkLeft:F0}" : "";
                    parts.Add($"{t.def.defName}: can construct {can}{(JobFailReason.HaveReason ? " (" + JobFailReason.Reason + ")" : "")}, blocker {blocker?.def.defName ?? "none"}, forbidden {t.IsForbidden(worker)}{frame}");
                }
                return parts.Count == 0 ? "nothing pending" : string.Join("; ", parts);
            }
            if (built.TimedOut)
                ctx.Setup($"Build wait timed out; worker job {worker.CurJobDef?.defName ?? "none"}, construction priority {worker.workSettings?.GetPriority(WorkTypeDefOf.Construction)}, skill {worker.skills?.GetSkill(SkillDefOf.Construction)?.Level}; bed cell: {Why(cellA)}; lean-to cell: {Why(cellB)}");

            if (ctx.Applies(BedUnder))
            {
                var u = ctx.Begin(BedUnder);
                u.Subject(worker);
                if (Kit.Require(ctx, BedUnder, (okA.Accepted, "the bed blueprint was accepted over the standing lean-to: " + PlacementKit.Describe(okA))))
                {
                    u.Observe("bed", BedAt(cellA)?.ThingID ?? "none").Observe("lean-to", LeanAt(cellA)?.ThingID ?? "none");
                    u.Step(BedAt(cellA) != null, "the colonist finished the bed under the lean-to");
                    u.Step(LeanAt(cellA) != null && LeanAt(cellA).Spawned && LeanAt(cellA) == leanA, "the original lean-to is still standing");
                    u.Conclude();
                }
            }
            if (ctx.Applies(LeanOver))
            {
                var l = ctx.Begin(LeanOver);
                l.Subject(worker);
                if (Kit.Require(ctx, LeanOver, (okB.Accepted, "the lean-to blueprint was accepted over the standing bed: " + PlacementKit.Describe(okB))))
                {
                    l.Observe("bed", BedAt(cellB)?.ThingID ?? "none").Observe("lean-to", LeanAt(cellB)?.ThingID ?? "none").Observe("stages", string.Join(" > ", stages));
                    l.Step(LeanAt(cellB) != null, "the colonist finished the lean-to over the bed");
                    l.Step(BedAt(cellB) != null && BedAt(cellB) == bedB && bedB.Spawned, "the original bed is still standing");
                    l.Conclude();
                }
            }

            // Removing the bed leaves the lean-to.
            if (ctx.Applies(RemoveBed))
            {
                var rb = ctx.Begin(RemoveBed);
                var bed = BedAt(cellB);
                if (Kit.Require(ctx, RemoveBed, (bed != null && LeanAt(cellB) != null, "the bed and the lean-to stand together from the previous case")))
                {
                    map.designationManager.AddDesignation(new Designation(bed, DesignationDefOf.Deconstruct));
                    ctx.Setup("Developer designated the bed for deconstruction; the colonist does it");
                    var gone = Wait.Until(() => BedAt(cellB) == null, 8000, prioritize);
                    yield return gone;
                    rb.Step(!gone.TimedOut, "the colonist deconstructed the bed");
                    rb.Step(LeanAt(cellB) != null && LeanAt(cellB).Spawned, "the lean-to is still standing over the empty cell");
                    rb.Conclude();
                }
            }

            // Uninstall and reinstall a wide lean-to that sits over a double bed.
            if (ctx.Applies(Reinstall))
            {
                var ri = ctx.Begin(Reinstall);
                var doubleBed = PlacementKit.SpawnBed(ctx, "DoubleBed", cellD, Rot4.South);
                var wideLean = PlacementKit.SpawnLeanTo(ctx, Wide, cellD, Rot4.South);
                ctx.Setup($"Developer spawned a double bed and a wide lean-to at {cellD}; the uninstall and the reinstall are done by the colonist");
                map.designationManager.AddDesignation(new Designation(wideLean, DesignationDefOf.Uninstall));
                MinifiedThing MiniNear() => map.listerThings.AllThings.OfType<MinifiedThing>().FirstOrDefault(m => m.InnerThing?.def == wideLean.def);
                var mini = Wait.Until(() => MiniNear() != null, 8000, prioritize);
                yield return mini;
                ri.Step(!mini.TimedOut && !wideLean.Spawned, "the colonist uninstalled the wide lean-to into a minified item");
                var packed = MiniNear();
                if (Kit.Require(ctx, Reinstall, (packed != null, "an uninstalled wide lean-to exists")))
                {
                    var report = GenConstruct.CanPlaceBlueprintAt(wideLean.def, cellD, Rot4.South, map, false, packed, packed.InnerThing);
                    ri.Observe("reinstall check", PlacementKit.Describe(report)).Observe("cell", $"{cellD} on a {map.Size} map, area {area}");
                    ri.Step(report.Accepted && doubleBed.Spawned, "reinstalling over the double bed is accepted");
                    if (report.Accepted)
                    {
                        GenConstruct.PlaceBlueprintForInstall(packed, cellD, map, Rot4.South, Faction.OfPlayer);
                        var back = Wait.Until(() => LeanAtWide(map, cellD) != null, 12000, prioritize);
                        yield return back;
                        ri.Step(!back.TimedOut, "the colonist reinstalled the wide lean-to");
                        ri.Step(doubleBed.Spawned && LeanAtWide(map, cellD) != null, "the double bed and the wide lean-to stand together again");
                    }
                    ri.Conclude();
                }
            }
            WorkPriorityOverride.Remove();
            if (orders > 0)
                ctx.Setup($"The builder idled with work pending, so the test prioritized the job {orders} time(s), as the player's right-click Prioritize does");
        }

        // ---- a colonist asleep in a double bed under a wide lean-to --------------------------------------------------------
        if (ctx.Applies(WideSleep))
        {
            var s = ctx.Begin(WideSleep);
            var sleepZone = new IntVec3(area.minX + 3, 0, area.maxZ - 3);
            var openCell = sleepZone + new IntVec3(7, 0, 0);
            PlacementKit.Clear(ctx, CellRect.CenteredOn(sleepZone, 3));
            PlacementKit.Clear(ctx, CellRect.CenteredOn(openCell, 3));
            var coveredBed = (Building_Bed)PlacementKit.SpawnBed(ctx, "DoubleBed", sleepZone, Rot4.South);
            var openBed = (Building_Bed)PlacementKit.SpawnBed(ctx, "DoubleBed", openCell, Rot4.South);
            var accepted = PlacementKit.CanPlace(ctx, Wide, sleepZone, Rot4.South);
            PlacementKit.SpawnLeanTo(ctx, Wide, sleepZone, Rot4.South);
            var covered = LeanToKit.Sleeper(ctx, coveredBed.GetSleepingSlotPos(0));
            var open = LeanToKit.Sleeper(ctx, openBed.GetSleepingSlotPos(0));
            ctx.Setup("Each pawn is re-issued a real LayDown job on its double bed if it ends, food full, rest held at 30% until the sleep thoughts apply");
            var keeps = Kit.All(LeanToKit.KeepAsleep(covered, coveredBed, default), LeanToKit.KeepAsleep(open, openBed, default));
            var both = new[] { covered, open };
            var applied = Wait.Until(() => both.All(p => p.mindState.applyBedThoughtsOnLeave), 16000, keeps);
            yield return applied;
            foreach (var p in both)
            {
                p.needs.rest.CurLevel = 1f;
                for (int h = 0; h < 24; h++) p.timetable?.SetAssignment(h, TimeAssignmentDefOf.Anything);
            }
            var woke = Wait.Until(() => both.All(p => p.CurJobDef != JobDefOf.LayDown), 4000, () => { foreach (var p in both) if (p.needs.food != null) p.needs.food.CurLevelPercentage = 1f; });
            yield return woke;
            s.Subject(covered, open);
            if (Kit.Require(ctx, WideSleep, (accepted.Accepted, "the wide lean-to is accepted over the double bed: " + PlacementKit.Describe(accepted)),
                    (!applied.TimedOut && !woke.TimedOut, "both pawns fell asleep in their double beds, had the thoughts applied and woke")))
            {
                string Mem(Pawn p) => $"outside={LeanToKit.Copies(p, ThoughtDefOf.SleptOutside)} onGround={LeanToKit.Copies(p, ThoughtDefOf.SleptOnGround)}";
                s.Expect("covered", "outside=0 onGround=0").Expect("open", "outside=1 onGround=0");
                s.Observe("covered", Mem(covered)).Observe("open", Mem(open));
                s.Step(LeanToKit.Copies(open, ThoughtDefOf.SleptOutside) == 1 && LeanToKit.Copies(open, ThoughtDefOf.SleptOnGround) == 0, "without a lean-to a double-bed sleeper wakes with Slept outside and not Slept on ground");
                s.Step(LeanToKit.Copies(covered, ThoughtDefOf.SleptOutside) == 0, "under the wide lean-to there is no Slept outside");
                s.Step(LeanToKit.Copies(covered, ThoughtDefOf.SleptOnGround) == 0, "Slept on ground is untouched (a bed gives none)");
                s.Conclude();
            }
        }
    }

    private static Building LeanAtWide(Map map, IntVec3 cell) =>
        cell.GetThingList(map).OfType<Building>().FirstOrDefault(t => t.def.defName == Wide);
}
