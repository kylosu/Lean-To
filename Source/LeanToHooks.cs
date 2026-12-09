using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace LeanTo;

/// <summary>
/// Everything Lean-To hooks into the game for, attached only while a lean-to is spawned, so a colony without one runs none of the
/// mod's code: the sleep-thought and sleeping-pose postfixes and the two comfortable-temperature stat parts. <see cref="LeanToCover"/>
/// turns them on with the first lean-to and off with the last. Patching costs a few milliseconds, once at each switch.
/// </summary>
public static class LeanToHooks
{
    private static Harmony harmony;
    private static bool active;

    // The stat parts the XML patches add, taken out at startup and put back at the same index while active, so other mods'
    // parts keep their order.
    private static readonly List<(StatDef stat, StatPart part, int index)> statParts = new();

    /// <summary>The postfixes attached while active: target, then patch.</summary>
    private static IEnumerable<(MethodBase original, MethodInfo postfix)> Postfixes()
    {
        yield return (AccessTools.Method(typeof(Toils_LayDown), "ApplyBedThoughts"), AccessTools.Method(typeof(ApplyBedThoughtsPatch), "Postfix"));
        yield return (AccessTools.Method(typeof(PawnRenderer), nameof(PawnRenderer.BodyAngle)), AccessTools.Method(typeof(BodyAnglePatch), "Postfix"));
        yield return (AccessTools.Method(typeof(PawnRenderer), nameof(PawnRenderer.LayingFacing)), AccessTools.Method(typeof(LayingFacingPatch), "Postfix"));
        yield return (AccessTools.Method(typeof(PawnRenderer), "GetBodyPos"), AccessTools.Method(typeof(GetBodyPosPatch), "Postfix"));
    }

    /// <summary>True while the postfixes and stat parts are attached.</summary>
    public static bool Active => active;

    /// <summary>Called from the mod's constructor. Attaches only the game and map lifecycle hooks, which run once per game or map.</summary>
    public static void Init(Harmony h)
    {
        harmony = h;
        var reset = new HarmonyMethod(typeof(LeanToHooks), nameof(GameStarting));
        h.Patch(AccessTools.Method(typeof(Game), nameof(Game.InitNewGame)), prefix: reset);
        h.Patch(AccessTools.Method(typeof(Game), nameof(Game.LoadGame)), prefix: reset);
        h.Patch(AccessTools.Method(typeof(Game), nameof(Game.DeinitAndRemoveMap)), postfix: new HarmonyMethod(typeof(LeanToHooks), nameof(MapRemoved)));
    }

    /// <summary>Takes the XML-added stat parts out once defs are loaded. Runs before any game exists.</summary>
    public static void DetachStatParts()
    {
        foreach (var stat in new[] { StatDefOf.ComfyTemperatureMin, StatDefOf.ComfyTemperatureMax })
        {
            if (stat.parts == null) continue;
            for (int i = stat.parts.Count - 1; i >= 0; i--)
            {
                if (stat.parts[i] is not StatPart_LeanTo part) continue;
                statParts.Add((stat, part, i));
                stat.parts.RemoveAt(i);
            }
        }
        // Put back in ascending index order, so each index is valid when it's reinserted.
        statParts.Sort((a, b) => a.index.CompareTo(b.index));
    }

    /// <summary>Attaches or detaches the hooks. Does nothing when already in that state.</summary>
    public static void SetActive(bool on)
    {
        if (on == active || harmony == null) return;
        active = on;
        foreach (var (original, postfix) in Postfixes())
        {
            if (original == null || postfix == null) continue;
            if (on) harmony.Patch(original, postfix: new HarmonyMethod(postfix));
            else harmony.Unpatch(original, postfix);
        }
        foreach (var (stat, part, index) in statParts)
        {
            if (on) stat.parts.Insert(System.Math.Min(index, stat.parts.Count), part);
            else stat.parts.Remove(part);
        }
    }

    // Before a new or loaded game spawns anything, so a lean-to from the last game doesn't keep the hooks on.
    private static void GameStarting() => LeanToCover.Reset();

    // A removed map is disposed without despawning its things, so its lean-tos are dropped here.
    private static void MapRemoved() => LeanToCover.PruneRemovedMaps();
}

[StaticConstructorOnStartup]
internal static class LeanToStartup
{
    static LeanToStartup() => LeanToHooks.DetachStatParts();
}
