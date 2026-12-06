using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorldDevTests;
using Verse;

namespace LeanTo.DevTests;

/// <summary>Helpers for the placement batch. Kit.Place refuses an occupied footprint, so beds are spawned directly and the
/// lean-to's rule is asked through vanilla's own placement check.</summary>
public static class PlacementKit
{
    public static readonly string[] SingleBeds = { "SleepingSpot", "Bedroll", "Bed" };
    public static readonly string[] DoubleBeds = { "DoubleSleepingSpot", "BedrollDouble", "DoubleBed" };

    public static Rot4[] Rotations => new[] { Rot4.North, Rot4.East, Rot4.South, Rot4.West };

    public static ThingDef StuffFor(ThingDef def) => def.MadeFromStuff ? ThingDefOf.WoodLog : null;

    public static Thing SpawnBed(BatchContext ctx, string defName, IntVec3 cell, Rot4 rot)
    {
        var def = Kit.Def(defName);
        var bed = GenSpawn.Spawn(ThingMaker.MakeThing(def, StuffFor(def)), cell, ctx.Map, rot);
        bed.SetFaction(Faction.OfPlayer);
        return bed;
    }

    public static Thing SpawnBedBlueprint(BatchContext ctx, string defName, IntVec3 cell, Rot4 rot)
    {
        var def = Kit.Def(defName);
        return GenConstruct.PlaceBlueprintForBuild(def, cell, ctx.Map, rot, Faction.OfPlayer, StuffFor(def));
    }

    public static Thing SpawnBedFrame(BatchContext ctx, string defName, IntVec3 cell, Rot4 rot)
    {
        var def = Kit.Def(defName);
        var frame = (Frame)ThingMaker.MakeThing(def.frameDef, StuffFor(def));
        frame.SetFactionDirect(Faction.OfPlayer);
        return GenSpawn.Spawn(frame, cell, ctx.Map, rot);
    }

    public static Thing SpawnLeanTo(BatchContext ctx, string defName, IntVec3 cell, Rot4 rot)
    {
        var thing = GenSpawn.Spawn(ThingMaker.MakeThing(Kit.Def(defName)), cell, ctx.Map, rot);
        thing.SetFaction(Faction.OfPlayer);
        return thing;
    }

    public static AcceptanceReport CanPlace(BatchContext ctx, string defName, IntVec3 cell, Rot4 rot, Thing ignore = null, Thing thing = null) =>
        GenConstruct.CanPlaceBlueprintAt(Kit.Def(defName), cell, rot, ctx.Map, false, ignore, thing);

    public static void Clear(BatchContext ctx, CellRect rect)
    {
        foreach (var t in rect.Cells.SelectMany(c => c.GetThingList(ctx.Map)).ToList())
            if (t.def.category is ThingCategory.Building or ThingCategory.Ethereal && !t.Destroyed) t.Destroy();
    }

    public static string Describe(AcceptanceReport r) => r.Accepted ? "accepted" : "rejected: " + r.Reason;

    public static void ProvideWood(BatchContext ctx, IntVec3 near, int total)
    {
        while (total > 0)
        {
            var stack = ThingMaker.MakeThing(ThingDefOf.WoodLog);
            stack.stackCount = Math.Min(total, ThingDefOf.WoodLog.stackLimit);
            total -= stack.stackCount;
            GenPlace.TryPlaceThing(stack, near, ctx.Map, ThingPlaceMode.Near);
        }
        ctx.Setup($"Developer dropped wood logs near {near} for the builder");
    }
}
