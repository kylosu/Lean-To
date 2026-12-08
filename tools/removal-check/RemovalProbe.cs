using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using RimWorld;
using Verse;

namespace LeanToRemovalProbe;

// Developer-only mod for the save-removal check; never shipped. Adapted from Loot Scavenging's probe. With Lean-To turned off,
// it loads the save named by -removalProbeSave=<name>, lets the game run a few hundred ticks, writes what the map kept to
// -removalProbeOut=<file> and quits. Without those arguments it does nothing. tools/removal-check/removal_check.py drives it.
// The save comes from the leanto-saves batch: a lean-to over a bed, a wide lean-to over a double bed, and a colonist asleep in each.
[StaticConstructorOnStartup]
public static class RemovalProbe
{
    internal const int RunTicks = 600, FrameLimit = 20000;

    private static readonly string save = Arg("removalProbeSave");
    private static readonly string output = Arg("removalProbeOut");
    // -removalProbeWithLeanTo=1: Lean-To stays active, to check that an older save still loads and its lean-tos still cover.
    private static readonly bool withLeanTo = Arg("removalProbeWithLeanTo") == "1";
    private static string coverAtLoad = "not observed";

    static RemovalProbe()
    {
        if (save == null || output == null) return;
        Log.Message("[RemovalProbe] loading save " + save); // not translated
        // Waylith skips every frame while the window is unfocused unless run-in-background is on, and Prefs.Apply resets the
        // engine flag from prefs a few frames in. The probe's save-data folder is its own, so setting the pref is safe.
        Prefs.RunInBackground = true;
        UnityEngine.Application.runInBackground = true;
        LongEventHandler.ExecuteWhenFinished(() => GameDataSaveLoader.LoadGame(save));
    }

    public static bool Active => save != null && output != null;

    private static string Arg(string name)
    {
        string prefix = "-" + name + "=";
        return Environment.GetCommandLineArgs().FirstOrDefault(a => a.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))?.Substring(prefix.Length);
    }

    private static void Check(StringBuilder sb, bool holds, string what) => sb.AppendLine((holds ? "PASS " : "FAIL ") + what);

    private static List<Thing> LeanTos(Map map) => map.listerThings.AllThings.Where(t => t.def.defName.StartsWith("LeanTo_")).ToList();

    /// <summary>On the first playing frame, before anyone wakes and walks off: is each sleeper on a lean-to covered? Lean-To's own
    /// check is called by reflection, as the probe can't reference a mod that is absent in removal mode.</summary>
    internal static void ObserveCoverAtLoad()
    {
        if (!withLeanTo) return;
        var map = Find.Maps.FirstOrDefault(m => m.IsPlayerHome) ?? Find.CurrentMap;
        var isCovered = GenTypes.GetTypeInAnyAssembly("LeanTo.LeanToCover")?.GetMethod("IsCovered");
        if (map == null || isCovered == null)
        {
            coverAtLoad = "no map or no LeanTo.LeanToCover.IsCovered";
            return;
        }
        var under = map.mapPawns.FreeColonistsSpawned.Where(p => LeanTos(map).Any(l => l.OccupiedRect().Contains(p.Position))).ToList();
        coverAtLoad = $"{under.Count} on lean-tos, covered: " + string.Join(", ", under.Select(p => p.LabelShort + "=" + isCovered.Invoke(null, new object[] { p })));
    }

    internal static void Report(int ranTicks, string note)
    {
        var sb = new StringBuilder();
        sb.AppendLine("save: " + save);
        sb.AppendLine("note: " + note);
        sb.AppendLine("ticksRun: " + ranTicks);
        sb.AppendLine("activeMods: " + string.Join(", ", ModsConfig.ActiveModsInLoadOrder.Select(m => m.PackageId)));
        var map = Find.Maps.FirstOrDefault(m => m.IsPlayerHome) ?? Find.CurrentMap;
        sb.AppendLine("mode: " + (withLeanTo ? "with Lean-To" : "Lean-To removed"));
        Check(sb, map != null && ranTicks >= RunTicks, $"the save loaded and ran {RunTicks} ticks");
        var messages = Log.Messages.ToList();
        var errors = messages.Where(m => m.type == LogMessageType.Error).ToList();
        if (map != null && withLeanTo)
        {
            var leanTos = LeanTos(map);
            sb.AppendLine("lean-tos: " + string.Join(", ", leanTos.Select(t => $"{t.def.defName} ({t.GetType().FullName})")));
            Check(sb, leanTos.Count >= 2, "both lean-tos are back");
            sb.AppendLine("cover at load: " + coverAtLoad);
            Check(sb, coverAtLoad.StartsWith("2 on lean-tos") && !coverAtLoad.Contains("False"), "both sleepers on the lean-tos are covered");
            string marker = "LeanTo_InspectLine".Translate("§").ToString().Split('§')[0];
            var lineCounts = leanTos.Select(t => (t.GetInspectString() ?? "").Split('\n').Count(l => l.Contains(marker))).ToList();
            Check(sb, lineCounts.Count > 0 && lineCounts.All(n => n == 1), "each lean-to's inspect pane shows its line once (" + string.Join(", ", lineCounts) + ")");
            Check(sb, errors.Count == 0, "no errors in the log");
        }
        else if (map != null)
        {
            Check(sb, !errors.Any(e => System.Text.RegularExpressions.Regex.IsMatch(e.text, @"\bLeanTo\.[A-Za-z]")), "no error names a Lean-To class (only its defs)");
            var leftovers = LeanTos(map);
            Check(sb, leftovers.Count == 0, "no lean-to thing is left on the map");
            var beds = map.listerBuildings.allBuildingsColonist.OfType<Building_Bed>().ToList();
            sb.AppendLine("beds: " + string.Join(", ", beds.Select(b => b.def.defName)));
            Check(sb, beds.Count >= 2, "the beds the lean-tos stood over are still there");
            var colonists = map.mapPawns.FreeColonistsSpawned.ToList();
            Check(sb, colonists.Count > 0 && colonists.All(p => !p.Dead), "the colonists are alive");
            foreach (var pawn in colonists)
                sb.AppendLine($"  colonist {pawn.LabelShort}: job {pawn.CurJobDef?.defName ?? "none"}");
        }
        sb.AppendLine($"log: {errors.Count} errors, {messages.Count(m => m.type == LogMessageType.Warning)} warnings");
        foreach (var m in messages.Where(m => m.type != LogMessageType.Message))
        {
            string text = m.text.Length > 600 ? m.text.Substring(0, 600) + " ..." : m.text;
            sb.AppendLine($"  [{m.type}] x{m.repeats} {text.Replace("\r", "").Replace("\n", " | ")}");
        }
        File.WriteAllText(output, sb.ToString());
        Root.Shutdown();
    }

    internal static string Output => output;
}

// Runs the probe's clock once the save is playing. A game component is added to every loaded game, so it needs no save data.
public class RemovalProbeComponent : GameComponent
{
    private int startTick = -1, frames;
    private bool done;

    public RemovalProbeComponent(Game game)
    {
    }

    public override void GameComponentUpdate()
    {
        if (!RemovalProbe.Active || done) return;
        UnityEngine.Application.runInBackground = true;
        if (Current.ProgramState != ProgramState.Playing) return;
        frames++;
        if (startTick < 0)
        {
            startTick = Find.TickManager.TicksGame;
            RemovalProbe.ObserveCoverAtLoad();
            Find.TickManager.CurTimeSpeed = TimeSpeed.Superfast;
        }
        int ran = Find.TickManager.TicksGame - startTick;
        if (ran < RemovalProbe.RunTicks && frames < RemovalProbe.FrameLimit) return;
        done = true;
        try
        {
            RemovalProbe.Report(ran, ran < RemovalProbe.RunTicks ? "frame limit reached first" : "ok"); // not translated
        }
        catch (Exception e)
        {
            File.WriteAllText(RemovalProbe.Output + ".error", e.ToString());
            Root.Shutdown();
        }
    }
}
