using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorldDevTests;
using Verse;
using Verse.AI;

namespace LeanTo.DevTests;

/// <summary>Ticket 02: a gene that shifts cold comfort still moves the lean-to's cold-thought threshold. Needs Biotech (mod set "biotech").</summary>
public sealed class GeneWarmthBatch : LeanToBatch
{
    private const string Gene = "leanto.warmth.gene-threshold";

    public override string Id => "leanto-warmth-genes";
    public override int RunAllOrder => 21;
    public override int SegmentCount => 1;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(Gene, Levels.PlayerWorkflow, "a pawn with a -10 C cold-comfort gene, 3 C below its shifted threshold: Slept in the cold without a lean-to, none under one"),
    };

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        var area = Kit.Area(ctx, 8, 4);
        yield return Wait.Ticks(1);
        var g = ctx.Begin(Gene);
        var geneDef = DefDatabase<GeneDef>.GetNamedSilentFail("MinTemp_SmallDecrease");
        if (!Kit.Require(ctx, Gene, (ModsConfig.BiotechActive && geneDef != null, "Biotech is active and the gene def exists"))) yield break;

        AmbientOverride.Install();
        try
        {
            int z = area.CenterCell.z, x0 = area.minX + 1;
            var cells = new[] { new IntVec3(x0, 0, z), new IntVec3(x0 + 3, 0, z) };
            LeanToKit.SpawnLeanTo(ctx, cells[0], Rot4.South);
            var pawns = cells.Select(c => WarmthBatch.Bare(ctx, c)).ToArray();   // covered, open
            foreach (var p in pawns)
            {
                foreach (var existing in p.genes.GenesListForReading.ToList()) p.genes.RemoveGene(existing);
                p.genes.AddGene(geneDef, xenogene: true);
            }
            g.Subject(pawns);
            float raceComfy = ThingDefOf.Human.GetStatValueAbstract(StatDefOf.ComfyTemperatureMin);
            float shifted = raceComfy - 10f;                       // the gene's -10 moves the threshold
            float ambient = shifted - 3f;                          // 3 below the shifted threshold, 13 below the plain race value
            foreach (var p in pawns) AmbientOverride.Set(p, ambient);
            g.Setup($"Pawns carry gene MinTemp_SmallDecrease (-10 C); ambient held at {ambient:F1} C, 3 below the shifted threshold {shifted:F1}");
            var keeps = Kit.All(LeanToKit.KeepAsleep(pawns[0], null, cells[0]), LeanToKit.KeepAsleep(pawns[1], null, cells[1]));
            var applied = Wait.Until(() => pawns.All(p => p.mindState.applyBedThoughtsOnLeave), 16000, keeps);
            yield return applied;
            bool ok = !applied.TimedOut;
            foreach (var p in pawns)
            {
                p.needs.rest.CurLevel = 1f;
                for (int h = 0; h < 24; h++) p.timetable?.SetAssignment(h, TimeAssignmentDefOf.Anything);
            }
            var woke = Wait.Until(() => pawns.All(p => p.CurJobDef != JobDefOf.LayDown), 4000, () => { foreach (var p in pawns) if (p.needs.food != null) p.needs.food.CurLevelPercentage = 1f; });
            yield return woke;
            ok &= !woke.TimedOut;
            if (Kit.Require(ctx, Gene, (ok, "both pawns fell asleep, had the thoughts applied and woke")))
            {
                int cov = LeanToKit.Copies(pawns[0], ThoughtDefOf.SleptInCold), open = LeanToKit.Copies(pawns[1], ThoughtDefOf.SleptInCold);
                g.Expect("covered / open", "0 / 1").Observe("covered / open", $"{cov} / {open}");
                g.Step(open == 1, "without a lean-to the pawn gets Slept in the cold below its shifted threshold");
                g.Step(cov == 0, "under a lean-to the shifted threshold, not the plain race value, decides: no Slept in the cold");
                g.Conclude();
            }
            foreach (var p in pawns) AmbientOverride.Clear(p);
        }
        finally { AmbientOverride.Remove(); }
    }
}
