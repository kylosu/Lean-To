using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace LeanTo;

/// <summary>
/// A person lying on bare ground under a lean-to is drawn the way a bed draws its sleeper: face up, head toward the lean-to's head
/// end, centred along its length. Vanilla lays a ground sleeper sideways or upside down in its own cell, which pokes out of a
/// one-cell-wide roof. Pawns in beds, downed, dead, crawling or carried, and animals, keep vanilla's pose.
/// </summary>
public static class GroundSleeperPose
{
    /// <summary>The lean-to over a person lying on bare ground, or null when vanilla's pose applies.</summary>
    public static Thing LeanToOver(Pawn pawn)
    {
        if (pawn == null || !pawn.Spawned || !pawn.RaceProps.Humanlike || pawn.Downed || pawn.Dead || pawn.Crawling) return null;
        if (pawn.GetPosture() == PawnPosture.Standing || pawn.CurrentBed() != null) return null;
        return LeanToCover.LeanToAt(pawn.Map, pawn.Position);
    }
}

[HarmonyPatch(typeof(PawnRenderer), nameof(PawnRenderer.BodyAngle))]
public static class BodyAnglePatch
{
    static void Postfix(Pawn ___pawn, ref float __result)
    {
        var leanTo = GroundSleeperPose.LeanToOver(___pawn);
        if (leanTo == null) return;
        // Same as vanilla's bed angle: the head lies at the lean-to's head end.
        var rot = leanTo.Rotation;
        rot.AsInt += 2;
        __result = rot.AsAngle;
    }
}

[HarmonyPatch(typeof(PawnRenderer), nameof(PawnRenderer.LayingFacing))]
public static class LayingFacingPatch
{
    static void Postfix(Pawn ___pawn, ref Rot4 __result)
    {
        if (GroundSleeperPose.LeanToOver(___pawn) != null) __result = Rot4.South;
    }
}

[HarmonyPatch]
public static class GetBodyPosPatch
{
    // Private, so found by name.
    static MethodBase TargetMethod() => AccessTools.Method(typeof(PawnRenderer), "GetBodyPos");

    static void Postfix(Pawn ___pawn, ref Vector3 __result)
    {
        var leanTo = GroundSleeperPose.LeanToOver(___pawn);
        if (leanTo == null) return;
        // Along the lean-to's length the body sits at its centre; across it (a wide lean-to) the pawn keeps its own column.
        var centre = leanTo.TrueCenter();
        if (leanTo.Rotation.IsHorizontal) __result.x = centre.x;
        else __result.z = centre.z;
    }
}
