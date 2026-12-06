using RimWorld;
using Verse;

namespace LeanTo;

/// <summary>Lowers a covered, sleeping pawn's minimum comfortable temperature, which also delays hypothermia.</summary>
public class StatPart_LeanTo : StatPart
{
    static bool Applies(StatRequest req) =>
        req.Thing is Pawn pawn && pawn.Spawned && !pawn.Awake() && LeanToCover.IsCovered(pawn);

    public override void TransformValue(StatRequest req, ref float val)
    {
        if (Applies(req)) val -= LeanToCover.WarmthC;
    }

    public override string ExplanationPart(StatRequest req)
    {
        if (!Applies(req)) return null;
        return "LeanTo_StatLine".Translate((-LeanToCover.WarmthC).ToStringTemperatureOffset("F0"));
    }
}
