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
}
