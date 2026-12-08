using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorldDevTests;
using Verse;

namespace LeanTo.DevTests;

/// <summary>
/// Ticket 07: a lean-to over a bed and a wide lean-to over a double bed, each with a colonist asleep, survive the runner's save and
/// load. The runner archives the save under the run's saves folder; tools/removal-check loads that save with Lean-To removed. The
/// harness cannot load without the mod (its runner ships inside it), so removal is checked by that tool, not here.
/// </summary>
public sealed class SavesBatch : LeanToBatch
{
    private const string Reload = "leanto.saves.reload-keeps-lean-tos";
    private const string NoModClass = "leanto.saves.no-mod-class";

    public override string Id => "leanto-saves";
    public override int RunAllOrder => 95;
    public override int SegmentCount => 2;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(Reload, Levels.Mechanical, "after save and load: the lean-to over a bed and the wide lean-to over a double bed are back over their beds, and the colonists are still asleep or alive"),
        // Ticket 09: a saved thing names its class; a class only Lean-To has can't load once the mod is removed. Vanilla classes fall back cleanly.
        new PlannedCase(NoModClass, Levels.Mechanical, "both lean-tos are vanilla classes, so a save names no Lean-To class"),
    };

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        var map = ctx.Map;
        if (index == 0)
        {
            var area = Kit.Area(ctx, 12, 8);
            yield return Wait.Ticks(1);
            int z = area.CenterCell.z;
            var singleCell = new IntVec3(area.minX + 2, 0, z);
            var doubleCell = new IntVec3(area.minX + 7, 0, z);
            PlacementKit.Clear(ctx, CellRect.CenteredOn(singleCell, 3));
            PlacementKit.Clear(ctx, CellRect.CenteredOn(doubleCell, 3));
            var single = (Building_Bed)PlacementKit.SpawnBed(ctx, "Bed", singleCell, Rot4.South);
            var dbl = (Building_Bed)PlacementKit.SpawnBed(ctx, "DoubleBed", doubleCell, Rot4.South);
            PlacementKit.SpawnLeanTo(ctx, "LeanTo_LeanTo", singleCell, Rot4.South);
            PlacementKit.SpawnLeanTo(ctx, "LeanTo_WideLeanTo", doubleCell, Rot4.South);
            var a = LeanToKit.Sleeper(ctx, single.GetSleepingSlotPos(0));
            var b = LeanToKit.Sleeper(ctx, dbl.GetSleepingSlotPos(0));
            ctx.Remember("single", single.thingIDNumber.ToString());
            ctx.Remember("double", dbl.thingIDNumber.ToString());
            ctx.Remember("pawnA", a.thingIDNumber.ToString());
            ctx.Remember("pawnB", b.thingIDNumber.ToString());
            var asleep = Wait.Until(() => LeanToKit.Asleep(a) && LeanToKit.Asleep(b), 4000, Kit.All(LeanToKit.KeepAsleep(a, single, default), LeanToKit.KeepAsleep(b, dbl, default)));
            yield return asleep;
            if (asleep.TimedOut) throw new SetupException("the sleepers did not fall asleep before the save");
            yield return Wait.Reload();
            yield break;
        }

        var c = ctx.Begin(Reload);
        Thing ById(string key) => map.listerThings.AllThings.FirstOrDefault(t => t.thingIDNumber.ToString() == ctx.Recall(key));
        var single2 = ById("single") as Building_Bed;
        var double2 = ById("double") as Building_Bed;
        var pawnA = map.mapPawns.AllPawnsSpawned.FirstOrDefault(p => p.thingIDNumber.ToString() == ctx.Recall("pawnA"));
        var pawnB = map.mapPawns.AllPawnsSpawned.FirstOrDefault(p => p.thingIDNumber.ToString() == ctx.Recall("pawnB"));
        bool Covered(Thing bed, string def) => bed != null && bed.OccupiedRect().Cells.Any(cell => cell.GetThingList(map).Any(t => t.def.defName == def));
        c.Observe("singleBed", single2 == null ? "missing" : single2.def.defName).Observe("doubleBed", double2 == null ? "missing" : double2.def.defName)
            .Observe("pawns", $"{pawnA?.LabelShort ?? "missing"}, {pawnB?.LabelShort ?? "missing"}");
        c.Step(Covered(single2, "LeanTo_LeanTo"), "the lean-to is back over its bed");
        c.Step(Covered(double2, "LeanTo_WideLeanTo"), "the wide lean-to is back over its double bed");
        c.Step(pawnA != null && pawnB != null && !pawnA.Dead && !pawnB.Dead, "both sleepers are back and alive");
        c.Step(pawnA != null && pawnB != null && LeanToCover.IsCovered(pawnA) && LeanToCover.IsCovered(pawnB), "both still count as covered");
        c.Conclude();

        var n = ctx.Begin(NoModClass);
        var leanTos = map.listerThings.AllThings.Where(t => t.def.defName.StartsWith("LeanTo_")).ToList();
        n.Observe("classes", string.Join(", ", leanTos.Select(t => t.def.defName + "=" + t.GetType().FullName)));
        n.Step(leanTos.Count == 2, "both lean-tos are on the map");
        n.Step(leanTos.All(t => t.GetType().Assembly != typeof(LeanToMod).Assembly), "no lean-to is an instance of a Lean-To class");
        n.Conclude();
    }
}
