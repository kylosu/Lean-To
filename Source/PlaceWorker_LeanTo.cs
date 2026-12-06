using System.Collections.Generic;
using RimWorld;
using Verse;

namespace LeanTo;

/// <summary>A lean-to goes on empty ground, or exactly over a bed (built, blueprint or frame) with the same footprint and
/// rotation. Another lean-to and any other edifice block it. Vanilla already lets a non-edifice sit over a bed, so this only
/// adds the rules vanilla lacks.</summary>
public class PlaceWorker_LeanTo : PlaceWorker
{
    public override AcceptanceReport AllowsPlacing(BuildableDef checkingDef, IntVec3 loc, Rot4 rot, Map map, Thing thingToIgnore = null, Thing thing = null)
    {
        var rect = GenAdj.OccupiedRect(loc, rot, ((ThingDef)checkingDef).Size);
        Thing bed = null;
        bool otherBed = false;
        foreach (var cell in rect)
        {
            if (!cell.InBounds(map)) continue;
            List<Thing> things = cell.GetThingList(map);
            for (int i = 0; i < things.Count; i++)
            {
                var t = things[i];
                if (t == thingToIgnore || t == thing) continue;
                if (t.def.category != ThingCategory.Building && !(t is Blueprint)) continue;
                if (GenConstruct.BuiltDefOf(t.def) is not ThingDef built || built.category != ThingCategory.Building) continue;

                if (typeof(Building_LeanTo).IsAssignableFrom(built.thingClass))
                    return "LeanTo_PlaceOverLeanTo".Translate();
                if (typeof(Building_Bed).IsAssignableFrom(built.thingClass))
                {
                    if (bed == null) bed = t;
                    else if (bed != t) otherBed = true;
                    continue;
                }
                if (built.building != null && built.building.isEdifice)
                    return "LeanTo_PlaceBlockedByBuilding".Translate(built.label);
            }
        }
        if (bed == null) return true;

        var bedDef = (ThingDef)GenConstruct.BuiltDefOf(bed.def);
        if (otherBed || GenAdj.OccupiedRect(bed.Position, bed.Rotation, bedDef.Size) != rect)
            return "LeanTo_PlacePartialBed".Translate();
        if (bed.Rotation != rot)
            return "LeanTo_PlaceWrongRotation".Translate();
        return true;
    }
}
