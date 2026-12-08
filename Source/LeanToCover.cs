using System.Linq;
using Verse;

namespace LeanTo;

public static class LeanToCover
{
    // Indexed by ThingDef.index: the lean-to settings, or null for anything else. Built on first use, after defs have loaded.
    private static CompProperties_LeanTo[] leanToProps;

    /// <summary>A lean-to def's settings, or null if the def isn't a lean-to. Keyed on the def, not the thing's class, so a lean-to
    /// can be a plain Building and saves from before ticket 09 (class <see cref="Building_LeanTo"/>) behave the same.</summary>
    public static CompProperties_LeanTo Props(ThingDef def)
    {
        if (leanToProps == null)
        {
            var defs = DefDatabase<ThingDef>.AllDefsListForReading;
            var props = new CompProperties_LeanTo[defs.Count == 0 ? 0 : defs.Max(d => d.index) + 1];
            foreach (var d in defs)
                props[d.index] = d.GetCompProperties<CompProperties_LeanTo>();
            leanToProps = props;
        }
        return def != null && def.index < leanToProps.Length ? leanToProps[def.index] : null;
    }

    /// <summary>True for a lean-to def: one with <see cref="CompProperties_LeanTo"/>.</summary>
    public static bool IsLeanTo(ThingDef def) => Props(def) != null;

    /// <summary>True when the pawn's current cell has a lean-to on it. The cell's thing list is short, so a scan is enough.</summary>
    public static bool IsCovered(Pawn pawn) => Insulation(pawn) != null;

    /// <summary>The insulation of the lean-to on the pawn's cell, or null when it isn't covered.</summary>
    public static float? Insulation(Pawn pawn)
    {
        if (pawn?.MapHeld == null) return null;
        var leanTo = LeanToAt(pawn.MapHeld, pawn.PositionHeld);
        return leanTo == null ? null : Props(leanTo.def).insulationC;
    }

    /// <summary>The lean-to on the cell, or null.</summary>
    public static Thing LeanToAt(Map map, IntVec3 cell)
    {
        if (map == null || !cell.InBounds(map)) return null;
        var things = map.thingGrid.ThingsListAtFast(cell);
        for (int i = 0; i < things.Count; i++)
            if (IsLeanTo(things[i].def)) return things[i];
        return null;
    }
}
