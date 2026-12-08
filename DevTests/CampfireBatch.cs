using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorldDevTests;
using Verse;
using Verse.AI;

namespace LeanTo.DevTests;

/// <summary>
/// Workshop preview and GIF scene: a forest camp at night with a lit campfire, a sleeping spot under a lean-to on either side
/// of it (beds upright, each lean-to open toward the fire), both sleepers asleep, and a muffalo asleep, roped just above the fire. Takes one still to the run's evidence folder; with --record it then holds
/// the scene at normal speed for the clip. Outside run-all; it checks no behaviour.
/// </summary>
public sealed class CampfireBatch : LeanToBatch
{
    private const string Scene = "leanto.campfire.scene";
    private const float CameraSize = 4.2f;   // half the frame height in cells: both shelters, the fire and the muffalo
    private const float StillSize = 4.6f;    // the still shows a little more forest round the camp
    private const float Hour = 22.5f;
    private const double ClipSeconds = 10;

    public override string Id => "leanto-campfire";
    public override bool InRunAll => false;
    public override bool IsShowcase => true;  // the batch signals the recorder itself, once the scene is set
    public override int SegmentCount => 1;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(Scene, Levels.Evidence, "a still, and with --record a clip, of two sleepers under lean-tos either side of a lit campfire at night"),
    };

    // The way into the camp: open ground below the fire, kept clear of trees and bushes so the camp opens toward the camera.
    private static bool OnPath(IntVec3 cell, IntVec3 fire) => cell.z < fire.z - 1 && System.Math.Abs(cell.x - fire.x) <= 2;

    private static bool PlantTree(Map map, IntVec3 cell, int pick)
    {
        string[] kinds = { "Plant_TreePine", "Plant_TreeOak", "Plant_TreePine", "Plant_TreeBirch" };
        if (!cell.InBounds(map) || cell.GetFirstPawn(map) != null || cell.GetThingList(map).Any(t => t.def.category == ThingCategory.Building)) return false;
        var def = DefDatabase<ThingDef>.GetNamedSilentFail(kinds[((pick % 4) + 4) % 4]);
        if (def == null || !def.CanEverPlantAt(cell, map, canWipePlantsExceptTree: true)) return false;
        cell.GetPlant(map)?.Destroy();
        var tree = (Plant)ThingMaker.MakeThing(def);
        tree.Growth = 1f;
        GenSpawn.Spawn(tree, cell, map);
        return true;
    }

    // Grown trees scattered round the clearing at fixed offsets, on free natural ground only, so the layout is the same each run.
    private static int Forest(BatchContext ctx, CellRect clearing)
    {
        var map = ctx.Map;
        string[] kinds = { "Plant_TreePine", "Plant_TreeOak", "Plant_TreePine", "Plant_TreeBirch" };
        var rand = new System.Random(7);
        int planted = 0;
        foreach (var cell in clearing.ExpandedBy(7).Cells)
        {
            if (clearing.ExpandedBy(1).Contains(cell) || OnPath(cell, clearing.CenterCell) || !cell.InBounds(map) || rand.NextDouble() > 0.22) continue;
            if (cell.GetEdifice(map) != null || cell.GetFirstPawn(map) != null || cell.GetPlant(map) is { def.plant.IsTree: true }) continue;
            var def = DefDatabase<ThingDef>.GetNamedSilentFail(kinds[rand.Next(kinds.Length)]);
            if (def == null || !def.CanEverPlantAt(cell, map, canWipePlantsExceptTree: true)) continue;
            cell.GetPlant(map)?.Destroy();
            var tree = (Plant)ThingMaker.MakeThing(def);
            tree.Growth = 1f;
            GenSpawn.Spawn(tree, cell, map);
            planted++;
        }
        return planted;
    }

    // Grass and the odd bush round the camp, once it stands: never on a building or pawn cell, nor beside the fire.
    private static void Undergrowth(BatchContext ctx, CellRect clearing, IntVec3 fire)
    {
        var map = ctx.Map;
        var rand = new System.Random(11);
        var camp = clearing.ContractedBy(1);
        foreach (var cell in clearing.ExpandedBy(7).Cells)
        {
            if (!cell.InBounds(map) || cell.GetPlant(map) != null || cell.GetFirstPawn(map) != null || cell.DistanceTo(fire) < 1.6f) continue;
            if (cell.GetThingList(map).Any(t => t.def.category == ThingCategory.Building)) continue;
            bool inCamp = camp.Contains(cell);
            double roll = rand.NextDouble();
            bool open = inCamp || OnPath(cell, fire);
            string kind = roll < (open ? 0.25 : 0.6) ? "Plant_Grass" : !open && roll < 0.68 ? "Plant_Bush" : null;
            var def = kind == null ? null : DefDatabase<ThingDef>.GetNamedSilentFail(kind);
            if (def == null || !def.CanEverPlantAt(cell, map)) continue;
            var plant = (Plant)ThingMaker.MakeThing(def);
            plant.Growth = 0.6f + 0.4f * (float)rand.NextDouble();
            GenSpawn.Spawn(plant, cell, map);
        }
    }

    // Test-only: the game picks a sleeping animal's body angle per pawn; the scene's muffalo lies level, side on.
    private static Pawn heldMuffalo;
    private static void LevelBody(Pawn ___pawn, ref float __result) { if (___pawn == heldMuffalo) __result = 0f; }
    private static void SideOn(Pawn ___pawn, ref Rot4 __result) { if (___pawn == heldMuffalo) __result = Rot4.East; }

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        var map = ctx.Map;
        Kit.RemoveStartingColonists(ctx);
        var area = LeanToKit.AreaAwayFromEdge(ctx, 9, 7);  // the camp's clearing; the forest round it stays
        TestCamera.Reset(false);
        yield return Wait.Ticks(1);
        var hider = new Harmony("kylemhb.leanto.devtests.campfire");
        hider.Patch(AccessTools.Method(typeof(UIRoot_Play), nameof(UIRoot_Play.UIRootOnGUI)), prefix: new HarmonyMethod(typeof(ShowcaseBatch), nameof(ShowcaseBatch.SkipUi)));
        hider.Patch(AccessTools.Method(typeof(PawnRenderer), nameof(PawnRenderer.BodyAngle)), postfix: new HarmonyMethod(typeof(CampfireBatch), nameof(LevelBody)));
        hider.Patch(AccessTools.Method(typeof(PawnRenderer), nameof(PawnRenderer.LayingFacing)), postfix: new HarmonyMethod(typeof(CampfireBatch), nameof(SideOn)));
        var driver = Find.CameraDriver;
        var config = Traverse.Create(driver).Field("config").GetValue<CameraMapConfig>();
        var savedRange = config.sizeRange;
        config.sizeRange = new FloatRange(1.5f, savedRange.max);
        Find.Selector.ClearSelection();
        var c = ctx.Begin(Scene);
        try
        {
            // Natural ground with a light dusting of snow, and trees round the clearing so it reads as a forest camp.
            foreach (var cell in area.ExpandedBy(12).Cells)
                if (cell.InBounds(map)) map.snowGrid.SetDepth(cell, 0.45f);
            int trees = Forest(ctx, area);
            c.Setup($"Developer dusted the ground with snow and planted {trees} grown trees round the clearing");
            map.mapDrawer.RegenerateEverythingNow();
            ShowcaseBatch.SnowFalling(map);
            ShowcaseBatch.SetNight(map, Hour);
            yield return Wait.Frames(6);

            var fire = area.CenterCell;
            var campfire = Kit.Place(ctx, "Campfire", fire, Rot4.North, null);
            var fuel = campfire.TryGetComp<CompRefuelable>();
            fuel?.Refuel(fuel.Props.fuelCapacity);
            c.Observe("fire", fuel == null ? "no fuel comp" : $"fuel {fuel.Fuel:0}");

            // An upright sleeping spot on each side, each under a lean-to facing the same way. The south view opens to the right
            // and the north view (south mirrored) to the left, so both shelters open toward the fire.
            var sides = new[] { (cell: fire + new IntVec3(-2, 0, 0), rot: Rot4.South), (cell: fire + new IntVec3(2, 0, -1), rot: Rot4.North) };
            var sleepers = new List<Pawn>();
            var keeps = new List<System.Action>();
            foreach (var (cell, rot) in sides)
            {
                var bed = (Building_Bed)PlacementKit.SpawnBed(ctx, "SleepingSpot", cell, rot);
                PlacementKit.SpawnLeanTo(ctx, "LeanTo_LeanTo", cell, rot);
                var p = LeanToKit.Sleeper(ctx, bed.GetSleepingSlotPos(0));
                sleepers.Add(p);
                keeps.Add(LeanToKit.KeepAsleep(p, bed, default));
                c.Observe("shelter " + rot, $"{GenAdj.OccupiedRect(cell, rot, new IntVec2(1, 2))}");
            }

            // The muffalo is roped just above the fire and asleep on its side, like a pack animal settled for the night.
            var tie = fire + new IntVec3(0, 0, 2);
            var muffalo = PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDef.Named("Muffalo"), Faction.OfPlayer));
            GenSpawn.Spawn(muffalo, tie, map);
            heldMuffalo = muffalo;
            muffalo.roping.RopeToSpot(tie);
            var muffaloSleeps = LeanToKit.KeepAsleep(muffalo, null, tie);
            keeps.Add(() => { muffaloSleeps(); if (muffalo.Spawned) muffalo.Rotation = Rot4.East; });
            sleepers.Add(muffalo);
            c.Setup($"Developer spawned a tame muffalo roped at {tie}, kept asleep facing east");

            // Trees close round the camp, where the author sketched them (offsets from the fire), on top of the scattered forest.
            var sketched = new[] { (-6, 4), (-4, 3), (-2, 3), (0, 4), (2, 4), (3, 3), (5, 4), (5, 2), (-4, 2), (-5, 1), (-7, 0), (-5, 0), (4, 1), (6, 0), (5, -1), (-5, -3), (4, -3) };
            int placed = 0;
            foreach (var (dx, dz) in sketched)
                if (PlantTree(map, fire + new IntVec3(dx, 0, dz), dx * 31 + dz)) placed++;
            c.Setup($"Developer planted {placed} of {sketched.Length} sketched trees round the camp");

            Undergrowth(ctx, area, fire);
            var asleep = Wait.Until(() => sleepers.All(LeanToKit.Asleep), 1500, () => { foreach (var k in keeps) k(); });
            yield return asleep;
            c.Observe("asleep", asleep.TimedOut ? "timed out" : "both");
            map.mapDrawer.RegenerateEverythingNow();
            yield return Wait.Frames(10);

            var written = new List<string>();
            // The still and the clip frame the camp high, so the preview title has open ground below it, and the animated preview
            // can take its flame frames from the clip pixel for pixel.
            var stillCentre = fire.ToVector3Shifted() + new UnityEngine.Vector3(0f, 0f, -1.0f);
            foreach (var w in ShowcaseBatch.Shoot(ctx, "campfire", stillCentre, written, StillSize)) yield return w;
            c.Observe("still", string.Join(", ", written.Select(Path.GetFileName)));

            if (RunRecording.Enabled)
            {
                foreach (var w in ShowcaseBatch.Frame(stillCentre, StillSize)) yield return w;
                Find.TickManager.CurTimeSpeed = TimeSpeed.Normal;
                RunRecording.Ready();
                yield return Wait.Recorder();
                double end = ClipSeconds;
                while (end > 0)
                {
                    foreach (var k in keeps) k();
                    Find.CameraDriver.SetRootPosAndSize(stillCentre, StillSize);
                    yield return Wait.Seconds(0.5, true);
                    end -= 0.5;
                }
                c.Observe("clip", $"{ClipSeconds:0} s at normal speed");
            }
            c.Step(written.Count == 1, $"{written.Count} of 1 still written");
            c.Conclude();
        }
        finally
        {
            config.sizeRange = savedRange;
            ShowcaseBatch.HideUi = false;
            heldMuffalo = null;
            hider.UnpatchAll("kylemhb.leanto.devtests.campfire");
        }
    }
}
