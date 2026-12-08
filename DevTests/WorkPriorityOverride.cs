using HarmonyLib;
using RimWorld;
using Verse;

namespace LeanTo.DevTests;

/// <summary>
/// Test-only: one registered pawn reports one work type at priority 1, as a disclosed Harmony postfix on
/// Pawn_WorkSettings.GetPriority. A work-role mod (Work Roles prefixes GetPriority) answers from its own roles, so setting
/// the vanilla priority back cannot stick; a postfix runs after it either way.
/// </summary>
public static class WorkPriorityOverride
{
    private const string Id = "kylemhb.leanto.devtests.workpriority";
    private static Harmony harmony;
    private static Pawn pawn;
    private static WorkTypeDef work;

    public static void Install(Pawn forPawn, WorkTypeDef workType)
    {
        pawn = forPawn;
        work = workType;
        if (harmony != null) return;
        harmony = new Harmony(Id);
        harmony.Patch(AccessTools.Method(typeof(Pawn_WorkSettings), nameof(Pawn_WorkSettings.GetPriority)),
            postfix: new HarmonyMethod(typeof(WorkPriorityOverride), nameof(Postfix)));
    }

    public static void Remove()
    {
        harmony?.UnpatchAll(Id);
        harmony = null;
        pawn = null;
        work = null;
    }

    static void Postfix(Pawn_WorkSettings __instance, WorkTypeDef w, ref int __result, Pawn ___pawn)
    {
        if (pawn != null && ___pawn == pawn && w == work && __result == 0) __result = 1;
    }
}
