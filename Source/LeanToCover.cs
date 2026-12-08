using System.Linq;
using Verse;

namespace LeanTo;

public static class LeanToCover
{
    /// <summary>Degrees of insulation under cover, against cold and heat alike, shared by the thought postfix and the comfort stat parts.</summary>
    public static readonly float InsulationC = 5f;

    // Indexed by ThingDef.index. Built on first use, after defs have loaded.
    private static bool[] leanToDefs;

    /// <summary>True for a lean-to def: one with <see cref="CompLeanTo"/>. Keyed on the def, not the thing's class, so a lean-to
    /// can be a plain Building and saves from before ticket 09 (class <see cref="Building_LeanTo"/>) behave the same.</summary>
    public static bool IsLeanTo(ThingDef def)
    {
        if (leanToDefs == null)
        {
            var defs = DefDatabase<ThingDef>.AllDefsListForReading;
            var flags = new bool[defs.Count == 0 ? 0 : defs.Max(d => d.index) + 1];
            foreach (var d in defs)
                if (d.HasComp(typeof(CompLeanTo))) flags[d.index] = true;
            leanToDefs = flags;
        }
        return def != null && def.index < leanToDefs.Length && leanToDefs[def.index];
    }

    /// <summary>True when the pawn's current cell has a lean-to on it. The cell's thing list is short, so a scan is enough.</summary>
    public static bool IsCovered(Pawn pawn) => pawn?.MapHeld != null && LeanToAt(pawn.MapHeld, pawn.PositionHeld) != null;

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
