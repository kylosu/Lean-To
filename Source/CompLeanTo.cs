using RimWorld;
using UnityEngine;
using Verse;

namespace LeanTo;

/// <summary>A lean-to's settings, set per def. Lives on the def only, so nothing goes into saves.</summary>
public class CompProperties_LeanTo : CompProperties
{
    /// <summary>Degrees of insulation for a pawn asleep under it, against cold and heat alike.</summary>
    public float insulationC = 5f;

    public CompProperties_LeanTo() => compClass = typeof(CompLeanTo);
}

/// <summary>
/// Marks a def as a lean-to, adds the inspect line and, while snow lies on it, prints a snow overlay with the building. A comp's
/// class is rebuilt from the def on load, and this one saves nothing, so a save names no Lean-To class.
/// </summary>
public class CompLeanTo : ThingComp
{
    /// <summary>Snow depth at which a cell counts as snowy. Vanilla snow shows from about this depth.</summary>
    public const float SnowDepth = 0.4f;

    // Just above the building's own altitude (AltInc is 0.0385), so the overlay draws over the roof and under whatever is next up.
    private const float OverlayLift = 0.0096f;
    private const string OverlayPath = "Things/Building/Furniture/LeanTo/Snow/";
    private static Graphic narrowOverlay, wideOverlay;

    // Not saved: recomputed on spawn, and kept current by the rare tick.
    private bool snowy;

    public CompProperties_LeanTo Props => (CompProperties_LeanTo)props;

    /// <summary>Whether the snow overlay is showing.</summary>
    public bool Snowy => snowy;

    public override string CompInspectStringExtra() =>
        "LeanTo_InspectLine".Translate(Props.insulationC.ToStringTemperatureOffset("F0"));

    public override void PostSpawnSetup(bool respawningAfterLoad) => snowy = AnyCellSnowy();

    public override void CompTickRare()
    {
        bool now = AnyCellSnowy();
        if (now == snowy) return;
        snowy = now;
        parent.DirtyMapMesh(parent.Map);
    }

    public override void PostPrintOnto(SectionLayer layer)
    {
        if (snowy) OverlayFor(parent.def).Print(layer, parent, 0f);
    }

    private bool AnyCellSnowy()
    {
        var map = parent.Map;
        if (map == null) return false;
        var grid = map.snowGrid;
        foreach (var cell in parent.OccupiedRect())
            if (grid.GetDepth(cell) >= SnowDepth) return true;
        return false;
    }

    // One overlay per size, shared by every tier. Graphic_Multi mirrors east for west, as the building's own graphic does.
    private static Graphic OverlayFor(ThingDef def) => def.size.x >= 2 ? wideOverlay ??= MakeOverlay("WideLeanToSnow", def.size) : narrowOverlay ??= MakeOverlay("LeanToSnow", def.size);

    private static Graphic MakeOverlay(string name, IntVec2 size) => new GraphicData
    {
        texPath = OverlayPath + name,
        graphicClass = typeof(Graphic_Multi),
        shaderType = ShaderTypeDefOf.Transparent,
        drawSize = new Vector2(size.x, size.z),
        drawOffset = new Vector3(0f, OverlayLift, 0f),
    }.Graphic;
}
