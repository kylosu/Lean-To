using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using RimWorldDevTests;
using UnityEngine;
using Verse;
using Verse.AI;

namespace LeanTo.DevTests;

/// <summary>
/// Ticket 04 capture: the same scenes drawn with the lean-to below the sleeper (BuildingOnTop) and above it (PawnUnused),
/// by switching the defs' altitude at runtime. Screenshots go to the run's evidence folder. Outside run-all; it checks no behaviour,
/// and restores the shipped altitude and drawSize afterwards.
/// </summary>
public sealed class DrawOrderBatch : LeanToBatch
{
    private const string Shots = "leanto.draworder.rotations", Walk = "leanto.draworder.walk", Overhang = "leanto.draworder.overhang", Tiers = "leanto.draworder.tiers";
    private const string Lean = "LeanTo_LeanTo", Wide = "LeanTo_WideLeanTo";
    private const float CameraSize = 11f;     // the closest zoom the game offers by default: about 49 px per cell at 1080p

    public override string Id => "leanto-draworder";
    public override bool InRunAll => false;
    public override int SegmentCount => 1;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(Shots, Levels.Evidence, "both draw options are captured over every bed type, all four rotations, with sleepers and neighbouring furniture"),
        new PlannedCase(Walk, Levels.Evidence, "both draw options are captured with pawns walking across a lean-to and standing beside it"),
        new PlannedCase(Overhang, Levels.Evidence, "both draw options are captured with the art overhanging the footprint, over neighbouring furniture and pawns"),
        new PlannedCase(Tiers, Levels.Evidence, "brush, wood and log lean-tos of both sizes are captured over beds with sleepers in all four rotations, at the shipped draw order"),
    };

    private static readonly string[] SingleTiers = { "LeanTo_BrushLeanTo", "LeanTo_LeanTo", "LeanTo_LogLeanTo" };
    private static readonly string[] WideTiers = { "LeanTo_WideBrushLeanTo", "LeanTo_WideLeanTo", "LeanTo_WideLogLeanTo" };

    private static readonly (string name, AltitudeLayer layer)[] Options =
    {
        ("below", AltitudeLayer.BuildingOnTop),
        ("above", AltitudeLayer.PawnUnused),
    };

    private static readonly Rot4[] Rots = { Rot4.South, Rot4.North, Rot4.East, Rot4.West };

    private static void SetLayer(BatchContext ctx, AltitudeLayer layer)
    {
        foreach (var name in new[] { Lean, Wide })
        {
            var def = Kit.Def(name);
            def.altitudeLayer = layer;
            // ThingDef caches the altitude as a float; refresh whichever field holds it.
            foreach (var f in typeof(ThingDef).GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public))
                if (f.FieldType == typeof(float) && f.Name.IndexOf("altitude", StringComparison.OrdinalIgnoreCase) >= 0)
                    f.SetValue(def, layer.AltitudeFor());
        }
        ctx.Map.mapDrawer.RegenerateEverythingNow();
    }

    // Grows the shipped art by the given number of cells on every side without touching the footprint. The shipped drawSize
    // already reaches past the head end, so 0 restores it rather than shrinking the art to the footprint.
    private static string SetOverhang(BatchContext ctx, float cells, Dictionary<string, Vector2> shipped)
    {
        var seen = new List<string>();
        foreach (var name in new[] { Lean, Wide })
        {
            var def = Kit.Def(name);
            var gd = def.graphicData;
            gd.drawSize = shipped[name] + new Vector2(2 * cells, 2 * cells);
            Traverse.Create(gd).Field("cachedGraphic").SetValue(null);
            def.graphic = gd.Graphic;
            foreach (var t in ctx.Map.listerThings.AllThings.Where(t => t.def == def))
            {
                Traverse.Create(t).Field("graphicInt").SetValue(null);
                seen.Add(name + "=" + t.Graphic.drawSize);
            }
        }
        ctx.Map.mapDrawer.RegenerateEverythingNow();
        return string.Join(" ", seen.Distinct());
    }

    private static IEnumerable<Wait> Shoot(BatchContext ctx, string name, IntVec3 centre, List<string> written)
    {
        Find.CameraDriver.SetRootPosAndSize(centre.ToVector3Shifted(), CameraSize);
        yield return Wait.Frames(8);
        Find.CameraDriver.SetRootPosAndSize(centre.ToVector3Shifted(), CameraSize);
        yield return Wait.Frames(3);
        string path = Path.Combine(TestRunner.EvidenceRoot, name + ".png");
        if (File.Exists(path)) File.Delete(path);
        ScreenCapture.CaptureScreenshot(path);
        for (int i = 0; i < 150 && !(File.Exists(path) && new FileInfo(path).Length > 0); i++) yield return Wait.Frames(2);
        ctx.Setup("Screenshot: " + path);
        if (File.Exists(path)) written.Add(path);
    }

    // A drafted colonist stands where it is: no wandering, no bed, rest full.
    private static void Awake(Pawn p)
    {
        for (int h = 0; h < 24; h++) p.timetable?.SetAssignment(h, TimeAssignmentDefOf.Anything);
        p.needs.rest.CurLevel = 1f;
        p.jobs.EndCurrentJob(JobCondition.InterruptForced);
        p.drafter.Drafted = true;
    }

    private static Thing NewLeanTo(BatchContext ctx, bool wide, IntVec3 cell, Rot4 rot) =>
        PlacementKit.SpawnLeanTo(ctx, wide ? Wide : Lean, cell, rot);

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        var map = ctx.Map;
        Kit.RemoveStartingColonists(ctx);
        var area = Kit.Area(ctx, 32, 20);
        TestCamera.Reset(false);          // the shots frame the camera themselves
        yield return Wait.Ticks(1);
        var written = new List<string>();
        var origin = new IntVec3(area.minX, 0, area.minZ);
        var singles = PlacementKit.SingleBeds;
        var doubles = PlacementKit.DoubleBeds;
        var savedLayer = Kit.Def(Lean).altitudeLayer;
        var savedSizes = new[] { Lean, Wide }.ToDictionary(n => n, n => Kit.Def(n).graphicData.drawSize);
        Find.Selector.ClearSelection();
        var spawned = new List<Thing>();
        void Wipe()
        {
            foreach (var t in spawned.Where(t => t is { Destroyed: false })) t.Destroy();
            spawned.Clear();
        }

        try
        {
            // ---- every rotation: singles on the upper row, doubles on the lower row ------------------------------------------
            var c = ctx.Begin(Shots);
            foreach (var rot in Rots)
            {
                var sleepers = new List<(Pawn pawn, Building_Bed bed)>();
                var keeps = new List<Action>();
                for (int i = 0; i < 3; i++)
                {
                    // A table touching the footprint's east side and a second against the foot end, so overlaps show.
                    var spot = new IntVec3(origin.x + 3 + i * 8, 0, origin.z + 13);
                    var bed = (Building_Bed)PlacementKit.SpawnBed(ctx, singles[i], spot, rot);
                    spawned.Add(bed);
                    spawned.Add(NewLeanTo(ctx, false, spot, rot));
                    NeighbourTables(ctx, bed.OccupiedRect(), spawned);
                    var p = LeanToKit.Sleeper(ctx, bed.GetSleepingSlotPos(0));
                    sleepers.Add((p, bed));

                    var dspot = new IntVec3(origin.x + 3 + i * 8, 0, origin.z + 5);
                    var dbed = (Building_Bed)PlacementKit.SpawnBed(ctx, doubles[i], dspot, rot);
                    spawned.Add(dbed);
                    spawned.Add(NewLeanTo(ctx, true, dspot, rot));
                    NeighbourTables(ctx, dbed.OccupiedRect(), spawned);
                    for (int s = 0; s < dbed.SleepingSlotsCount; s++) sleepers.Add((LeanToKit.Sleeper(ctx, dbed.GetSleepingSlotPos(s)), dbed));
                }
                foreach (var (p, bed) in sleepers) keeps.Add(LeanToKit.KeepAsleep(p, bed, default));
                var all = sleepers.Select(s => s.pawn).ToList();
                var asleep = Wait.Until(() => all.All(LeanToKit.Asleep), 1500, () => { foreach (var k in keeps) k(); });
                yield return asleep;
                c.Observe("asleep-" + rot, asleep.TimedOut ? "timed out: " + all.Count(LeanToKit.Asleep) + "/" + all.Count : "all " + all.Count);

                foreach (var (name, layer) in Options)
                {
                    SetLayer(ctx, layer);
                    c.Observe($"y-{name}-{rot}", Kit.Def(Lean).Altitude.ToString("0.0000"));
                    foreach (var w in Shoot(ctx, $"{name}-rot-{rot}", new IntVec3(origin.x + 11, 0, origin.z + 9), written)) yield return w;
                }
                SetLayer(ctx, savedLayer);
                foreach (var p in all) if (!p.Destroyed) p.Destroy();
                Wipe();
                yield return Wait.Ticks(2);
            }
            c.Step(written.Count == 8, $"{written.Count} of 8 rotation screenshots were written");
            c.Conclude();

            // ---- walking and standing pawns ---------------------------------------------------------------------------------
            c = ctx.Begin(Walk);
            {
                var bedCell = new IntVec3(origin.x + 14, 0, origin.z + 10);
                var bed = (Building_Bed)PlacementKit.SpawnBed(ctx, "Bedroll", bedCell, Rot4.South);
                spawned.Add(bed);
                spawned.Add(NewLeanTo(ctx, false, bedCell, Rot4.South));
                var rect = bed.OccupiedRect();
                var sleeper = LeanToKit.Sleeper(ctx, bed.GetSleepingSlotPos(0));
                // A second lean-to over a wooden bed with nobody in it, so a walker's draw order shows without a sleeper.
                var bed2Cell = new IntVec3(origin.x + 20, 0, origin.z + 10);
                var bed2 = (Building_Bed)PlacementKit.SpawnBed(ctx, "Bed", bed2Cell, Rot4.South);
                spawned.Add(bed2);
                spawned.Add(NewLeanTo(ctx, false, bed2Cell, Rot4.South));
                var rect2 = bed2.OccupiedRect();
                // Standing beside: one against the north edge, one against the south edge of the first lean-to.
                var north = LeanToKit.Sleeper(ctx, new IntVec3(rect.minX, 0, rect.maxZ + 1));
                var south = LeanToKit.Sleeper(ctx, new IntVec3(rect.minX, 0, rect.minZ - 1));
                                // A lean-to over bare ground for a real walk: pawns path around beds, so only a bare lean-to is crossed in stride.
                var bareCell = new IntVec3(origin.x + 26, 0, origin.z + 10);
                spawned.Add(NewLeanTo(ctx, false, bareCell, Rot4.South));
                var rect3 = GenAdj.OccupiedRect(bareCell, Rot4.South, Kit.Def(Lean).Size);
                // Walkers: standing in a lean-to's foot and head cells (a pawn mid-cell, as in a crossing), then a real crossing.
                var w1 = LeanToKit.Sleeper(ctx, new IntVec3(rect.minX - 5, 0, rect.minZ));
                var w2 = LeanToKit.Sleeper(ctx, new IntVec3(rect.minX - 5, 0, rect.maxZ));
                var keep = LeanToKit.KeepAsleep(sleeper, bed, default);
                var keepers = new[] { north, south, w1, w2 };
                foreach (var p in keepers) Awake(p);
                yield return Wait.Until(() => LeanToKit.Asleep(sleeper), 1500, keep);
                void Put(Pawn p, IntVec3 cell) { p.jobs.EndCurrentJob(JobCondition.InterruptForced); p.pather.StopDead(); p.Position = cell; p.Notify_Teleported(false, true); }

                foreach (var (name, layer) in Options)
                {
                    SetLayer(ctx, layer);
                    var centre = new IntVec3(origin.x + 19, 0, origin.z + 10);
                    Put(w1, new IntVec3(rect.minX, 0, rect.minZ)); Put(w2, new IntVec3(rect.minX, 0, rect.maxZ));
                    foreach (var w in Shoot(ctx, $"{name}-walk-over-sleeper", centre, written)) yield return w;
                    Put(w1, new IntVec3(rect2.minX, 0, rect2.minZ)); Put(w2, new IntVec3(rect2.minX, 0, rect2.maxZ));
                    foreach (var w in Shoot(ctx, $"{name}-walk-over-empty", centre, written)) yield return w;
                    Put(w1, new IntVec3(rect3.minX - 5, 0, rect3.minZ)); Put(w2, new IntVec3(rect3.minX - 5, 0, rect3.maxZ));
                    w1.jobs.StartJob(JobMaker.MakeJob(JobDefOf.Goto, new IntVec3(rect3.maxX + 4, 0, rect3.minZ)), JobCondition.InterruptForced);
                    w2.jobs.StartJob(JobMaker.MakeJob(JobDefOf.Goto, new IntVec3(rect3.maxX + 4, 0, rect3.maxZ)), JobCondition.InterruptForced);
                    yield return Wait.Until(() => w1.Position.x >= rect3.minX && w2.Position.x >= rect3.minX, 400, keep);
                    foreach (var w in Shoot2(ctx, $"{name}-walk-across-bare", centre, written)) yield return w;
                    w1.jobs.EndCurrentJob(JobCondition.InterruptForced); w2.jobs.EndCurrentJob(JobCondition.InterruptForced);
                    keep();
                }
                SetLayer(ctx, savedLayer);
                foreach (var p in new[] { sleeper, north, south, w1, w2 }) if (!p.Destroyed) p.Destroy();
                Wipe();
            }
            c.Step(written.Count >= 14, $"{written.Count} screenshots written so far");
            c.Conclude();

            // ---- overhang: the art larger than the footprint -----------------------------------------------------------------
            c = ctx.Begin(Overhang);
            {
                var cell = new IntVec3(origin.x + 8, 0, origin.z + 10);
                var bed = (Building_Bed)PlacementKit.SpawnBed(ctx, "Bed", cell, Rot4.South);
                spawned.Add(bed);
                spawned.Add(NewLeanTo(ctx, false, cell, Rot4.South));
                NeighbourTables(ctx, bed.OccupiedRect(), spawned);
                var sleeper = LeanToKit.Sleeper(ctx, bed.GetSleepingSlotPos(0));
                var dcell = new IntVec3(origin.x + 16, 0, origin.z + 10);
                var dbed = (Building_Bed)PlacementKit.SpawnBed(ctx, "DoubleBed", dcell, Rot4.South);
                spawned.Add(dbed);
                spawned.Add(NewLeanTo(ctx, true, dcell, Rot4.South));
                NeighbourTables(ctx, dbed.OccupiedRect(), spawned);
                var sleepers = new List<Pawn> { sleeper };
                for (int s = 0; s < dbed.SleepingSlotsCount; s++) sleepers.Add(LeanToKit.Sleeper(ctx, dbed.GetSleepingSlotPos(s)));
                // A pawn standing against each end of the single lean-to, where the overhang reaches.
                var r = bed.OccupiedRect();
                var n = LeanToKit.Sleeper(ctx, new IntVec3(r.minX, 0, r.maxZ + 1));
                var so = LeanToKit.Sleeper(ctx, new IntVec3(r.minX, 0, r.minZ - 1));
                foreach (var p in new[] { n, so }) Awake(p);
                var keeps = sleepers.Select(p => LeanToKit.KeepAsleep(p, p == sleeper ? bed : dbed, default)).ToList();
                yield return Wait.Until(() => sleepers.All(LeanToKit.Asleep), 1500, () => { foreach (var k in keeps) k(); });
                foreach (var oh in new[] { 0.25f, 0.5f })
                {
                    c.Observe($"graphic-drawSize-{oh:0.00}", SetOverhang(ctx, oh, savedSizes));
                    foreach (var (name, layer) in Options)
                    {
                        SetLayer(ctx, layer);
                        foreach (var w in Shoot(ctx, $"{name}-overhang-{oh:0.00}", new IntVec3(origin.x + 12, 0, origin.z + 10), written)) yield return w;
                    }
                }
                SetOverhang(ctx, 0f, savedSizes);
                SetLayer(ctx, savedLayer);
                foreach (var p in sleepers.Concat(new[] { n, so })) if (!p.Destroyed) p.Destroy();
                Wipe();
            }
            c.Step(written.Count >= 18, $"{written.Count} screenshots written in total");
            c.Observe("files", string.Join(", ", written.Select(Path.GetFileName)));
            c.Conclude();

            // ---- tiers: brush, wood and log of both sizes at the shipped draw order, one capture per rotation ------------------
            c = ctx.Begin(Tiers);
            int tierShots = 0;
            foreach (var rot in Rots)
            {
                var sleepers = new List<(Pawn pawn, Building_Bed bed)>();
                for (int i = 0; i < 3; i++)
                {
                    var spot = new IntVec3(origin.x + 3 + i * 8, 0, origin.z + 13);
                    var bed = (Building_Bed)PlacementKit.SpawnBed(ctx, singles[i], spot, rot);
                    spawned.Add(bed);
                    spawned.Add(PlacementKit.SpawnLeanTo(ctx, SingleTiers[i], spot, rot));
                    sleepers.Add((LeanToKit.Sleeper(ctx, bed.GetSleepingSlotPos(0)), bed));

                    var dspot = new IntVec3(origin.x + 3 + i * 8, 0, origin.z + 5);
                    var dbed = (Building_Bed)PlacementKit.SpawnBed(ctx, doubles[i], dspot, rot);
                    spawned.Add(dbed);
                    spawned.Add(PlacementKit.SpawnLeanTo(ctx, WideTiers[i], dspot, rot));
                    for (int s = 0; s < dbed.SleepingSlotsCount; s++) sleepers.Add((LeanToKit.Sleeper(ctx, dbed.GetSleepingSlotPos(s)), dbed));
                }
                var keeps = sleepers.Select(s => LeanToKit.KeepAsleep(s.pawn, s.bed, default)).ToList();
                var all = sleepers.Select(s => s.pawn).ToList();
                var asleep = Wait.Until(() => all.All(LeanToKit.Asleep), 1500, () => { foreach (var k in keeps) k(); });
                yield return asleep;
                c.Observe("asleep-" + rot, asleep.TimedOut ? "timed out: " + all.Count(LeanToKit.Asleep) + "/" + all.Count : "all " + all.Count);
                int before = written.Count;
                foreach (var w in Shoot(ctx, $"tiers-rot-{rot}", new IntVec3(origin.x + 11, 0, origin.z + 9), written)) yield return w;
                if (written.Count > before) tierShots++;
                foreach (var p in all) if (!p.Destroyed) p.Destroy();
                Wipe();
                yield return Wait.Ticks(2);
            }
            c.Step(tierShots == 4, $"{tierShots} of 4 tier screenshots were written");
            c.Conclude();
        }
        finally
        {
            foreach (var name in new[] { Lean, Wide })
            {
                var def = Kit.Def(name);
                def.altitudeLayer = savedLayer;
                def.graphicData.drawSize = savedSizes[name];
                Traverse.Create(def.graphicData).Field("cachedGraphic").SetValue(null);
                def.graphic = def.graphicData.Graphic;
            }
        }
    }

    // Shoot with the walkers moving: no settling frames beyond one, so the pawns are still mid-stride.
    private static IEnumerable<Wait> Shoot2(BatchContext ctx, string name, IntVec3 centre, List<string> written)
    {
        Find.CameraDriver.SetRootPosAndSize(centre.ToVector3Shifted(), CameraSize);
        string path = Path.Combine(TestRunner.EvidenceRoot, name + ".png");
        if (File.Exists(path)) File.Delete(path);
        ScreenCapture.CaptureScreenshot(path);
        for (int i = 0; i < 150 && !(File.Exists(path) && new FileInfo(path).Length > 0); i++) yield return Wait.Frames(1);
        ctx.Setup("Screenshot: " + path);
        if (File.Exists(path)) written.Add(path);
    }

    // An end table touching the east side of the footprint and one against its south (foot-end for a South bed) edge.
    private static void NeighbourTables(BatchContext ctx, CellRect rect, List<Thing> spawned)
    {
        var def = Kit.Def("EndTable");
        foreach (var cell in new[] { new IntVec3(rect.maxX + 1, 0, rect.maxZ), new IntVec3(rect.minX, 0, rect.minZ - 1) })
        {
            var t = GenSpawn.Spawn(ThingMaker.MakeThing(def, PlacementKit.StuffFor(def)), cell, ctx.Map, Rot4.North);
            t.SetFaction(Faction.OfPlayer);
            spawned.Add(t);
        }
    }
}
