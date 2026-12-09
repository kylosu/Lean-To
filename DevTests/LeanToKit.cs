using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorldDevTests;
using Verse;
using Verse.AI;

namespace LeanTo.DevTests;

/// <summary>Helpers the shared Kit does not have: sleeping pawns and sleep-thought readers.</summary>
public static class LeanToKit
{
    public static int Copies(Pawn p, ThoughtDef def) => p.needs.mood.thoughts.memories.Memories.Count(m => m.def == def);

    // A layout area outside the game's 10-cell no-build edge, so real builds are never refused as too close to the map edge.
    // Kit.Area takes the clear rectangle nearest the map centre, which on a map crowded by earlier batches can sit at the edge;
    // this takes the nearest one whose every cell is out of the edge band, with the same clearing rules.
    public static CellRect AreaAwayFromEdge(BatchContext ctx, int width, int height)
    {
        var map = ctx.Map;
        float radius = Math.Min(GenRadial.MaxRadialPatternRadius - 1f, Math.Max(30f, Math.Max(map.Size.x, map.Size.z) / 2f));
        foreach (var loose in new[] { false, true })
            foreach (var anchor in GenRadial.RadialCellsAround(map.Center, radius, true))
            {
                var rect = new CellRect(anchor.x, anchor.z, width, height);
                if (!rect.Cells.All(c => Buildable(map, c, loose))) continue;
                var plants = rect.Cells.SelectMany(c => c.GetThingList(map)).OfType<Plant>().Distinct().ToList();
                foreach (var plant in plants) plant.Destroy();
                var items = rect.Cells.SelectMany(c => c.GetThingList(map)).Where(t => t.def.category is ThingCategory.Item or ThingCategory.Filth).Distinct().ToList();
                foreach (var t in items) t.Destroy();
                ctx.Setup($"Layout area {rect}, clear of the map edge; {plants.Count} plants and {items.Count} loose things removed");
                TestCamera.Area(map, rect);
                return rect;
            }
        throw new SetupException($"no clear {width}x{height} area away from the map edge");
    }

    private static bool Buildable(Map map, IntVec3 c, bool allowLoose) =>
        c.InBounds(map) && !c.InNoBuildEdgeArea(map) && !c.Fogged(map) && !c.Roofed(map) && c.GetEdifice(map) == null &&
        c.GetFirstPawn(map) == null &&
        (allowLoose ? c.GetThingList(map).All(t => t.def.category is ThingCategory.Item or ThingCategory.Filth or ThingCategory.Plant) : c.GetFirstItem(map) == null) &&
        map.terrainGrid.TerrainAt(c).affordances.Contains(TerrainAffordanceDefOf.Heavy) &&
        !c.GetThingList(map).Any(t => t.def.category == ThingCategory.Building);

    public static bool Asleep(Pawn p) => p.jobs?.curDriver?.asleep == true;

    // A colonist who has nothing to do but sleep: no tendable conditions, a sleep-all timetable, rest at 30%.
    public static Pawn Sleeper(BatchContext ctx, IntVec3 cell)
    {
        if (!cell.InBounds(ctx.Map) || !cell.Walkable(ctx.Map)) throw new SetupException($"pawn destination {cell} is blocked");
        var pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist, Faction.OfPlayer, forceGenerateNewPawn: true,
            canGeneratePawnRelations: false, mustBeCapableOfViolence: false, allowAddictions: false));
        GenSpawn.Spawn(pawn, cell, ctx.Map);
        TestCamera.Include(ctx.Map, pawn.OccupiedRect());
        Kit.RemoveTendable(ctx, pawn);
        for (int h = 0; h < 24; h++) pawn.timetable?.SetAssignment(h, TimeAssignmentDefOf.Sleep);
        pawn.needs.rest.CurLevel = 0.3f;
        ctx.Setup($"Developer spawned colonist {pawn.LabelShort} at {cell}: sleep-all timetable, rest 30%");
        return pawn;
    }

    // Keeps a pawn lying down on a bed or a bare cell with a real LayDown job, re-issued if it ends, and rest held low.
    public static Action KeepAsleep(Pawn p, Building_Bed bed, IntVec3 cell) => () =>
    {
        if (p.Dead || !p.Spawned) return;
        if (p.needs.food != null) p.needs.food.CurLevelPercentage = 1f;
        if (p.needs.rest != null && p.needs.rest.CurLevel > 0.5f) p.needs.rest.CurLevel = 0.3f;
        if (p.CurJobDef == JobDefOf.LayDown) return;
        var job = bed != null ? JobMaker.MakeJob(JobDefOf.LayDown, bed) : JobMaker.MakeJob(JobDefOf.LayDown, cell);
        p.jobs.StartJob(job, JobCondition.InterruptForced);
    };

    /// <summary>Puts the map's free colonists to sleep where they stand, with no lean-to, and holds rest low so they stay asleep.</summary>
    public static IEnumerable<Wait> GroundSleepers(BatchContext ctx)
    {
        var pawns = ctx.Map.mapPawns.FreeColonistsSpawned.ToList();
        foreach (var p in pawns)
        {
            for (int h = 0; h < 24; h++) p.timetable?.SetAssignment(h, TimeAssignmentDefOf.Sleep);
            p.needs.rest.CurLevel = 0.3f;
        }
        var keep = Kit.All(pawns.Select(p => KeepAsleep(p, null, p.Position)).ToArray());
        var asleep = Wait.Until(() => pawns.All(Asleep), 4000, keep);
        yield return asleep;
        if (asleep.TimedOut) throw new SetupException("the colonists did not fall asleep on the ground");
        foreach (var p in pawns) p.needs.rest.CurLevel = 0.05f;
        ctx.Setup($"{pawns.Count} quickstart colonists asleep on bare ground, no lean-to on the map");
    }

    public static Thing SpawnLeanTo(BatchContext ctx, IntVec3 cell, Rot4 rot, string defName = "LeanTo_LeanTo")
    {
        var thing = GenSpawn.Spawn(ThingMaker.MakeThing(Kit.Def(defName)), cell, ctx.Map, rot);
        TestCamera.Include(ctx.Map, GenAdj.OccupiedRect(cell, rot, thing.def.Size));
        ctx.Setup($"Developer spawned {defName} at {cell} facing {rot} (the place worker comes in ticket 03)");
        return thing;
    }

    // A camp of `count` colonists, each on its own lean-to cell (25 per row, rows 3 cells apart), waiting until all are asleep.
    // Fills `pawns`; the caller destroys them. Used by the perf cases and by ModHarness.PerfSetup.
    public static IEnumerable<Wait> Camp(BatchContext ctx, int count, List<Pawn> pawns)
    {
        const int perRow = 25;
        int rows = (count + perRow - 1) / perRow;
        var area = Kit.Area(ctx, perRow, 3 * rows + 1);
        yield return Wait.Ticks(1);
        var cells = new List<IntVec3>();
        for (int i = 0; i < count; i++)
        {
            var cell = new IntVec3(area.minX + i % perRow, 0, area.minZ + 1 + 3 * (i / perRow));
            SpawnLeanTo(ctx, cell, Rot4.South);
            var pawn = Sleeper(ctx, cell);
            pawn.apparel?.DestroyAll();
            pawns.Add(pawn);
            cells.Add(cell);
        }
        var keep = Kit.All(pawns.Select((p, i) => KeepAsleep(p, null, cells[i])).ToArray());
        var asleep = Wait.Until(() => pawns.All(Asleep), 4000, keep);
        yield return asleep;
        if (asleep.TimedOut) throw new SetupException("the camp did not fall asleep");
        // Hold rest low so they stay asleep through a long measurement window.
        foreach (var p in pawns) p.needs.rest.CurLevel = 0.05f;
    }
}
