using System;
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

    internal static void Report(int ranTicks, string note)
    {
        var sb = new StringBuilder();
        sb.AppendLine("save: " + save);
        sb.AppendLine("note: " + note);
        sb.AppendLine("ticksRun: " + ranTicks);
        sb.AppendLine("activeMods: " + string.Join(", ", ModsConfig.ActiveModsInLoadOrder.Select(m => m.PackageId)));
        var map = Find.Maps.FirstOrDefault(m => m.IsPlayerHome) ?? Find.CurrentMap;
        Check(sb, map != null && ranTicks >= RunTicks, $"the save loaded and ran {RunTicks} ticks");
        if (map != null)
        {
            var leftovers = map.listerThings.AllThings.Where(t => t.def.defName.StartsWith("LeanTo_")).ToList();
            Check(sb, leftovers.Count == 0, "no lean-to thing is left on the map");
            var beds = map.listerBuildings.allBuildingsColonist.OfType<Building_Bed>().ToList();
            sb.AppendLine("beds: " + string.Join(", ", beds.Select(b => b.def.defName)));
            Check(sb, beds.Count >= 2, "the beds the lean-tos stood over are still there");
            var colonists = map.mapPawns.FreeColonistsSpawned.ToList();
            Check(sb, colonists.Count > 0 && colonists.All(p => !p.Dead), "the colonists are alive");
            foreach (var pawn in colonists)
                sb.AppendLine($"  colonist {pawn.LabelShort}: job {pawn.CurJobDef?.defName ?? "none"}");
        }
        var messages = Log.Messages.ToList();
        var errors = messages.Where(m => m.type == LogMessageType.Error).ToList();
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
