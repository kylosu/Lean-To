using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace LeanTo;

/// <summary>
/// Under a lean-to: removes "Slept outside", and removes "Slept in the cold" or "Slept in the heat" when the temperature is within
/// the lean-to's insulation of the pawn's threshold. "Slept on ground" is left to vanilla.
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
        float ambient = actor.AmbientTemperature;
        if (ambient >= Threshold(actor, StatDefOf.ComfyTemperatureMin) - LeanToCover.InsulationC)
            memories.RemoveMemoriesOfDef(ThoughtDefOf.SleptInCold);
        if (ambient <= Threshold(actor, StatDefOf.ComfyTemperatureMax) + LeanToCover.InsulationC)
            memories.RemoveMemoriesOfDef(ThoughtDefOf.SleptInHeat);
    }

    /// <summary>Vanilla's threshold: the race's comfortable temperature limit plus active gene offsets. Apparel and stat parts don't count.</summary>
    static float Threshold(Pawn actor, StatDef stat)
    {
        float threshold = actor.def.GetStatValueAbstract(stat);
        if (ModsConfig.BiotechActive && actor.genes != null)
        {
            foreach (var gene in actor.genes.GenesListForReading)
                if (gene.Active) threshold += gene.def.statOffsets.GetStatOffsetFromList(stat);
        }
        return threshold;
    }
}
