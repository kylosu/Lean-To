using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorldDevTests;
using Verse;
using Verse.AI;

namespace LeanTo.DevTests;

/// <summary>
/// Zero cost with no lean-to: the mod's postfixes and comfortable-temperature stat parts are attached only while a lean-to is
/// spawned. Checked with none (a fresh quickstart colony), after building one, and after destroying it.
/// </summary>
public sealed class HooksBatch : LeanToBatch
{
    private const string P = "leanto.hooks.";
    private const string None = P + "none-without-lean-to", Attached = P + "attached-with-lean-to", Detached = P + "detached-after-last";

    // Vanilla methods the mod postfixes while active.
    private static readonly string[] Targets = { "RimWorld.Toils_LayDown:ApplyBedThoughts", "Verse.PawnRenderer:BodyAngle", "Verse.PawnRenderer:LayingFacing", "Verse.PawnRenderer:GetBodyPos" };

    public override string Id => "leanto-hooks";
    public override int RunAllOrder => 5;
    public override int SegmentCount => 1;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(None, Levels.Mechanical, "a colony with no lean-to: no Lean-To postfix on the four patched methods and no lean-to stat part"),
        new PlannedCase(Attached, Levels.Mechanical, "after one lean-to is built: all four postfixes and both stat parts (min, then max with heat) are attached"),
        new PlannedCase(Detached, Levels.Mechanical, "after it is destroyed: none attached again, and the comfort stats' other parts keep their order"),
    };

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        var min = StatDefOf.ComfyTemperatureMin;
        var max = StatDefOf.ComfyTemperatureMax;
        var otherMin = Others(min);
        var otherMax = Others(max);

        var n = ctx.Begin(None);
        Check(n, expectAttached: false);
        n.Conclude();

        var area = Kit.Area(ctx, 4, 4);
        yield return Wait.Ticks(1);
        var leanTo = LeanToKit.SpawnLeanTo(ctx, new IntVec3(area.minX + 1, 0, area.minZ + 1), Rot4.South);
        yield return Wait.Ticks(1);

        var a = ctx.Begin(Attached);
        Check(a, expectAttached: true);
        a.Step(min.parts.OfType<StatPart_LeanTo>().Single() is { heat: false }, "the min stat's part is the cold one");
        a.Step(max.parts.OfType<StatPart_LeanTo>().Single() is { heat: true }, "the max stat's part is the heat one");
        a.Conclude();

        leanTo.Destroy();
        yield return Wait.Ticks(1);

        var d = ctx.Begin(Detached);
        Check(d, expectAttached: false);
        d.Step(Others(min).SequenceEqual(otherMin) && Others(max).SequenceEqual(otherMax), "the comfort stats' other parts are unchanged and in order");
        d.Conclude();
    }

    private static List<StatPart> Others(StatDef stat) => (stat.parts ?? new List<StatPart>()).Where(p => p is not StatPart_LeanTo).ToList();

    private static void Check(CaseScope c, bool expectAttached)
    {
        var hooked = Targets.Where(PatchedBy).ToList();
        int parts = new[] { StatDefOf.ComfyTemperatureMin, StatDefOf.ComfyTemperatureMax }.Sum(s => s.parts?.OfType<StatPart_LeanTo>().Count() ?? 0);
        c.Observe("hookedMethods", hooked.Count).Observe("leanToStatParts", parts).Observe("hooksActive", LeanToHooks.Active);
        c.Expect("hookedMethods", expectAttached ? Targets.Length : 0).Step(hooked.Count == (expectAttached ? Targets.Length : 0),
            expectAttached ? "all four methods carry a Lean-To postfix" : "no method carries a Lean-To postfix");
        c.Expect("leanToStatParts", expectAttached ? 2 : 0).Step(parts == (expectAttached ? 2 : 0),
            expectAttached ? "both comfort stats carry the lean-to part" : "neither comfort stat carries the lean-to part");
    }

    // True when the vanilla method named "Namespace.Type:Method" has a postfix owned by this mod.
    private static bool PatchedBy(string target)
    {
        var parts = target.Split(':');
        var type = AccessTools.TypeByName(parts[0]);
        var method = type == null ? null : AccessTools.Method(type, parts[1]);
        var info = method == null ? null : Harmony.GetPatchInfo(method);
        return info != null && info.Postfixes.Any(p => p.owner == LeanToMod.HarmonyId);
    }
}
