using Verse;

namespace LeanTo;

public static class LeanToCover
{
    /// <summary>Degrees of warmth under cover, shared by the cold-thought postfix and the comfort stat part.</summary>
    public static readonly float WarmthC = 5f;

    /// <summary>True when the pawn's current cell has a lean-to on it. The cell's thing list is short, so a scan is enough.</summary>
    public static bool IsCovered(Pawn pawn)
    {
        var map = pawn?.MapHeld;
        if (map == null || !pawn.PositionHeld.InBounds(map)) return false;
        var things = map.thingGrid.ThingsListAtFast(pawn.PositionHeld);
        for (int i = 0; i < things.Count; i++)
            if (things[i] is Building_LeanTo) return true;
        return false;
    }
}
