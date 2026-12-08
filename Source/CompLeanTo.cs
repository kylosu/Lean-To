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
        if (snowy) SnowOverlays.For(parent.def).Print(layer, parent, 0f);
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

}

/// <summary>
/// The snow overlay graphics: one per size, shared by every tier. Built at startup on the main thread, as vanilla requires of a
/// class holding graphics. Graphic_Multi mirrors east for west, as the building's own graphic does.
/// </summary>
[StaticConstructorOnStartup]
public static class SnowOverlays
{
    // Just above the building's own altitude (AltInc is 0.0385), so the overlay draws over the roof and under whatever is next up.
    private const float Lift = 0.0096f;
    private const string TexturePath = "Things/Building/Furniture/LeanTo/Snow/";

    private static readonly Graphic Narrow = Make("LeanToSnow", new Vector2(1f, 2f));
    private static readonly Graphic Wide = Make("WideLeanToSnow", new Vector2(2f, 2f));

    public static Graphic For(ThingDef def) => def.size.x >= 2 ? Wide : Narrow;

    private static Graphic Make(string name, Vector2 drawSize) => new GraphicData
    {
        texPath = TexturePath + name,
        graphicClass = typeof(Graphic_Multi),
        shaderType = ShaderTypeDefOf.Transparent,
        drawSize = drawSize,
        drawOffset = new Vector3(0f, Lift, 0f),
    }.Graphic;
}
