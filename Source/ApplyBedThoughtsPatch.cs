using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace LeanTo;

/// <summary>
/// Under a lean-to: removes "Slept outside", and removes "Slept in the cold" when the temperature is within the lean-to's warmth
/// of the pawn's cold threshold. "Slept on ground" is left to vanilla.
/// </summary>
[HarmonyPatch]
public static class ApplyBedThoughtsPatch
{
    // The vanilla method is private static, so it is found by name.
    static MethodBase TargetMethod() => AccessTools.Method(typeof(Toils_LayDown), "ApplyBedThoughts");

    static void Postfix(Pawn actor)
    {
        var memories = actor?.needs?.mood?.thoughts?.memories;
        if (memories == null || !LeanToCover.IsCovered(actor)) return;
        memories.RemoveMemoriesOfDef(ThoughtDefOf.SleptOutside);
        if (actor.AmbientTemperature >= ColdThreshold(actor) - LeanToCover.WarmthC)
            memories.RemoveMemoriesOfDef(ThoughtDefOf.SleptInCold);
    }

    /// <summary>Vanilla's threshold: the race's minimum comfortable temperature plus active gene offsets. Apparel and stat parts don't count.</summary>
    static float ColdThreshold(Pawn actor)
    {
        float threshold = actor.def.GetStatValueAbstract(StatDefOf.ComfyTemperatureMin);
        if (ModsConfig.BiotechActive && actor.genes != null)
        {
            foreach (var gene in actor.genes.GenesListForReading)
                if (gene.Active) threshold += gene.def.statOffsets.GetStatOffsetFromList(StatDefOf.ComfyTemperatureMin);
        }
        return threshold;
    }
}
