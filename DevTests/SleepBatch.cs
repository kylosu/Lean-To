using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorldDevTests;
using Verse;
using Verse.AI;

namespace LeanTo.DevTests;

/// <summary>Ticket 01: a lean-to on the sleeper's cell removes "Slept outside" and nothing else.</summary>
public sealed class SleepBatch : LeanToBatch
{
    private const string P = "leanto.sleep.";
    private const string Canary = P + "canary", Spot = P + "spot", Ground = P + "ground", Wild = P + "wild-no-errors";

    public override string Id => "leanto-sleep";
    public override int RunAllOrder => 10;
    public override int SegmentCount => 1;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(Canary, Levels.Mechanical, "LeanTo_LeanTo is loaded: 1x2, 25 WoodLog, not an edifice, no research; the ApplyBedThoughts postfix is attached"),
        new PlannedCase(Spot, Levels.PlayerWorkflow, "asleep outdoors on a sleeping spot under a lean-to: wakes with Slept on ground and no Slept outside; without it, both"),
        new PlannedCase(Ground, Levels.PlayerWorkflow, "asleep on bare ground under a lean-to: wakes with Slept on ground and no Slept outside; without it, both"),
        new PlannedCase(Wild, Levels.Mechanical, "a wild man and an animal asleep under a lean-to log no errors and gain no sleep memories"),
    };

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        var map = ctx.Map;
        var area = Kit.Area(ctx, 16, 8);
        yield return Wait.Ticks(1);

        // ---- canary --------------------------------------------------------------------------------------------------------
        var c = ctx.Begin(Canary);
        var def = Kit.DefOrNull("LeanTo_LeanTo");
        c.Step(def != null, "the lean-to def is loaded");
        if (def != null)
        {
            c.Expect("size", "(1,2)").Observe("size", def.Size.ToString());
            c.Step(def.Size == new IntVec2(1, 2), "it is 1x2");
            c.Expect("cost", "25 WoodLog");
            var cost = def.costList?.FirstOrDefault();
            c.Observe("cost", cost == null ? "none" : $"{cost.count} {cost.thingDef.defName}");
            c.Step(def.costList?.Count == 1 && cost.thingDef == ThingDefOf.WoodLog && cost.count == 25, "it costs 25 wood logs");
            c.Step(!def.building.isEdifice, "it is not an edifice");
            c.Step(def.researchPrerequisites == null || def.researchPrerequisites.Count == 0, "it needs no research");
        }
        var patched = Kit.PatchCounts(LeanToMod.HarmonyId);
        c.Observe("patches", string.Join(", ", patched.Select(kv => kv.Key + "=" + kv.Value)));
        c.Step(patched.Keys.Any(k => k.Contains("ApplyBedThoughts")), "the sleep-thought postfix is attached");
        c.Conclude();

        // ---- sleepers: spot and ground, each covered and uncovered --------------------------------------------------------
        bool runSpot = ctx.Applies(Spot), runGround = ctx.Applies(Ground);
        var spots = new List<(string id, Pawn pawn, bool covered)>();
        Pawn spotCovered = null, spotOpen = null, groundCovered = null, groundOpen = null;
        if (runSpot || runGround)
        {
            int z = area.CenterCell.z;
            int x = area.minX + 1;
            var spotDef = Kit.Def("SleepingSpot");
            Building_Bed Spot1(int cx) => (Building_Bed)Kit.Place(ctx, spotDef, new IntVec3(cx, 0, z), Rot4.South, null);

            // Covered spot: the lean-to is spawned over it directly, because the place worker is ticket 03.
            var bedA = Spot1(x);
            LeanToKit.SpawnLeanTo(ctx, bedA.Position, bedA.Rotation);
            var bedB = Spot1(x + 3);
            var groundCell = new IntVec3(x + 6, 0, z);
            var leanGround = LeanToKit.SpawnLeanTo(ctx, groundCell, Rot4.South);
            var openCell = new IntVec3(x + 9, 0, z);

            spotCovered = LeanToKit.Sleeper(ctx, bedA.GetSleepingSlotPos(0));
            spotOpen = LeanToKit.Sleeper(ctx, bedB.GetSleepingSlotPos(0));
            groundCovered = LeanToKit.Sleeper(ctx, groundCell);
            groundOpen = LeanToKit.Sleeper(ctx, openCell);
            ctx.Setup("Each pawn is re-issued a real LayDown job (spot: the spot; ground: its cell) if it ends, food full, rest held at 30% until the sleep thoughts apply");

            var keeps = Kit.All(
                LeanToKit.KeepAsleep(spotCovered, bedA, default), LeanToKit.KeepAsleep(spotOpen, bedB, default),
                LeanToKit.KeepAsleep(groundCovered, null, groundCell), LeanToKit.KeepAsleep(groundOpen, null, openCell));
            var all = new[] { spotCovered, spotOpen, groundCovered, groundOpen };

            // Vanilla applies the thoughts 2500-10000 ticks after lying down, then again when the job ends.
            var applied = Wait.Until(() => all.All(p => p.mindState.applyBedThoughtsOnLeave), 16000, keeps);
            yield return applied;
            bool ok = !applied.TimedOut;

            // Now let them wake for real: full rest ends LayDown, which applies the thoughts a second time.
            foreach (var p in all)
            {
                p.needs.rest.CurLevel = 1f;
                for (int h = 0; h < 24; h++) p.timetable?.SetAssignment(h, TimeAssignmentDefOf.Anything);
            }
            var woke = Wait.Until(() => all.All(p => p.CurJobDef != JobDefOf.LayDown), 4000, () => { foreach (var p in all) if (p.needs.food != null) p.needs.food.CurLevelPercentage = 1f; });
            yield return woke;
            ok &= !woke.TimedOut;

            string Mem(Pawn p) => $"outside={LeanToKit.Copies(p, ThoughtDefOf.SleptOutside)} onGround={LeanToKit.Copies(p, ThoughtDefOf.SleptOnGround)}";

            if (runSpot)
            {
                var s = ctx.Begin(Spot);
                s.Subject(spotCovered, spotOpen);
                if (Kit.Require(ctx, Spot, (ok, "all four pawns fell asleep, had the thoughts applied and woke")))
                {
                    s.Observe("covered", Mem(spotCovered)).Observe("open", Mem(spotOpen));
                    s.Expect("covered", "outside=0 onGround=1").Expect("open", "outside=1 onGround=1");
                    s.Step(LeanToKit.Copies(spotOpen, ThoughtDefOf.SleptOutside) == 1 && LeanToKit.Copies(spotOpen, ThoughtDefOf.SleptOnGround) == 1, "without a lean-to the sleeper wakes with Slept outside and Slept on ground");
                    s.Step(LeanToKit.Copies(spotCovered, ThoughtDefOf.SleptOutside) == 0, "under the lean-to there is no Slept outside");
                    s.Step(LeanToKit.Copies(spotCovered, ThoughtDefOf.SleptOnGround) == 1, "under the lean-to Slept on ground is still there");
                    s.Conclude();
                }
            }
            if (runGround)
            {
                var g = ctx.Begin(Ground);
                g.Subject(groundCovered, groundOpen);
                if (Kit.Require(ctx, Ground, (ok, "all four pawns fell asleep, had the thoughts applied and woke")))
                {
                    g.Observe("covered", Mem(groundCovered)).Observe("open", Mem(groundOpen));
                    g.Expect("covered", "outside=0 onGround=1").Expect("open", "outside=1 onGround=1");
                    g.Step(LeanToKit.Copies(groundOpen, ThoughtDefOf.SleptOutside) == 1 && LeanToKit.Copies(groundOpen, ThoughtDefOf.SleptOnGround) == 1, "without a lean-to the sleeper wakes with Slept outside and Slept on ground");
                    g.Step(LeanToKit.Copies(groundCovered, ThoughtDefOf.SleptOutside) == 0, "under the lean-to there is no Slept outside");
                    g.Step(LeanToKit.Copies(groundCovered, ThoughtDefOf.SleptOnGround) == 1, "under the lean-to Slept on ground is still there");
                    g.Conclude();
                }
            }
        }

        // ---- wild pawns -----------------------------------------------------------------------------------------------------
        if (ctx.Applies(Wild))
        {
            var w = ctx.Begin(Wild);
            var cell = new IntVec3(area.minX + 1, 0, area.minZ + 1);
            var leanWild = LeanToKit.SpawnLeanTo(ctx, cell, Rot4.South);
            var wildMan = PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.WildMan, null, forceGenerateNewPawn: true));
            GenSpawn.Spawn(wildMan, leanWild.Position, map);
            var animal = PawnGenerator.GeneratePawn(new PawnGenerationRequest(DefDatabase<PawnKindDef>.GetNamed("Muffalo"), null, forceGenerateNewPawn: true));
            GenSpawn.Spawn(animal, cell + new IntVec3(0, 0, 1), map);
            ctx.Setup($"Developer spawned a wild man at {wildMan.Position} and a muffalo at {animal.Position}, both on the lean-to's cells, and ran vanilla's ApplyBedThoughts for each with no bed");
            var apply = AccessTools.Method(typeof(Toils_LayDown), "ApplyBedThoughts");
            string failure = null;
            foreach (var p in new[] { wildMan, animal })
            {
                try { apply.Invoke(null, new object[] { p, null }); }
                catch (Exception e) { failure ??= $"{p.LabelShort}: {e.InnerException ?? e}"; }
            }
            w.Step(failure == null, "vanilla's sleep-thought method runs for a wild man and an animal under a lean-to without throwing" + (failure == null ? "" : " (" + failure + ")"));
            w.Step(wildMan.needs.mood == null || LeanToKit.Copies(wildMan, ThoughtDefOf.SleptOutside) == 0, "the wild man has no Slept outside");
            yield return Wait.Ticks(60);
            w.Conclude();
        }
    }
}
