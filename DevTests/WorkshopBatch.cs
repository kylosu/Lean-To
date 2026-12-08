using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorldDevTests;
using UnityEngine;
using Verse;

namespace LeanTo.DevTests;

/// <summary>
/// Captures for the Workshop description's images: the three single tiers side by side over sleepers, a lean-to under light and
/// under heavy snow, and a sleeper's info card open at the comfortable temperature breakdown. The map captures skip the HUD as
/// ShowcaseBatch does; the info card capture keeps it and logs the window's screen rect for cropping. Outside run-all; it checks
/// no behaviour, and its files go to the run's evidence folder. tools/workshop-images.py composes them into docs/images/workshop/.
/// </summary>
public sealed class WorkshopBatch : LeanToBatch
{
    private const string Shots = "leanto.workshop.captures";
    private const float DayHour = 11f;

    public override string Id => "leanto-workshop";
    public override bool InRunAll => false;
    public override int SegmentCount => 1;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(Shots, Levels.Evidence, "captures of the three single tiers over sleepers, a lean-to under light and heavy snow, and a sleeper's comfortable temperature breakdown"),
    };

    private static readonly string[] Tiers = { "LeanTo_BrushLeanTo", "LeanTo_LeanTo", "LeanTo_LogLeanTo" };

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        var map = ctx.Map;
        Kit.RemoveStartingColonists(ctx);
        var area = Kit.Area(ctx, 16, 12);
        TestCamera.Reset(false);
        yield return Wait.Ticks(1);
        var written = new List<string>();
        var hider = new Harmony("kylemhb.leanto.devtests.workshop");
        hider.Patch(AccessTools.Method(typeof(UIRoot_Play), nameof(UIRoot_Play.UIRootOnGUI)), prefix: new HarmonyMethod(typeof(ShowcaseBatch), nameof(ShowcaseBatch.SkipUi)));
        var config = Traverse.Create(Find.CameraDriver).Field("config").GetValue<CameraMapConfig>();
        var savedRange = config.sizeRange;
        config.sizeRange = new FloatRange(1.5f, savedRange.max);
        Find.Selector.ClearSelection();
        var spawned = new List<Thing>();
        var c = ctx.Begin(Shots);
        try
        {
            foreach (var cell in area.ExpandedBy(2).Cells)
                if (cell.InBounds(map)) { map.terrainGrid.SetTerrain(cell, TerrainDefOf.Soil); map.snowGrid.SetDepth(cell, 0f); }
            map.mapDrawer.RegenerateEverythingNow();
            ShowcaseBatch.SetNight(map, DayHour);
            yield return Wait.Frames(6);

            // Tiers: brush, wood and log, one bedroll and sleeper each, three cells apart.
            var row = new IntVec3(area.minX + 4, 0, area.minZ + 5);
            var sleepers = new List<Pawn>();
            var keeps = new List<System.Action>();
            for (int i = 0; i < Tiers.Length; i++)
            {
                var cell = row + new IntVec3(i * 3, 0, 0);
                var bed = (Building_Bed)PlacementKit.SpawnBed(ctx, "Bedroll", cell, Rot4.South);
                spawned.Add(bed);
                var p = LeanToKit.Sleeper(ctx, bed.GetSleepingSlotPos(0));
                sleepers.Add(p);
                keeps.Add(LeanToKit.KeepAsleep(p, bed, default));
                spawned.Add(PlacementKit.SpawnLeanTo(ctx, Tiers[i], cell, Rot4.South));
            }
            var asleep = Wait.Until(() => sleepers.All(LeanToKit.Asleep), 1500, () => { foreach (var k in keeps) k(); });
            yield return asleep;
            c.Observe("tiers-asleep", asleep.TimedOut ? "timed out" : "all " + sleepers.Count);
            map.mapDrawer.RegenerateEverythingNow();
            yield return Wait.Frames(10);
            var tierCentre = new Vector3(row.x + 3.5f, 0f, row.z + 0.6f);
            foreach (var w in ShowcaseBatch.Shoot(ctx, "workshop-tiers", tierCentre, written, 2.6f)) yield return w;

            // Insulation: the wood sleeper's info card, at the comfortable minimum temperature breakdown.
            foreach (var k in keeps) k();
            var woodSleeper = sleepers[1];
            var card = new Dialog_InfoCard(woodSleeper);
            Find.WindowStack.Add(card);
            yield return Wait.Frames(4);
            card.SetTab(Dialog_InfoCard.InfoCardTab.Stats);
            yield return Wait.Frames(4);
            StatsReportUtility.SelectEntry(StatDefOf.ComfyTemperatureMin, false);
            yield return Wait.Frames(8);
            string cardPath = Path.Combine(TestRunner.EvidenceRoot, "workshop-insulation.png");
            if (File.Exists(cardPath)) File.Delete(cardPath);
            foreach (var k in keeps) k();
            ScreenCapture.CaptureScreenshot(cardPath, 2);
            for (int i = 0; i < 200 && !(File.Exists(cardPath) && new FileInfo(cardPath).Length > 0); i++) yield return Wait.Frames(2);
            var r = card.windowRect;
            c.Observe("insulation-window", $"x={r.x:0} y={r.y:0} w={r.width:0} h={r.height:0} uiScale={Prefs.UIScale:0.##} screen={UI.screenWidth}x{UI.screenHeight}");
            c.Observe("insulation-asleep", LeanToKit.Asleep(woodSleeper) ? "yes" : "no");
            if (File.Exists(cardPath)) written.Add(cardPath);
            card.Close(false);
            yield return Wait.Frames(4);

            foreach (var p in sleepers) if (!p.Destroyed) p.Destroy();
            foreach (var t in spawned.Where(t => t is { Destroyed: false })) t.Destroy();
            spawned.Clear();
            yield return Wait.Ticks(2);

            // Snow: two wood lean-tos over sleepers, light snow (0.5) on the left half and heavy (1) on the right.
            var snowRow = new IntVec3(area.minX + 5, 0, area.minZ + 5);
            sleepers.Clear(); keeps.Clear();
            foreach (var cell in area.ExpandedBy(2).Cells)
                if (cell.InBounds(map)) map.snowGrid.SetDepth(cell, cell.x < snowRow.x + 2 ? 0.5f : 1f);
            ShowcaseBatch.SnowFalling(map);
            for (int i = 0; i < 2; i++)
            {
                var cell = snowRow + new IntVec3(i * 4, 0, 0);
                var bed = (Building_Bed)PlacementKit.SpawnBed(ctx, "Bedroll", cell, Rot4.South);
                spawned.Add(bed);
                var p = LeanToKit.Sleeper(ctx, bed.GetSleepingSlotPos(0));
                sleepers.Add(p);
                keeps.Add(LeanToKit.KeepAsleep(p, bed, default));
                spawned.Add(PlacementKit.SpawnLeanTo(ctx, "LeanTo_LeanTo", cell, Rot4.South));
            }
            asleep = Wait.Until(() => sleepers.All(LeanToKit.Asleep), 1500, () => { foreach (var k in keeps) k(); });
            yield return asleep;
            c.Observe("snow-levels", string.Join(", ", spawned.OfType<ThingWithComps>().Select(t => t.GetComp<CompLeanTo>()).Where(k => k != null).Select(k => k.Level)));
            map.mapDrawer.RegenerateEverythingNow();
            yield return Wait.Frames(10);
            foreach (var w in ShowcaseBatch.Shoot(ctx, "workshop-snow", new Vector3(snowRow.x + 2.5f, 0f, snowRow.z + 0.6f), written, 2.6f)) yield return w;

            c.Step(written.Count == 3, $"{written.Count} of 3 captures were written");
            c.Observe("files", string.Join(", ", written.Select(Path.GetFileName)));
            c.Conclude();
        }
        finally
        {
            config.sizeRange = savedRange;
            ShowcaseBatch.HideUi = false;
            hider.UnpatchAll("kylemhb.leanto.devtests.workshop");
        }
    }
}
