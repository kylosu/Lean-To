using System.Linq;
using Verse;

namespace LeanTo;

public static class LeanToCover
{
    /// <summary>Degrees of warmth under cover, shared by the cold-thought postfix and the comfort stat part.</summary>
    public static readonly float WarmthC = 5f;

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
    public static bool IsCovered(Pawn pawn)
    {
        var map = pawn?.MapHeld;
        if (map == null || !pawn.PositionHeld.InBounds(map)) return false;
        var things = map.thingGrid.ThingsListAtFast(pawn.PositionHeld);
        for (int i = 0; i < things.Count; i++)
            if (IsLeanTo(things[i].def)) return true;
        return false;
    }
}
