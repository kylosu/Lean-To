using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorldDevTests;
using UnityEngine;
using Verse;

namespace LeanTo.DevTests;

/// <summary>
/// Ticket 14: the snow overlay. Reads the map mesh itself (the overlay's quads in each section's layers), so a case passes only when
/// the overlay is really printed, not when the comp merely says it should be.
/// </summary>
public sealed class SnowBatch : LeanToBatch
{
    private const string P = "leanto.snow.";
    private const string Shows = P + "shows-all-tiers-sizes-rotations", Threshold = P + "threshold", Clears = P + "clears-within-rare-tick",
        OnSpawn = P + "recomputed-on-spawn", Perf = P + "perf-rare-tick", Capture = P + "captures";
    private const double PerfBudgetMs = 0.5;   // one rare tick of all 100 lean-tos; each ticks once per 250 ticks, so this is under 0.002 ms/tick

    private static readonly string[] Small = { "LeanTo_BrushLeanTo", "LeanTo_LeanTo", "LeanTo_LogLeanTo" };
    private static readonly string[] Large = { "LeanTo_WideBrushLeanTo", "LeanTo_WideLeanTo", "LeanTo_WideLogLeanTo" };
    private static readonly Rot4[] Rots = { Rot4.North, Rot4.East, Rot4.South, Rot4.West };

    public override string Id => "leanto-snow";
    public override int RunAllOrder => 40;
    public override int SegmentCount => 1;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(Shows, Levels.Mechanical, "with snow depth 1 on their cells, all six defs in all four rotations flag snowy within a rare tick and print one overlay quad each"),
        new PlannedCase(Capture, Levels.Evidence, "one capture of all six defs in four rotations on snow, and one after the snow melts"),
        new PlannedCase(Threshold, Levels.Mechanical, "depth 0.39 on every cell shows nothing; 0.4 on one cell of the lean-to alone shows the overlay"),
        new PlannedCase(Clears, Levels.Mechanical, "snow set back to 0 clears the overlay within a rare tick"),
        new PlannedCase(OnSpawn, Levels.Mechanical, "a lean-to spawned on snow already flags snowy and prints the overlay, with no rare tick needed"),
        new PlannedCase(Perf, Levels.Mechanical, $"the rare tick of 100 lean-tos, half on snow, takes under {PerfBudgetMs} ms for the lot"),
    };

    // ---- the map mesh ----------------------------------------------------------------------------------------------------
    private static bool IsOverlay(Material m) => m != null && m.mainTexture != null && m.mainTexture.name.Contains("LeanToSnow");

    // Overlay quads in the sections touching `rect`; four vertices each.
    private static int OverlayQuads(Map map, CellRect rect)
    {
        var sections = Traverse.Create(map.mapDrawer).Field("sections").GetValue<Section[,]>();
        int verts = 0;
        foreach (var section in sections.Cast<Section>().Where(s => s.CellRect.Overlaps(rect)))
            foreach (var layer in Traverse.Create(section).Field("layers").GetValue<List<SectionLayer>>())
                foreach (var sub in layer.subMeshes)
                    if (!sub.disabled && IsOverlay(sub.material)) verts += sub.verts.Count;
        return verts / 4;
    }

    private static void SetDepth(Map map, CellRect rect, float depth)
    {
        foreach (var c in rect.Cells) map.snowGrid.SetDepth(c, depth);
    }

    // A rare tick reaches every thing once in 250 ticks; then the dirtied sections regenerate, as the next frame would do.
    private static IEnumerable<Wait> Settle(Map map)
    {
        yield return Wait.Ticks(251);
        map.mapDrawer.MapMeshDrawerUpdate_First();
        yield return Wait.Frames(2);
    }

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        var map = ctx.Map;
        Kit.RemoveStartingColonists(ctx);
        var area = LeanToKit.AreaAwayFromEdge(ctx, 34, 16);
        yield return Wait.Ticks(1);
        var spawned = new List<Thing>();
        var written = new List<string>();
        try
        {
            // Layout: the three 1x2 tiers on the left, the three 2x2 on the right, one row per tier, one column per rotation.
            var all = new List<(Thing t, CellRect rect)>();
            for (int tier = 0; tier < 3; tier++)
                for (int r = 0; r < 4; r++)
                    foreach (var (def, x0, step) in new[] { (Small[tier], 2, 3), (Large[tier], 16, 4) })
                    {
                        var cell = new IntVec3(area.minX + x0 + r * step, 0, area.minZ + 2 + tier * 4);
                        var t = PlacementKit.SpawnLeanTo(ctx, def, cell, Rots[r]);
                        spawned.Add(t);
                        all.Add((t, GenAdj.OccupiedRect(cell, Rots[r], t.def.Size)));
                    }
            var comps = all.Select(a => a.t.TryGetComp<CompLeanTo>()).ToList();
            var whole = area;
            foreach (var cell in whole.Cells) { map.terrainGrid.SetTerrain(cell, TerrainDefOf.Soil); map.snowGrid.SetDepth(cell, 0f); }
            map.mapDrawer.RegenerateEverythingNow();
            yield return Wait.Frames(2);

            // ---- shows -------------------------------------------------------------------------------------------------------
            var c = ctx.Begin(Shows);
            c.Step(OverlayQuads(map, whole) == 0 && comps.All(k => !k.Snowy), "no snow first: no overlay and nothing flagged snowy");
            foreach (var a in all) SetDepth(map, a.rect, 1f);
            foreach (var w in Settle(map)) yield return w;
            int quads = OverlayQuads(map, whole);
            c.Observe("snowy", $"{comps.Count(k => k.Snowy)} of {comps.Count}").Observe("overlayQuads", quads);
            c.Expect("snowy", "24 of 24").Expect("overlayQuads", "24");
            c.Step(comps.All(k => k.Snowy), "all 24 lean-tos flag snowy");
            c.Step(quads == all.Count, "the map mesh holds one overlay quad per lean-to");
            c.Conclude();

            // ---- captures: snowy, then melted -------------------------------------------------------------------------------------
            var cap = ctx.Begin(Capture);
            var hider = new Harmony("kylemhb.leanto.devtests.snow");
            hider.Patch(AccessTools.Method(typeof(UIRoot_Play), nameof(UIRoot_Play.UIRootOnGUI)), prefix: new HarmonyMethod(typeof(ShowcaseBatch), nameof(ShowcaseBatch.SkipUi)));
            var config = Traverse.Create(Find.CameraDriver).Field("config").GetValue<CameraMapConfig>();
            var savedRange = config.sizeRange;
            config.sizeRange = new FloatRange(1.5f, savedRange.max);
            Find.Selector.ClearSelection();
            TestCamera.Reset(false);
            ShowcaseBatch.SetNight(map, 12f);
            yield return Wait.Frames(6);
            try
            {
                foreach (var w in ShowcaseBatch.Shoot(ctx, "snow-on", whole.CenterVector3, written, 10f)) yield return w;
                foreach (var a in all) SetDepth(map, a.rect, 0f);
                foreach (var w in Settle(map)) yield return w;
                int after = OverlayQuads(map, whole);
                cap.Observe("quadsAfterMelt", after);
                foreach (var w in ShowcaseBatch.Shoot(ctx, "snow-melted", whole.CenterVector3, written, 10f)) yield return w;
                cap.Step(after == 0, "all 24 overlays clear within a rare tick of the snow going");
            }
            finally
            {
                config.sizeRange = savedRange;
                ShowcaseBatch.HideUi = false;
                hider.UnpatchAll("kylemhb.leanto.devtests.snow");
            }
            cap.Observe("files", string.Join(", ", written));
            cap.Step(written.Count == 2, $"{written.Count} of 2 captures were written");
            cap.Conclude();

            // ---- threshold: one wood lean-to alone ---------------------------------------------------------------------------------
            var th = ctx.Begin(Threshold);
            var test = all.First(a => a.t.def.defName == "LeanTo_LeanTo" && a.t.Rotation == Rot4.South);
            var testComp = test.t.TryGetComp<CompLeanTo>();
            SetDepth(map, test.rect, 0.39f);
            foreach (var w in Settle(map)) yield return w;
            th.Step(!testComp.Snowy && OverlayQuads(map, test.rect) == 0, "0.39 on every cell: no overlay");
            map.snowGrid.SetDepth(test.rect.Cells.Last(), 0.4f);
            foreach (var w in Settle(map)) yield return w;
            th.Observe("depths", string.Join(", ", test.rect.Cells.Select(k => map.snowGrid.GetDepth(k).ToString("0.00"))));
            th.Step(testComp.Snowy && OverlayQuads(map, test.rect) == 1, "0.4 on one cell alone: the overlay shows");
            th.Conclude();

            // ---- clears --------------------------------------------------------------------------------------------------------
            var cl = ctx.Begin(Clears);
            SetDepth(map, test.rect, 1f);
            foreach (var w in Settle(map)) yield return w;
            cl.Step(testComp.Snowy && OverlayQuads(map, test.rect) == 1, "snow depth 1: the overlay shows");
            SetDepth(map, test.rect, 0f);
            foreach (var w in Settle(map)) yield return w;
            cl.Observe("snowy", testComp.Snowy).Observe("quads", OverlayQuads(map, test.rect));
            cl.Step(!testComp.Snowy && OverlayQuads(map, test.rect) == 0, "snow depth 0: flag and overlay clear within a rare tick");
            cl.Conclude();

            // ---- recomputed on spawn -------------------------------------------------------------------------------------------
            var sp = ctx.Begin(OnSpawn);
            foreach (var t in spawned.Where(t => t is { Destroyed: false })) t.Destroy();
            spawned.Clear();
            var spot = new IntVec3(area.minX + 2, 0, area.minZ + 2);
            var rect = GenAdj.OccupiedRect(spot, Rot4.South, new IntVec2(1, 2));
            SetDepth(map, rect, 1f);
            var fresh = PlacementKit.SpawnLeanTo(ctx, "LeanTo_LeanTo", spot, Rot4.South);
            spawned.Add(fresh);
            map.mapDrawer.MapMeshDrawerUpdate_First();
            yield return Wait.Frames(2);
            sp.Observe("snowy", fresh.TryGetComp<CompLeanTo>().Snowy).Observe("quads", OverlayQuads(map, rect));
            sp.Step(fresh.TryGetComp<CompLeanTo>().Snowy && OverlayQuads(map, rect) == 1, "spawned on snow: flagged and printed at once");
            fresh.Destroy();
            spawned.Clear();
            SetDepth(map, rect, 0f);
            sp.Conclude();

            // ---- perf ----------------------------------------------------------------------------------------------------------
            var pf = ctx.Begin(Perf);
            var many = new List<CompLeanTo>();
            for (int i = 0; i < 100; i++)
            {
                var cell = new IntVec3(area.minX + 1 + i % 25, 0, area.minZ + 1 + i / 25 * 3);
                var t = PlacementKit.SpawnLeanTo(ctx, "LeanTo_LeanTo", cell, Rot4.South);
                spawned.Add(t);
                if (i % 2 == 0) SetDepth(map, GenAdj.OccupiedRect(cell, Rot4.South, t.def.Size), 1f);
                many.Add(t.TryGetComp<CompLeanTo>());
            }
            void Pass() { foreach (var k in many) k.CompTickRare(); }
            double ms = PerfTiming.MsPerCall(Pass, 200);
            pf.Observe("leanTos", many.Count).Observe("msPerPass", ms).Observe("msPerLeanTo", ms / many.Count)
                .Evidence($"{many.Count} lean-tos, half on snow, median of 5 rounds of 200 rare ticks: {CaseScope.Format(ms)} ms for all {many.Count}");
            pf.Expect("msPerPass", $"< {PerfBudgetMs}").Step(ms < PerfBudgetMs, $"one rare tick of {many.Count} lean-tos takes under {PerfBudgetMs} ms");
            pf.Conclude();
        }
        finally
        {
            foreach (var t in spawned.Where(t => t is { Destroyed: false })) t.Destroy();
        }
    }
}
