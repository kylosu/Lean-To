using RimWorld;
using Verse;

namespace LeanTo;

/// <summary>A lean-to. It holds no state: a pawn is covered when its cell has one on it.</summary>
public class Building_LeanTo : Building
{
    public override string GetInspectString()
    {
        string line = "LeanTo_InspectLine".Translate(LeanToCover.WarmthC.ToStringTemperatureOffset("F0"));
        string baseText = base.GetInspectString();
        return baseText.NullOrEmpty() ? line : baseText + "\n" + line;
    }
}
