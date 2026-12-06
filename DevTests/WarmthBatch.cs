using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorldDevTests;
using Verse;
using Verse.AI;

namespace LeanTo.DevTests;

/// <summary>Ticket 02: 5 C of warmth under a lean-to, for "Slept in the cold", the comfort stat and hypothermia.</summary>
public sealed class WarmthBatch : LeanToBatch
{
    private const string P = "leanto.warmth.";
    private const string Canary = P + "canary", Cold = P + "cold-thought", Stat = P + "stat-line", Hypo = P + "hypothermia", Inspect = P + "inspect";

    public override string Id => "leanto-warmth";
    public override int RunAllOrder => 20;
    public override int SegmentCount => 1;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(Canary, Levels.Mechanical, "the comfort stat has the lean-to part and the warmth constant is 5 C"),
        new PlannedCase(Inspect, Levels.PlayerWorkflow, "the lean-to's inspect pane states the effect and the 5 C"),
        new PlannedCase(Stat, Levels.PlayerWorkflow, "asleep under a lean-to the min comfortable temperature breakdown shows -5 C; awake, or asleep in the open, it does not"),
        new PlannedCase(Hypo, Levels.PlayerWorkflow, "at the same freezing temperature hypothermia rises more slowly for a pawn asleep under a lean-to than for one in the open"),
        new PlannedCase(Cold, Levels.PlayerWorkflow, "3 C below cold comfort: Slept in the cold without a lean-to only; 7 C below: both"),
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
        var area = Kit.Area(ctx, 16, 9);
        yield return Wait.Ticks(1);
        int x0 = area.minX + 1;
        int zStat = area.minZ + 1, zHypo = area.minZ + 4, zCold = area.minZ + 7;
        float comfy = ThingDefOf.Human.GetStatValueAbstract(StatDefOf.ComfyTemperatureMin);
        AmbientOverride.Install();
        try
        {
            // ---- canary + inspect ------------------------------------------------------------------------------------------
            var c = ctx.Begin(Canary);
            var stat = StatDefOf.ComfyTemperatureMin;
            c.Step(stat.parts != null && stat.parts.Any(p => p is StatPart_LeanTo), "the min comfortable temperature stat has the lean-to part");
            c.Expect("warmth", 5f).Observe("warmth", LeanToCover.WarmthC);
            c.Step(LeanToCover.WarmthC == 5f, "the warmth constant is 5 C");
            c.Observe("human comfy min", comfy);
            c.Conclude();

            var ic = ctx.Begin(Inspect);
            var showcase = LeanToKit.SpawnLeanTo(ctx, new IntVec3(x0 + 12, 0, zStat), Rot4.South);
            string text = showcase.GetInspectString();
            ic.Observe("inspect", text);
            ic.Step(text != null && text.Contains("5") && text.Contains("warmer") && text.Contains("outside"), "the inspect pane says sleepers don't feel outside and are 5 C warmer");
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
                    s.Step(Kit.Near(vOpen - vCov, 5f, 0.05f), "the stat is 5 lower under cover");

                    // Wake the covered pawn and stop re-issuing its sleep job.
                    for (int h = 0; h < 24; h++) covered.timetable?.SetAssignment(h, TimeAssignmentDefOf.Anything);
                    covered.needs.rest.CurLevel = 1f;
                    covered.jobs.EndCurrentJob(JobCondition.InterruptForced);
                    yield return Wait.Ticks(5);
                    string lineAwake = Line(covered, out float vAwake);
                    s.Observe("covered awake", lineAwake ?? "no line").Observe("stat awake", vAwake.ToString("F1"));
                    s.Step(Kit.Require(ctx, Stat, (covered.Awake() && covered.Position == coverCell, "the covered pawn is awake and still on the lean-to cell")), "the pawn woke up under the lean-to");
                    s.Step(lineAwake == null, "awake under cover there is no lean-to line");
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
                    float ambient = comfy - 10f - 20f;
                    AmbientOverride.Set(covered, ambient);
                    AmbientOverride.Set(open, ambient);
                    h.Setup($"Ambient temperature for both pawns held at {ambient:F1} C by a test-only patch on Thing.AmbientTemperature");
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

            // ---- cold thought ----------------------------------------------------------------------------------------------
            if (ctx.Applies(Cold))
            {
                var k = ctx.Begin(Cold);
                var cells = Enumerable.Range(0, 4).Select(i => new IntVec3(x0 + 3 * i, 0, zCold)).ToArray();
                LeanToKit.SpawnLeanTo(ctx, cells[0], Rot4.South);
                LeanToKit.SpawnLeanTo(ctx, cells[2], Rot4.South);
                var pawns = cells.Select(cell => Bare(ctx, cell)).ToArray();   // covered3, open3, covered7, open7
                k.Subject(pawns);
                float[] below = { 3f, 3f, 7f, 7f };
                for (int i = 0; i < 4; i++) AmbientOverride.Set(pawns[i], comfy - below[i]);
                k.Setup($"Ambient temperature held at {comfy - 3f:F1} C (3 below comfort) for pawns 1-2 and {comfy - 7f:F1} C (7 below) for pawns 3-4; pawns 1 and 3 are under lean-tos");
                var keeps = Kit.All(pawns.Select((p, i) => LeanToKit.KeepAsleep(p, null, cells[i])).ToArray());
                var applied = Wait.Until(() => pawns.All(p => p.mindState.applyBedThoughtsOnLeave), 16000, keeps);
                yield return applied;
                bool ok = !applied.TimedOut;
                foreach (var p in pawns)
                {
                    p.needs.rest.CurLevel = 1f;
                    for (int hr = 0; hr < 24; hr++) p.timetable?.SetAssignment(hr, TimeAssignmentDefOf.Anything);
                }
                var woke = Wait.Until(() => pawns.All(p => p.CurJobDef != JobDefOf.LayDown), 4000, () => { foreach (var p in pawns) if (p.needs.food != null) p.needs.food.CurLevelPercentage = 1f; });
                yield return woke;
                ok &= !woke.TimedOut;
                if (Kit.Require(ctx, Cold, (ok, "all four pawns fell asleep, had the thoughts applied and woke")))
                {
                    int Cd(int i) => LeanToKit.Copies(pawns[i], ThoughtDefOf.SleptInCold);
                    k.Observe("3 below: covered / open", $"{Cd(0)} / {Cd(1)}").Observe("7 below: covered / open", $"{Cd(2)} / {Cd(3)}");
                    k.Expect("3 below: covered / open", "0 / 1").Expect("7 below: covered / open", "1 / 1");
                    k.Step(Cd(1) == 1, "3 C below comfort without a lean-to: Slept in the cold");
                    k.Step(Cd(0) == 0, "3 C below comfort under a lean-to: no Slept in the cold");
                    k.Step(Cd(3) == 1, "7 C below comfort without a lean-to: Slept in the cold");
                    k.Step(Cd(2) == 1, "7 C below comfort under a lean-to: still Slept in the cold");
                    k.Conclude();
                }
                foreach (var p in pawns) AmbientOverride.Clear(p);
            }
        }
        finally { AmbientOverride.Remove(); }
    }

    // The "Sleeping under a lean-to" line of the min comfortable temperature breakdown, or null.
    internal static string Line(Pawn pawn, out float value)
    {
        var stat = StatDefOf.ComfyTemperatureMin;
        value = pawn.GetStatValue(stat, applyPostProcess: true, cacheStaleAfterTicks: 0);
        string text = stat.Worker.GetExplanationFull(StatRequest.For(pawn), stat.toStringNumberSense, value);
        return text.Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l.Contains("Sleeping under a lean-to"));
    }
}
