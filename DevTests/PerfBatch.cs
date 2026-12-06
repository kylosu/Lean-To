using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorldDevTests;
using Verse;

namespace LeanTo.DevTests;

/// <summary>
/// Ticket 07: what Lean-To adds to the two paths it patches, with 50 colonists asleep under lean-tos (a large colony's worst case:
/// every pawn covered, so every read runs the covered branch). Timed with Stopwatch, no Dubs; the shared perf batch covers ms/tick.
/// </summary>
public sealed class PerfBatch : LeanToBatch
{
    private const string StatCase = "perf.stat-part", PostfixCase = "perf.apply-bed-thoughts", CoverCase = "perf.cover-lookup";
    private const int Pawns = 50;
    // Budgets are for the whole 50-pawn situation, leaving room for other mods on the same paths.
    private const double StatBudgetMs = 0.5;      // one pass of 50 comfort-stat reads
    private const double PostfixBudgetMs = 0.5;   // 50 pawns waking in the same hour
    private const double CoverBudgetMs = 0.1;     // 50 covered-cell lookups

    public override string Id => "leanto-perf";
    public override int RunAllOrder => 90;
    public override int SegmentCount => 1;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(StatCase, Levels.Mechanical, $"{Pawns} covered sleepers: the StatPart adds under {StatBudgetMs} ms to one pass of {Pawns} comfort-stat reads"),
        new PlannedCase(PostfixCase, Levels.Mechanical, $"the ApplyBedThoughts postfix adds under {PostfixBudgetMs} ms across {Pawns} covered pawns waking"),
        new PlannedCase(CoverCase, Levels.Mechanical, $"{Pawns} covered-cell lookups take under {CoverBudgetMs} ms, so the cell scan needs no map grid"),
    };

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        var pawns = new List<Pawn>();
        var stat = StatDefOf.ComfyTemperatureMin;
        var removed = new List<StatPart>();
        try
        {
            foreach (var w in LeanToKit.Camp(ctx, Pawns, pawns)) yield return w;
            yield return Wait.Ticks(5);

            // ---- stat part: read through the worker so the stat cache can't hide the part ----------------------------------
            var s = ctx.Begin(StatCase);
            s.Subject(pawns[0]);
            void Pass() { foreach (var p in pawns) stat.Worker.GetValue(StatRequest.For(p)); }
            s.Step(pawns.All(p => LeanToCover.IsCovered(p) && !p.Awake()), "all 50 pawns are covered and asleep, so every read takes the covered branch");
            const int passes = 200;
            double with = PerfTiming.MsPerCall(Pass, passes);
            foreach (var part in stat.parts.OfType<StatPart_LeanTo>().ToList()) { stat.parts.Remove(part); removed.Add(part); }
            double without = PerfTiming.MsPerCall(Pass, passes);
            foreach (var part in removed) stat.parts.Add(part);
            removed.Clear();
            double added = with - without;
            s.Observe("pawns", Pawns).Observe("withPartMsPerPass", with).Observe("withoutPartMsPerPass", without).Observe("addedMsPerPass", added)
                .Evidence($"{Pawns} covered sleepers, median of 5 rounds of {passes} passes: {CaseScope.Format(with)} ms with the part, {CaseScope.Format(without)} ms without, {CaseScope.Format(added / Pawns)} ms added per read");
            s.Expect("addedMsPerPass", $"< {StatBudgetMs}").Step(added < StatBudgetMs, $"the part adds under {StatBudgetMs} ms to a pass of {Pawns} reads");
            s.Conclude();

            // ---- postfix: the original with and without our patch, for a covered pawn -------------------------------------
            var b = ctx.Begin(PostfixCase);
            var original = AccessTools.Method(typeof(Toils_LayDown), "ApplyBedThoughts");
            var args = original.GetParameters().Select(_ => (object)null).ToArray();
            int next = 0;
            void CallOnce()
            {
                args[0] = pawns[next++ % Pawns];
                original.Invoke(null, args);
            }
            var cost = PerfTiming.PatchCost(original, CallOnce, calls: 500);
            cost.Report(b, Pawns, "50 covered colonists waking in the same hour");
            b.Expect("addedMsAtScale", $"< {PostfixBudgetMs}").Step(cost.AddedMsPerCall * Pawns < PostfixBudgetMs, $"the postfix adds under {PostfixBudgetMs} ms for {Pawns} wake-ups");
            b.Conclude();

            // ---- cover lookup alone ---------------------------------------------------------------------------------------
            var l = ctx.Begin(CoverCase);
            int hits = 0;
            void Lookups() { foreach (var p in pawns) if (LeanToCover.IsCovered(p)) hits++; }
            double look = PerfTiming.MsPerCall(Lookups, 2000);
            l.Observe("lookupsPerPass", Pawns).Observe("msPerPass", look).Observe("msPerLookup", look / Pawns)
                .Evidence($"{Pawns} covered lookups per pass, median of 5 rounds of 2000 passes: {CaseScope.Format(look)} ms per pass, {CaseScope.Format(look / Pawns)} ms per lookup");
            l.Step(hits > 0, "the lookups found cover");
            l.Expect("msPerPass", $"< {CoverBudgetMs}").Step(look < CoverBudgetMs, $"{Pawns} lookups take under {CoverBudgetMs} ms");
            l.Conclude();
        }
        finally
        {
            foreach (var part in removed) stat.parts.Add(part);
            foreach (var p in pawns) if (!p.Destroyed) p.Destroy();
        }
    }
}
