using System;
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
/// Workshop preview captures: the same sleepers on snow at night, first with nothing over them, then under a lean-to (south rotation).
/// Renders the world camera into a texture, so the HUD and test overlay are not in the files. Outside run-all; it checks no behaviour,
/// and its files go to the run's evidence folder. tools/workshop-preview.py composes them into About/Preview.png.
/// </summary>
public sealed class ShowcaseBatch : LeanToBatch
{
    private const string Shots = "leanto.showcase.captures";
    private const float CameraSize = 3.5f;        // half the frame height in cells: the shelter with a cell of snow around it
    private const float NightHour = 18.5f;

    public override string Id => "leanto-showcase";
    public override bool InRunAll => false;
    public override int SegmentCount => 1;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(Shots, Levels.Evidence, "matched before and after captures of sleepers on snow at night, without and with a lean-to"),
    };

    // Test-only: skips the HUD while a capture is taken, so the files hold the map and the pawn labels alone. The labels stay
    // because under a full-width lean-to the name label (with the sleep Zzz) is what shows someone is there.
    internal static bool HideUi;
    internal static bool SkipUi()
    {
        if (!HideUi) return true;
        Find.MapUI.thingOverlays.ThingOverlaysOnGUI();
        return false;
    }

    internal static void SetNight(Map map, float at = NightHour)
    {
        float hour = GenLocalDate.HourFloat(map);
        float ahead = (at - hour + 24f) % 24f;
        Find.TickManager.DebugSetTicksGame(Find.TickManager.TicksGame + (int)(ahead * GenDate.TicksPerHour));
    }

    internal static void SnowOn(Map map, CellRect rect)
    {
        foreach (var c in rect.Cells)
        {
            if (!c.InBounds(map)) continue;
            map.terrainGrid.SetTerrain(c, TerrainDefOf.Soil);
            map.snowGrid.SetDepth(c, 1f);
        }
        map.mapDrawer.RegenerateEverythingNow();
    }

    internal static void SnowFalling(Map map)
    {
        var wm = map.weatherManager;
        var snow = DefDatabase<WeatherDef>.GetNamed("SnowGentle");
        Traverse.Create(wm).Field("curWeather").SetValue(snow);
        Traverse.Create(wm).Field("lastWeather").SetValue(snow);
        wm.curWeatherAge = 8000;
    }

    internal static IEnumerable<Wait> Frame(Vector3 centre, float size = CameraSize)
    {
        for (int i = 0; i < 3; i++)
        {
            Find.CameraDriver.SetRootPosAndSize(centre, size);
            yield return Wait.Frames(4);
        }
    }

    internal static IEnumerable<Wait> Shoot(BatchContext ctx, string name, Vector3 centre, List<string> written, float size = CameraSize)
    {
        foreach (var w in Frame(centre, size)) yield return w;
        string path = Path.Combine(TestRunner.EvidenceRoot, name + ".png");
        if (File.Exists(path)) File.Delete(path);
        HideUi = true;
        yield return Wait.Frames(3);
        ScreenCapture.CaptureScreenshot(path, 2);
        for (int i = 0; i < 200 && !(File.Exists(path) && new FileInfo(path).Length > 0); i++) yield return Wait.Frames(2);
        yield return Wait.Frames(2);
        HideUi = false;
        var cam = Find.Camera;
        ctx.Setup($"Capture: {path} (camera size {cam.orthographicSize:0.00}, hour {GenLocalDate.HourFloat(ctx.Map):0.0})");
        if (File.Exists(path)) written.Add(path);
    }

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        var map = ctx.Map;
        Kit.RemoveStartingColonists(ctx);
        var area = Kit.Area(ctx, 16, 12);
        TestCamera.Reset(false);
        yield return Wait.Ticks(1);
        var written = new List<string>();
        var hider = new Harmony("kylemhb.leanto.devtests.showcase");
        hider.Patch(AccessTools.Method(typeof(UIRoot_Play), nameof(UIRoot_Play.UIRootOnGUI)), prefix: new HarmonyMethod(typeof(ShowcaseBatch), nameof(SkipUi)));
        var driver = Find.CameraDriver;
        var config = Traverse.Create(driver).Field("config").GetValue<CameraMapConfig>();
        var savedRange = config.sizeRange;
        config.sizeRange = new FloatRange(1.5f, savedRange.max);
        Find.Selector.ClearSelection();
        var spawned = new List<Thing>();
        var pawns = new List<Pawn>();
        var c = ctx.Begin(Shots);
        try
        {
            SnowOn(map, area.ExpandedBy(2));
            SnowFalling(map);
            SetNight(map);
            yield return Wait.Frames(6);

            // (name, bed def, lean-to def, sleepers) one scene at a time, each shot twice.
            var scenes = new (string name, string bed, string lean, int sleepers)[]
            {
                ("spot", "SleepingSpot", "LeanTo_LeanTo", 1),
                ("wide", "DoubleSleepingSpot", "LeanTo_WideLeanTo", 2),
                ("bedroll", "Bedroll", "LeanTo_LeanTo", 1),
            };
            foreach (var (name, bedName, leanName, count) in scenes)
            {
                var cell = new IntVec3(area.minX + 7, 0, area.minZ + 6);
                var bed = (Building_Bed)PlacementKit.SpawnBed(ctx, bedName, cell, Rot4.South);
                spawned.Add(bed);
                var rect = GenAdj.OccupiedRect(cell, Rot4.South, Kit.Def(leanName).Size);
                var centre = rect.CenterVector3;
                var sleepers = new List<Pawn>();
                for (int s = 0; s < count; s++)
                {
                    var p = LeanToKit.Sleeper(ctx, bed.GetSleepingSlotPos(s));
                    // Warm clothes read as a cold night, and the same pawns appear in both shots.
                    sleepers.Add(p);
                    pawns.Add(p);
                }
                var keeps = sleepers.Select(p => LeanToKit.KeepAsleep(p, bed, default)).ToList();
                var asleep = Wait.Until(() => sleepers.All(LeanToKit.Asleep), 1500, () => { foreach (var k in keeps) k(); });
                yield return asleep;
                c.Observe("asleep-" + name, asleep.TimedOut ? "timed out" : "all " + count);
                foreach (var k in keeps) k();
                yield return Wait.Frames(10);

                foreach (var w in Shoot(ctx, $"{name}-before", centre, written)) yield return w;
                var lean = PlacementKit.SpawnLeanTo(ctx, leanName, cell, Rot4.South);
                spawned.Add(lean);
                map.mapDrawer.RegenerateEverythingNow();
                foreach (var k in keeps) k();
                yield return Wait.Frames(10);
                foreach (var w in Shoot(ctx, $"{name}-after", centre, written)) yield return w;

                foreach (var p in sleepers) if (!p.Destroyed) p.Destroy();
                foreach (var t in spawned.Where(t => t is { Destroyed: false })) t.Destroy();
                spawned.Clear();
                yield return Wait.Ticks(2);
            }
            c.Step(written.Count == scenes.Length * 2, $"{written.Count} of {scenes.Length * 2} captures were written");
            c.Observe("files", string.Join(", ", written.Select(Path.GetFileName)));
            c.Conclude();
        }
        finally
        {
            config.sizeRange = savedRange;
            HideUi = false;
            hider.UnpatchAll("kylemhb.leanto.devtests.showcase");
        }
    }
}
