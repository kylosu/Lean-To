using RimWorld;
using Verse;

namespace LeanTo;

/// <summary>Insulation for a covered, sleeping pawn: on ComfyTemperatureMin it lowers the minimum, which also delays hypothermia;
/// with <see cref="heat"/> set, on ComfyTemperatureMax it raises the maximum, which also delays heatstroke.</summary>
public class StatPart_LeanTo : StatPart
{
    /// <summary>Set by the def patch on ComfyTemperatureMax.</summary>
    public bool heat;

    static bool Applies(StatRequest req) =>
        req.Thing is Pawn pawn && pawn.Spawned && !pawn.Awake() && LeanToCover.IsCovered(pawn);

    float Offset => heat ? LeanToCover.InsulationC : -LeanToCover.InsulationC;

    public override void TransformValue(StatRequest req, ref float val)
    {
        if (Applies(req)) val += Offset;
    }

    public override string ExplanationPart(StatRequest req)
    {
        if (!Applies(req)) return null;
        // The game's offset format gives "5°C"; a breakdown line needs its sign either way.
        return "LeanTo_StatLine".Translate((Offset > 0 ? "+" : "") + Offset.ToStringTemperatureOffset("F0"));
    }
}
