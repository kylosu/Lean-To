using RimWorld;
using Verse;

namespace LeanTo;

/// <summary>A lean-to's settings, set per def. Lives on the def only, so nothing goes into saves.</summary>
public class CompProperties_LeanTo : CompProperties
{
    /// <summary>Degrees of insulation for a pawn asleep under it, against cold and heat alike.</summary>
    public float insulationC = 5f;

    public CompProperties_LeanTo() => compClass = typeof(CompLeanTo);
}

/// <summary>
/// Marks a def as a lean-to and adds the inspect line. A comp's class is rebuilt from the def on load, and this one saves
/// nothing, so a save names no Lean-To class.
/// </summary>
public class CompLeanTo : ThingComp
{
    public CompProperties_LeanTo Props => (CompProperties_LeanTo)props;

    public override string CompInspectStringExtra() =>
        "LeanTo_InspectLine".Translate(Props.insulationC.ToStringTemperatureOffset("F0"));
}
