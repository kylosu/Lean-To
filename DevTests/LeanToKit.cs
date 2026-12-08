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

    // A layout area clear of the game's 10-cell no-build edge where one can be found, so real builds are never refused as too
    // close to the map edge on a crowded test map. A fresh map has room near its centre, where the plain area lands anyway.
    public static CellRect AreaAwayFromEdge(BatchContext ctx, int width, int height)
    {
        try { return Kit.Area(ctx, width + 20, height + 20).ContractedBy(10); }
        catch (SetupException) { return Kit.Area(ctx, width, height); }
    }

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

    public static Thing SpawnLeanTo(BatchContext ctx, IntVec3 cell, Rot4 rot)
    {
        var thing = GenSpawn.Spawn(ThingMaker.MakeThing(Kit.Def("LeanTo_LeanTo")), cell, ctx.Map, rot);
        TestCamera.Include(ctx.Map, GenAdj.OccupiedRect(cell, rot, thing.def.Size));
        ctx.Setup($"Developer spawned LeanTo_LeanTo at {cell} facing {rot} (the place worker comes in ticket 03)");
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
