using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace LeanTo;

/// <summary>Removes "Slept outside" for a pawn on a covered cell. "Slept on ground" is left to vanilla.</summary>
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
    }
}
