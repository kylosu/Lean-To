using System.Collections.Generic;
using RimWorld;
using Verse;

namespace LeanTo;

/// <summary>A lean-to goes on empty ground, or exactly over a bed (built, blueprint or frame) with the same footprint, facing
/// the bed's way or the opposite way. Another lean-to and any other edifice block it. Vanilla already lets a non-edifice sit over a bed, so this only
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

                if (LeanToCover.IsLeanTo(built))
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
        var bedRect = GenAdj.OccupiedRect(bed.Position, bed.Rotation, bedDef.Size);
        if (otherBed) return "LeanTo_PlacePartialBed".Translate();
        // Facing either way along the bed is fine: the player picks which end the roof rises over.
        if (bedRect == rect && (bed.Rotation == rot || bed.Rotation == rot.Opposite)) return true;
        // Turning the lean-to at the same spot would cover the bed exactly (an even-sized footprint shifts by a cell when it
        // turns, so the rotation is wrong even though the rectangles differ): tell the player to turn it.
        var size = ((ThingDef)checkingDef).Size;
        if ((bed.Rotation != rot && bedRect == GenAdj.OccupiedRect(loc, bed.Rotation, size))
            || (bed.Rotation.Opposite != rot && bedRect == GenAdj.OccupiedRect(loc, bed.Rotation.Opposite, size)))
            return "LeanTo_PlaceWrongRotation".Translate();
        return "LeanTo_PlacePartialBed".Translate();
    }
}
