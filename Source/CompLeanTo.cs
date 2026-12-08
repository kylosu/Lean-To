using RimWorld;
using Verse;

namespace LeanTo;

/// <summary>
/// Marks a def as a lean-to and adds the inspect line. A comp's class is rebuilt from the def on load, and this one saves
/// nothing, so a save names no Lean-To class.
/// </summary>
public class CompLeanTo : ThingComp
{
    public override string CompInspectStringExtra() =>
        "LeanTo_InspectLine".Translate(LeanToCover.InsulationC.ToStringTemperatureOffset("F0"));
}
