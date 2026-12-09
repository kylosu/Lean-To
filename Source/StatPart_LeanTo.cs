using RimWorld;
using Verse;

namespace LeanTo;

/// <summary>Insulation for a covered, sleeping pawn: on ComfyTemperatureMin it lowers the minimum, which also delays hypothermia;
/// with <see cref="heat"/> set, on ComfyTemperatureMax it raises the maximum, which also delays heatstroke.</summary>
public class StatPart_LeanTo : StatPart
{
    /// <summary>Set by the def patch on ComfyTemperatureMax.</summary>
    public bool heat;

    // The signed offset for a covered, sleeping pawn: the lean-to's insulation, negative on the min. Null when it doesn't apply.
    float? Offset(StatRequest req)
    {
        if (!LeanToCover.AnySpawned || req.Thing is not Pawn pawn || !pawn.Spawned || pawn.Awake()) return null;
        if (LeanToCover.Insulation(pawn) is not float insulation) return null;
        return heat ? insulation : -insulation;
    }

    public override void TransformValue(StatRequest req, ref float val)
    {
        if (Offset(req) is float offset) val += offset;
    }

    public override string ExplanationPart(StatRequest req)
    {
        if (Offset(req) is not float offset) return null;
        // The game's offset format gives "5°C"; a breakdown line needs its sign either way.
        return "LeanTo_StatLine".Translate((offset > 0 ? "+" : "") + offset.ToStringTemperatureOffset("F0"));
    }
}
