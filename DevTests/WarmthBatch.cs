using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorldDevTests;
using Verse;
using Verse.AI;

namespace LeanTo.DevTests;

/// <summary>Ticket 02: 5 C of insulation under a lean-to, for "Slept in the cold" and "Slept in the heat", both comfort stats and hypothermia.
/// Ticket 10: the thresholds come from the def's insulation, and an override shows the def's value is what counts.</summary>
public sealed class WarmthBatch : LeanToBatch
{
    private const string P = "leanto.warmth.";
    private const string Canary = P + "canary", Cold = P + "cold-thought", Stat = P + "stat-line", Hypo = P + "hypothermia", Inspect = P + "inspect",
        Heat = P + "heat-thought", Override = P + "def-insulation",
        BrushCold = P + "brush-cold-thought", BrushHeat = P + "brush-heat-thought", LogCold = P + "log-cold-thought", LogHeat = P + "log-heat-thought";
    private const string BrushDef = "LeanTo_BrushLeanTo", LogDef = "LeanTo_LogLeanTo";
    private const string WoodDef = "LeanTo_LeanTo";
    private const float OverrideC = 8f;

    public override string Id => "leanto-warmth";
    public override int RunAllOrder => 20;
    public override int SegmentCount => 1;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(Canary, Levels.Mechanical, "both comfort stats have the lean-to part and the wood lean-to's insulation is 5 C"),
        new PlannedCase(Inspect, Levels.PlayerWorkflow, "the lean-to's inspect pane states the effect and the 5 C"),
        new PlannedCase(Stat, Levels.PlayerWorkflow, "asleep under a lean-to the min comfortable temperature breakdown shows -5 C and the max +5 C; awake, or asleep in the open, they do not"),
        new PlannedCase(Hypo, Levels.PlayerWorkflow, "at the same freezing temperature hypothermia rises more slowly for a pawn asleep under a lean-to than for one in the open"),
        new PlannedCase(Cold, Levels.PlayerWorkflow, "3 C below cold comfort: Slept in the cold without a lean-to only; 7 C below: both"),
        new PlannedCase(Heat, Levels.PlayerWorkflow, "3 C above heat comfort: Slept in the heat without a lean-to only; 7 C above: both"),
        new PlannedCase(BrushCold, Levels.PlayerWorkflow, "brush lean-to: 2 C below cold comfort no Slept in the cold under it, 4 C below it still comes; the stat line shows -3"),
        new PlannedCase(BrushHeat, Levels.PlayerWorkflow, "brush lean-to: 2 C above heat comfort no Slept in the heat under it, 4 C above it still comes"),
        new PlannedCase(LogCold, Levels.PlayerWorkflow, "log lean-to: 7 C below cold comfort no Slept in the cold under it, 9 C below it still comes; the stat line shows -8"),
        new PlannedCase(LogHeat, Levels.PlayerWorkflow, "log lean-to: 7 C above heat comfort no Slept in the heat under it, 9 C above it still comes"),
        new PlannedCase(Override, Levels.Mechanical, "with the lean-to's def insulation set to 8 C: 6 C below cold comfort no Slept in the cold under it, 10 C below it still comes; the stat line shows -8"),
    };

    // A baseline colonist without clothes, so every pawn has the race's own comfort range.
    internal static Pawn Bare(BatchContext ctx, IntVec3 cell)
    {
        var p = LeanToKit.Sleeper(ctx, cell);
        p.apparel?.DestroyAll();
        return p;
    }

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        var area = Kit.Area(ctx, 16, 27);
        yield return Wait.Ticks(1);
        int x0 = area.minX + 1;
        int zStat = area.minZ + 1, zHypo = area.minZ + 4, zCold = area.minZ + 7, zHeat = area.minZ + 10, zOverride = area.minZ + 13, zBrushCold = area.minZ + 16, zBrushHeat = area.minZ + 19, zLogCold = area.minZ + 22, zLogHeat = area.minZ + 25;
        float ins = LeanToCover.Props(Kit.Def(WoodDef)).insulationC;
        float comfy = ThingDefOf.Human.GetStatValueAbstract(StatDefOf.ComfyTemperatureMin);
        float comfyMax = ThingDefOf.Human.GetStatValueAbstract(StatDefOf.ComfyTemperatureMax);
        AmbientOverride.Install();
        try
        {
            // ---- canary + inspect ------------------------------------------------------------------------------------------
            var c = ctx.Begin(Canary);
            var stat = StatDefOf.ComfyTemperatureMin;
            c.Step(stat.parts != null && stat.parts.Any(p => p is StatPart_LeanTo l && !l.heat), "the min comfortable temperature stat has the lean-to part");
            var maxStat = StatDefOf.ComfyTemperatureMax;
            c.Step(maxStat.parts != null && maxStat.parts.Any(p => p is StatPart_LeanTo l && l.heat), "the max comfortable temperature stat has the lean-to heat part");
            c.Expect("insulation", 5f).Observe("insulation", ins);
            c.Step(ins == 5f, "the wood lean-to's def insulation is 5 C");
            c.Observe("human comfy min", comfy);
            c.Conclude();

            var ic = ctx.Begin(Inspect);
            var showcase = LeanToKit.SpawnLeanTo(ctx, new IntVec3(x0 + 12, 0, zStat), Rot4.South);
            string text = showcase.GetInspectString();
            ic.Observe("inspect", text);
            ic.Step(text != null && text.Contains("5") && text.Contains("cold") && text.Contains("heat") && text.Contains("outside"), "the inspect pane says sleepers don't feel outside and cold and heat bother them 5 C less");
            ic.Conclude();

            // ---- stat line -------------------------------------------------------------------------------------------------
            if (ctx.Applies(Stat))
            {
                var s = ctx.Begin(Stat);
                var coverCell = new IntVec3(x0, 0, zStat);
                LeanToKit.SpawnLeanTo(ctx, coverCell, Rot4.South);
                var covered = Bare(ctx, coverCell);
                var open = Bare(ctx, new IntVec3(x0 + 3, 0, zStat));
                s.Subject(covered, open);
                var keep = Kit.All(LeanToKit.KeepAsleep(covered, null, coverCell), LeanToKit.KeepAsleep(open, null, open.Position));
                var asleep = Wait.Until(() => LeanToKit.Asleep(covered) && LeanToKit.Asleep(open), 3000, keep);
                yield return asleep;
                if (Kit.Require(ctx, Stat, (!asleep.TimedOut, "both pawns fell asleep")))
                {
                    yield return Wait.Ticks(5, keep);
                    string lineCovered = Line(covered, out float vCov);
                    string lineOpen = Line(open, out float vOpen);
                    s.Observe("covered asleep", lineCovered ?? "no line").Observe("open asleep", lineOpen ?? "no line");
                    s.Observe("stat covered / open", $"{vCov:F1} / {vOpen:F1}");
                    s.Step(lineCovered != null && lineCovered.Contains("-5"), "asleep under cover the breakdown shows the -5 line");
                    s.Step(lineOpen == null, "asleep in the open there is no lean-to line");
                    string maxCovered = Line(covered, out float vCovMax, StatDefOf.ComfyTemperatureMax);
                    s.Observe("covered asleep max", maxCovered ?? "no line");
                    s.Step(maxCovered != null && maxCovered.Contains("+5"), "asleep under cover the max breakdown shows the +5 line");

                    // Wake the covered pawn and stop re-issuing its sleep job.
                    for (int h = 0; h < 24; h++) covered.timetable?.SetAssignment(h, TimeAssignmentDefOf.Anything);
                    covered.needs.rest.CurLevel = 1f;
                    covered.jobs.EndCurrentJob(JobCondition.InterruptForced);
                    yield return Wait.Ticks(5);
                    string lineAwake = Line(covered, out float vAwake);
                    s.Observe("covered awake", lineAwake ?? "no line").Observe("stat awake", vAwake.ToString("F1"));
                    s.Step(Kit.Require(ctx, Stat, (covered.Awake() && covered.Position == coverCell, "the covered pawn is awake and still on the lean-to cell")), "the pawn woke up under the lean-to");
                    s.Step(lineAwake == null, "awake under cover there is no lean-to line");
                    // The same pawn awake and asleep: in a modpack two generated pawns can differ in base comfort.
                    s.Step(Kit.Near(vAwake - vCov, 5f, 0.05f), "asleep under cover the stat is 5 lower than awake");
                    string maxAwake = Line(covered, out float vAwakeMax, StatDefOf.ComfyTemperatureMax);
                    s.Observe("covered awake max", maxAwake ?? "no line").Observe("max asleep / awake", $"{vCovMax:F1} / {vAwakeMax:F1}");
                    s.Step(maxAwake == null, "awake under cover there is no lean-to line on the max");
                    s.Step(Kit.Near(vCovMax - vAwakeMax, 5f, 0.05f), "asleep under cover the max is 5 higher than awake");
                    s.Conclude();
                }
                covered.Destroy(); open.Destroy();
            }

            // ---- hypothermia -----------------------------------------------------------------------------------------------
            if (ctx.Applies(Hypo))
            {
                var h = ctx.Begin(Hypo);
                var coverCell = new IntVec3(x0, 0, zHypo);
                LeanToKit.SpawnLeanTo(ctx, coverCell, Rot4.South);
                var covered = Bare(ctx, coverCell);
                var open = Bare(ctx, new IntVec3(x0 + 3, 0, zHypo));
                h.Subject(covered, open);
                var keep = Kit.All(LeanToKit.KeepAsleep(covered, null, coverCell), LeanToKit.KeepAsleep(open, null, open.Position));
                var asleep = Wait.Until(() => LeanToKit.Asleep(covered) && LeanToKit.Asleep(open), 3000, keep);
                yield return asleep;
                if (Kit.Require(ctx, Hypo, (!asleep.TimedOut, "both pawns fell asleep")))
                {
                    // Vanilla's rate is max(distance below safe minimum * 6.45e-5, 0.00075) per interval, so the distance must be above
                    // about 11.6 C for the rate to depend on it. 20 C below the open sleeper's safe minimum (comfort - 10); 15 C for the covered one.
                    // Each pawn's own comfort without the lean-to, since in a modpack two generated pawns can differ in cold tolerance.
                    float baseOpen = open.GetStatValue(StatDefOf.ComfyTemperatureMin);
                    float baseCovered = covered.GetStatValue(StatDefOf.ComfyTemperatureMin) + ins;
                    float ambient = baseOpen - 10f - 20f, ambientCovered = baseCovered - 10f - 20f;
                    AmbientOverride.Set(covered, ambientCovered);
                    AmbientOverride.Set(open, ambient);
                    h.Observe("comfort without lean-to covered / open", $"{baseCovered:F1} / {baseOpen:F1}");
                    h.Setup($"Ambient temperature held 30 C below each pawn's own comfort without a lean-to ({ambientCovered:F1} C covered, {ambient:F1} C open) by a test-only patch on Thing.AmbientTemperature");
                    float Sev(Pawn p) => p.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Hypothermia)?.Severity ?? 0f;
                    var rise = Wait.Until(() => Sev(open) >= 0.05f, 6000, keep);
                    yield return rise;
                    float sc = Sev(covered), so = Sev(open);
                    h.Observe("ambient", ambient.ToString("F1")).Observe("severity covered / open", $"{sc:F4} / {so:F4}");
                    h.Expect("covered", "lower severity than open");
                    h.Step(so >= 0.05f, "the open sleeper developed hypothermia");
                    h.Step(sc < so, "the covered sleeper's hypothermia is lower than the open sleeper's at the same temperature");
                    h.Conclude();
                }
                AmbientOverride.Clear(covered); AmbientOverride.Clear(open);
                covered.Destroy(); open.Destroy();
            }

            // ---- cold and heat thoughts ------------------------------------------------------------------------------------
            if (ctx.Applies(Cold))
                foreach (var w in Thought(ctx, Cold, ThoughtDefOf.SleptInCold, x0, zCold, comfy, -1f, ins)) yield return w;
            if (ctx.Applies(Heat))
                foreach (var w in Thought(ctx, Heat, ThoughtDefOf.SleptInHeat, x0, zHeat, comfyMax, +1f, ins)) yield return w;

            // ---- brush and log tiers (ticket 11) ---------------------------------------------------------------------------
            // 1 C inside and 1 C past each tier's own insulation: 2 and 4 C for brush (3 C), 7 and 9 C for log (8 C).
            foreach (var (id, def, thought, z, limit, sign, line) in new[]
            {
                (BrushCold, BrushDef, ThoughtDefOf.SleptInCold, zBrushCold, comfy, -1f, true), (BrushHeat, BrushDef, ThoughtDefOf.SleptInHeat, zBrushHeat, comfyMax, +1f, false),
                (LogCold, LogDef, ThoughtDefOf.SleptInCold, zLogCold, comfy, -1f, true), (LogHeat, LogDef, ThoughtDefOf.SleptInHeat, zLogHeat, comfyMax, +1f, false),
            })
            {
                if (!ctx.Applies(id)) continue;
                float tierIns = LeanToCover.Props(Kit.Def(def)).insulationC;
                foreach (var w in Thought(ctx, id, thought, x0, z, limit, sign, tierIns, line ? StatLineCheck : null, null, 1f, def)) yield return w;
            }

            // ---- def insulation override -----------------------------------------------------------------------------------
            // The cold-thought case again with the wood def's insulation raised to 8 C, restored afterwards.
            if (ctx.Applies(Override))
            {
                var props = LeanToCover.Props(Kit.Def(WoodDef));
                props.insulationC = OverrideC;
                try
                {

                    foreach (var w in Thought(ctx, Override, ThoughtDefOf.SleptInCold, x0, zOverride, comfy, -1f, OverrideC, StatLineCheck, $"Test raised {WoodDef}'s insulationC from {ins:F0} to {OverrideC:F0} C for this case, restored after it")) yield return w;
                }
                finally { props.insulationC = ins; }
            }
        }
        finally { AmbientOverride.Remove(); }
    }

    // While all four are asleep, the covered sleeper's min breakdown line shows the insulation.
    private static void StatLineCheck(CaseScope k, Pawn covered, float insulation)
    {
        string line = Line(covered, out _);
        k.Observe("covered asleep line", line ?? "no line");
        k.Step(line != null && line.Contains("-" + insulation.ToString("F0")), $"asleep under cover the breakdown shows the -{insulation:F0} line");
    }

    // Four sleepers, 2 C inside and 2 C past the lean-to's insulation beyond the race's comfort limit (vanilla's thought threshold),
    // with and without a lean-to; for the 5 C wood lean-to that is 3 and 7 C. sign -1 is below the cold limit, +1 above the heat limit.
    private static IEnumerable<Wait> Thought(BatchContext ctx, string id, ThoughtDef thought, int x0, int z, float limit, float sign, float insulation,
        Action<CaseScope, Pawn, float> whileAsleep = null, string note = null, float margin = 2f, string leanToDef = "LeanTo_LeanTo")
    {
        float inside = insulation - margin, outside = insulation + margin;
        var k = ctx.Begin(id);
        if (note != null) k.Setup(note);
        string side = sign < 0 ? "below cold" : "above heat";
        var cells = Enumerable.Range(0, 4).Select(i => new IntVec3(x0 + 3 * i, 0, z)).ToArray();
        LeanToKit.SpawnLeanTo(ctx, cells[0], Rot4.South, leanToDef);
        LeanToKit.SpawnLeanTo(ctx, cells[2], Rot4.South, leanToDef);
        var pawns = cells.Select(cell => Bare(ctx, cell)).ToArray();   // covered3, open3, covered7, open7
        k.Subject(pawns);
        float[] past = { inside, inside, outside, outside };
        for (int i = 0; i < 4; i++) AmbientOverride.Set(pawns[i], limit + sign * past[i]);
        k.Setup($"{leanToDef} for the covered pawns. Ambient temperature held at {limit + sign * inside:F1} C ({inside:F0} {side} comfort) for pawns 1-2 and {limit + sign * outside:F1} C ({outside:F0} {side}) for pawns 3-4; pawns 1 and 3 are under lean-tos");
        var keeps = Kit.All(pawns.Select((p, i) => LeanToKit.KeepAsleep(p, null, cells[i])).ToArray());
        var applied = Wait.Until(() => pawns.All(p => p.mindState.applyBedThoughtsOnLeave), 16000, keeps);
        yield return applied;
        bool ok = !applied.TimedOut;
        if (ok && whileAsleep != null) whileAsleep(k, pawns[0], insulation);
        foreach (var p in pawns)
        {
            p.needs.rest.CurLevel = 1f;
            for (int hr = 0; hr < 24; hr++) p.timetable?.SetAssignment(hr, TimeAssignmentDefOf.Anything);
        }
        var woke = Wait.Until(() => pawns.All(p => p.CurJobDef != JobDefOf.LayDown), 4000, () => { foreach (var p in pawns) if (p.needs.food != null) p.needs.food.CurLevelPercentage = 1f; });
        yield return woke;
        ok &= !woke.TimedOut;
        if (Kit.Require(ctx, id, (ok, "all four pawns fell asleep, had the thoughts applied and woke")))
        {
            int Cd(int i) => LeanToKit.Copies(pawns[i], thought);
            string label = thought.defName;
            string a = $"{inside:F0} {side}", b = $"{outside:F0} {side}";
            k.Observe($"{a}: covered / open", $"{Cd(0)} / {Cd(1)}").Observe($"{b}: covered / open", $"{Cd(2)} / {Cd(3)}");
            k.Expect($"{a}: covered / open", "0 / 1").Expect($"{b}: covered / open", "1 / 1");
            k.Step(Cd(1) == 1, $"{a} comfort without a lean-to: {label}");
            k.Step(Cd(0) == 0, $"{a} comfort under a lean-to: no {label}");
            k.Step(Cd(3) == 1, $"{b} comfort without a lean-to: {label}");
            k.Step(Cd(2) == 1, $"{b} comfort under a lean-to: still {label}");
            k.Conclude();
        }
        foreach (var p in pawns) AmbientOverride.Clear(p);
    }

    // The "Sleeping under a lean-to" line of a comfortable temperature breakdown (the min by default), or null.
    internal static string Line(Pawn pawn, out float value, StatDef stat = null)
    {
        stat ??= StatDefOf.ComfyTemperatureMin;
        value = pawn.GetStatValue(stat, applyPostProcess: true, cacheStaleAfterTicks: 0);
        string text = stat.Worker.GetExplanationFull(StatRequest.For(pawn), stat.toStringNumberSense, value);
        return text.Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l.Contains("Sleeping under a lean-to"));
    }
}
