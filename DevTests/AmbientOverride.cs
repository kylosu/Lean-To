using System.Collections.Generic;
using HarmonyLib;
using Verse;

namespace LeanTo.DevTests;

/// <summary>
/// Test-only control of a pawn's ambient temperature: a disclosed Harmony prefix on Thing.AmbientTemperature that returns a set
/// value for registered pawns. Everything the game reads through pawn.AmbientTemperature (the sleep thoughts, hypothermia) sees it.
/// </summary>
public static class AmbientOverride
{
    private const string Id = "kylemhb.leanto.devtests.ambient";
    private static readonly Dictionary<int, float> temps = new();
    private static Harmony harmony;

    public static void Install()
    {
        if (harmony != null) return;
        harmony = new Harmony(Id);
        harmony.Patch(AccessTools.PropertyGetter(typeof(Thing), nameof(Thing.AmbientTemperature)),
            prefix: new HarmonyMethod(typeof(AmbientOverride), nameof(Prefix)));
    }

    public static void Remove()
    {
        temps.Clear();
        harmony?.UnpatchAll(Id);
        harmony = null;
    }

    public static void Set(Pawn pawn, float celsius) => temps[pawn.thingIDNumber] = celsius;
    public static void Clear(Pawn pawn) => temps.Remove(pawn.thingIDNumber);

    static bool Prefix(Thing __instance, ref float __result)
    {
        if (temps.Count == 0 || !temps.TryGetValue(__instance.thingIDNumber, out var t)) return true;
        __result = t;
        return false;
    }
}
