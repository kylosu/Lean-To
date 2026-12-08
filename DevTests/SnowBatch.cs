using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorldDevTests;
using UnityEngine;
using Verse;

namespace LeanTo.DevTests;

/// <summary>
/// Tickets 14 and 15: the snow overlay and its two levels. Reads the map mesh itself (the overlay quads in each section's layers and
/// the texture each quad uses), so a case passes only when the right overlay is really printed, not when the comp merely says so.
/// Light snow is from depth 0.4, heavy from 0.75 (vanilla's thick-snow boundary).
/// </summary>
public sealed class SnowBatch : LeanToBatch
{
    private const string P = "leanto.snow.";
    private const string Light = P + "light-all-tiers-sizes-rotations", Heavy = P + "heavy-all-tiers-sizes-rotations",
        Regresses = P + "regresses-heavy-light-none", Threshold = P + "thresholds", OnSpawn = P + "recomputed-on-spawn",
        Perf = P + "perf-rare-tick", Capture = P + "captures";
    private const double PerfBudgetMs = 0.5;   // one rare tick of all 100 lean-tos; each ticks once per 250 ticks, so this is under 0.002 ms/tick

    private static readonly string[] Small = { "LeanTo_BrushLeanTo", "LeanTo_LeanTo", "LeanTo_LogLeanTo" };
    private static readonly string[] Large = { "LeanTo_WideBrushLeanTo", "LeanTo_WideLeanTo", "LeanTo_WideLogLeanTo" };
    // The overlay texture stem of each def is its own texture's name plus "Snow_<Level>": one set per tier and size.
    private static readonly string[] SmallTex = { "BrushLeanTo", "LeanTo", "LogLeanTo" };
    private static readonly string[] LargeTex = { "WideBrushLeanTo", "WideLeanTo", "WideLogLeanTo" };
    private static readonly Rot4[] Rots = { Rot4.North, Rot4.East, Rot4.South, Rot4.West };

    public override string Id => "leanto-snow";
    public override int RunAllOrder => 40;
    public override int SegmentCount => 1;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(Light, Levels.Mechanical, "with snow depth 0.5 on their cells, all six defs in all four rotations flag light snow within a rare tick and print one light overlay quad each, from that def's own textures"),
        new PlannedCase(Heavy, Levels.Mechanical, "with snow depth 1 they flag heavy snow and print the heavy overlay instead, from that def's own textures"),
        new PlannedCase(Regresses, Levels.Mechanical, "from heavy, depth 0.5 returns to the light overlay and depth 0 clears it, each within a rare tick"),
        new PlannedCase(Capture, Levels.Evidence, "one capture of all six defs in four rotations on snow, light and heavy mixed so each tier and size shows both, and one after the snow melts"),
        new PlannedCase(Threshold, Levels.Mechanical, "0.39 on every cell shows nothing; 0.4 on one cell alone shows light; 0.74 on every cell is still light; 0.75 on one cell alone shows heavy"),
        new PlannedCase(OnSpawn, Levels.Mechanical, "a lean-to spawned on deep snow already flags heavy and prints the heavy overlay, with no rare tick needed"),
        new PlannedCase(Perf, Levels.Mechanical, $"the rare tick of 100 lean-tos, half on snow, takes under {PerfBudgetMs} ms for the lot"),
    };

    // ---- the map mesh ----------------------------------------------------------------------------------------------------
    private static bool IsOverlay(Material m) => m != null && m.mainTexture != null && m.mainTexture.name.Contains("LeanToSnow");

    // Overlay quads (four vertices each) per texture name, in the sections touching `rect`.
    private static Dictionary<string, int> OverlayTextures(Map map, CellRect rect)
    {
        var sections = Traverse.Create(map.mapDrawer).Field("sections").GetValue<Section[,]>();
        var verts = new Dictionary<string, int>();
        foreach (var section in sections.Cast<Section>().Where(s => s.CellRect.Overlaps(rect)))
            foreach (var layer in Traverse.Create(section).Field("layers").GetValue<List<SectionLayer>>())
                foreach (var sub in layer.subMeshes)
                    if (!sub.disabled && sub.verts.Count > 0 && IsOverlay(sub.material))
                        verts[sub.material.mainTexture.name] = verts.GetValueOrDefault(sub.material.mainTexture.name) + sub.verts.Count;
        return verts.ToDictionary(kv => kv.Key, kv => kv.Value / 4);
    }

    private static int OverlayQuads(Map map, CellRect rect) => OverlayTextures(map, rect).Values.Sum();

    private static string View(Rot4 rot) => rot == Rot4.North ? "north" : rot == Rot4.South ? "south" : "east";

    private static string TexName(string tex, string level, Rot4 rot) => $"{tex}Snow_{level}_{View(rot)}";

    private static string DefTex(string defName)
    {
        int i = System.Array.IndexOf(Small, defName);
        return i >= 0 ? SmallTex[i] : LargeTex[System.Array.IndexOf(Large, defName)];
    }

    // The textures all the given lean-tos should use at `level`, with how many quads each should print (west shares east's).
    private static Dictionary<string, int> Expected(IEnumerable<(string def, Rot4 rot, string level)> items)
    {
        var d = new Dictionary<string, int>();
        foreach (var (def, rot, level) in items)
        {
            var n = TexName(DefTex(def), level, rot);
            d[n] = d.GetValueOrDefault(n) + 1;
        }
        return d;
    }

    private static bool Same(Dictionary<string, int> a, Dictionary<string, int> b) =>
        a.Count == b.Count && a.All(kv => b.TryGetValue(kv.Key, out var v) && v == kv.Value);

    private static string Show(Dictionary<string, int> d) => string.Join(", ", d.OrderBy(kv => kv.Key).Select(kv => $"{kv.Key}x{kv.Value}"));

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

            var items = all.Select(a => (def: a.t.def.defName, rot: a.t.Rotation)).ToList();
            Dictionary<string, int> Want(string level) => Expected(items.Select(i => (i.def, i.rot, level)));
            bool AllAt(CompLeanTo.SnowLevel level) => comps.All(k => k.Level == level);

            // ---- light ---------------------------------------------------------------------------------------------------------
            var c = ctx.Begin(Light);
            c.Step(OverlayQuads(map, whole) == 0 && AllAt(CompLeanTo.SnowLevel.None), "no snow first: no overlay and nothing flagged");
            foreach (var a in all) SetDepth(map, a.rect, 0.5f);
            foreach (var w in Settle(map)) yield return w;
            var got = OverlayTextures(map, whole);
            c.Observe("levels", string.Join(", ", comps.GroupBy(k => k.Level).Select(g => $"{g.Key} {g.Count()}"))).Observe("textures", Show(got));
            c.Expect("overlayQuads", "24");
            c.Observe("overlayQuads", got.Values.Sum());
            c.Step(AllAt(CompLeanTo.SnowLevel.Light), "all 24 lean-tos flag light snow at depth 0.5");
            c.Step(Same(got, Want("Light")), "the map mesh holds one light overlay quad per lean-to, each from its own tier's and size's texture");
            c.Conclude();

            // ---- heavy ---------------------------------------------------------------------------------------------------------
            var hv = ctx.Begin(Heavy);
            foreach (var a in all) SetDepth(map, a.rect, 1f);
            foreach (var w in Settle(map)) yield return w;
            got = OverlayTextures(map, whole);
            hv.Observe("levels", string.Join(", ", comps.GroupBy(k => k.Level).Select(g => $"{g.Key} {g.Count()}"))).Observe("textures", Show(got));
            hv.Observe("overlayQuads", got.Values.Sum()).Expect("overlayQuads", "24");
            hv.Step(AllAt(CompLeanTo.SnowLevel.Heavy), "all 24 lean-tos flag heavy snow at depth 1");
            hv.Step(Same(got, Want("Heavy")), "the map mesh holds one heavy overlay quad per lean-to, each from its own tier's and size's texture, and no light one");
            hv.Conclude();

            // ---- captures: light and heavy mixed, then melted ----------------------------------------------------------------------
            var cap = ctx.Begin(Capture);
            // A checkerboard over tiers and rotations, so every tier and size shows both levels and every view shows both.
            var mixed = new List<(string def, Rot4 rot, string level)>();
            for (int i = 0; i < all.Count; i++)
            {
                var (lt, lrect) = all[i];
                int tier = System.Array.IndexOf(lt.def.size.x >= 2 ? Large : Small, lt.def.defName), r = System.Array.IndexOf(Rots, lt.Rotation);
                bool heavy = (tier + r) % 2 == 1;
                SetDepth(map, lrect, heavy ? 1f : 0.5f);
                mixed.Add((lt.def.defName, lt.Rotation, heavy ? "Heavy" : "Light"));
            }
            foreach (var w in Settle(map)) yield return w;
            cap.Observe("mixedTextures", Show(OverlayTextures(map, whole)));
            cap.Step(Same(OverlayTextures(map, whole), Expected(mixed)), "mixed depths print the matching light or heavy overlay on each of the 24");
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
                foreach (var w in ShowcaseBatch.Shoot(ctx, "snow-levels", whole.CenterVector3, written, 10f)) yield return w;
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

            // ---- thresholds: one wood lean-to alone ------------------------------------------------------------------------------
            var th = ctx.Begin(Threshold);
            var test = all.First(a => a.t.def.defName == "LeanTo_LeanTo" && a.t.Rotation == Rot4.South);
            var testComp = test.t.TryGetComp<CompLeanTo>();
            string Only(string level) => $"{DefTex("LeanTo_LeanTo")}Snow_{level}_south";
            bool Shows(CompLeanTo.SnowLevel level, string tex) =>
                testComp.Level == level && OverlayTextures(map, test.rect) is { } d && d.Count == 1 && d.GetValueOrDefault(tex) == 1;
            SetDepth(map, test.rect, 0.39f);
            foreach (var w in Settle(map)) yield return w;
            th.Step(testComp.Level == CompLeanTo.SnowLevel.None && OverlayQuads(map, test.rect) == 0, "0.39 on every cell: no overlay");
            map.snowGrid.SetDepth(test.rect.Cells.Last(), 0.4f);
            foreach (var w in Settle(map)) yield return w;
            th.Observe("depthsAt0.4", string.Join(", ", test.rect.Cells.Select(k => map.snowGrid.GetDepth(k).ToString("0.00"))));
            th.Step(Shows(CompLeanTo.SnowLevel.Light, Only("Light")), "0.4 on one cell alone: the light overlay shows");
            SetDepth(map, test.rect, 0.74f);
            foreach (var w in Settle(map)) yield return w;
            th.Step(Shows(CompLeanTo.SnowLevel.Light, Only("Light")), "0.74 on every cell: still the light overlay");
            map.snowGrid.SetDepth(test.rect.Cells.Last(), 0.75f);
            foreach (var w in Settle(map)) yield return w;
            th.Observe("depthsAt0.75", string.Join(", ", test.rect.Cells.Select(k => map.snowGrid.GetDepth(k).ToString("0.00"))));
            th.Step(Shows(CompLeanTo.SnowLevel.Heavy, Only("Heavy")), "0.75 on one cell alone: the heavy overlay shows");
            th.Conclude();

            // ---- regresses: heavy -> light -> none ------------------------------------------------------------------------------------
            var rg = ctx.Begin(Regresses);
            SetDepth(map, test.rect, 1f);
            foreach (var w in Settle(map)) yield return w;
            rg.Step(Shows(CompLeanTo.SnowLevel.Heavy, Only("Heavy")), "depth 1: the heavy overlay shows");
            SetDepth(map, test.rect, 0.5f);
            foreach (var w in Settle(map)) yield return w;
            rg.Observe("afterHalfMelt", $"{testComp.Level} {Show(OverlayTextures(map, test.rect))}");
            rg.Step(Shows(CompLeanTo.SnowLevel.Light, Only("Light")), "melted to 0.5: back to the light overlay, within a rare tick");
            SetDepth(map, test.rect, 0f);
            foreach (var w in Settle(map)) yield return w;
            rg.Observe("afterFullMelt", $"{testComp.Level} {OverlayQuads(map, test.rect)} quads");
            rg.Step(testComp.Level == CompLeanTo.SnowLevel.None && OverlayQuads(map, test.rect) == 0, "melted to 0: level and overlay clear within a rare tick");
            SetDepth(map, test.rect, 0.5f);
            foreach (var w in Settle(map)) yield return w;
            SetDepth(map, test.rect, 1f);
            foreach (var w in Settle(map)) yield return w;
            rg.Step(Shows(CompLeanTo.SnowLevel.Heavy, Only("Heavy")), "and snow building up again, none to light to heavy, returns to the heavy overlay");
            rg.Conclude();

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
            var freshComp = fresh.TryGetComp<CompLeanTo>();
            sp.Observe("level", freshComp.Level).Observe("textures", Show(OverlayTextures(map, rect)));
            sp.Step(freshComp.Level == CompLeanTo.SnowLevel.Heavy && OverlayTextures(map, rect).GetValueOrDefault(Only("Heavy")) == 1, "spawned on deep snow: flagged heavy and printed at once");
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
