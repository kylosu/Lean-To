using System;
using System.Collections.Generic;
using System.Linq;
using RimWorldDevTests;
using Verse;

namespace LeanTo.DevTests;

/// <summary>A Lean-To batch. Batches are found by reflection, so a new area adds a file with a subclass and edits nothing here.</summary>
public abstract class LeanToBatch : Batch
{
    public virtual int RunAllOrder => 100;
    public virtual bool InRunAll => true;
}

public sealed class ModHarness : HarnessSettings
{
    public override string DisplayName => "Lean-To";
    public override string ArgPrefix => "leanto";
    public override string PackageId => "kylemhb.leanto";
    public override Type ProductionType => typeof(LeanToMod);
    public override string IdentityPrefix => "LeanToTest-";
    public override string EvidenceFolder => "LeanToTests";
    public override string ColonyName => "Lean-To Test Colony";
    public override string ErrorMarker => "LeanTo";
    public override bool FailOnModErrors => true;
    // Keep equal to deploy.ps1's folders and devtests.json's runtimeFolders and runtimeFiles.
    public override string[] RuntimeFolders => new[] { "About", "1.7", "Defs", "Patches", "Languages", "Textures" };
    public override string[] RuntimeFiles => new[] { "LoadFolders.xml", "LICENSE" };

    private static List<LeanToBatch> Found() => typeof(ModHarness).Assembly.GetTypes()
        .Where(t => !t.IsAbstract && typeof(LeanToBatch).IsAssignableFrom(t))
        .Select(t => (LeanToBatch)Activator.CreateInstance(t))
        .OrderBy(b => b.RunAllOrder).ThenBy(b => b.Id, StringComparer.Ordinal)
        .ToList();

    // The shared perf batch measures ms/tick, so give it a colony where the mod is doing its work: 50 sleepers under lean-tos.
    // LEANTO_PERF_EMPTY=1 in the launching shell (fresh process) measures a colony with no lean-to instead, the idle cost: the
    // quickstart colonists asleep on bare ground, since a sleeping pawn is the one the stat part looks up cover for.
    public override IEnumerable<Wait> PerfSetup(BatchContext context) =>
        Environment.GetEnvironmentVariable("LEANTO_PERF_EMPTY") == "1"
            ? LeanToKit.GroundSleepers(context)
            : LeanToKit.Camp(context, 50, new List<Pawn>());

    public override IEnumerable<Batch> CreateBatches() => Found();

    // Test-only patches outlive a batch that stops early, so take them off here too.
    public override void OnBatchEnd()
    {
        WorkPriorityOverride.Remove();
        AmbientOverride.Remove();
    }

    public override IEnumerable<string> RunAll => Found().Where(b => b.InRunAll).Select(b => b.Id);
}
