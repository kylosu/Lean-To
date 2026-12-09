using System.Collections.Generic;
using System.Linq;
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
/// Marks a def as a lean-to, adds the inspect line and, while snow lies on it, prints a snow overlay with the building: a patchy
/// one for light snow, a blanket for heavy. A comp's class is rebuilt from the def on load, and this one saves nothing, so a save
/// names no Lean-To class.
/// </summary>
public class CompLeanTo : ThingComp
{
    /// <summary>How much snow lies on the roof, which decides the overlay.</summary>
    public enum SnowLevel { None, Light, Heavy }

    /// <summary>Snow depth at which the roof counts as lightly snowed. Vanilla snow shows from about this depth.</summary>
    public const float LightSnowDepth = 0.4f;

    /// <summary>Snow depth at which it counts as heavy: vanilla's thick-snow boundary (<c>WeatherBuildupUtility.GetBuildupCategory</c>, 1.7.5031).</summary>
    public const float HeavySnowDepth = 0.75f;

    // Not saved: recomputed on spawn, and kept current by the rare tick.
    private SnowLevel level;

    public CompProperties_LeanTo Props => (CompProperties_LeanTo)props;

    /// <summary>The snow overlay currently showing.</summary>
    public SnowLevel Level => level;

    public override string CompInspectStringExtra() =>
        "LeanTo_InspectLine".Translate(Props.insulationC.ToStringTemperatureOffset("F0"));

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        LeanToCover.Register(parent);
        level = CurrentLevel();
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish) => LeanToCover.Unregister(parent, map);

    public override void CompTickRare()
    {
        var now = CurrentLevel();
        if (now == level) return;
        level = now;
        parent.DirtyMapMesh(parent.Map);
    }

    public override void PostPrintOnto(SectionLayer layer)
    {
        if (level != SnowLevel.None) SnowOverlays.For(parent.def, level)?.Print(layer, parent, 0f);
    }

    // The deepest snow on any cell the lean-to covers decides the level.
    private SnowLevel CurrentLevel()
    {
        var map = parent.Map;
        if (map == null) return SnowLevel.None;
        var grid = map.snowGrid;
        float deepest = 0f;
        foreach (var cell in parent.OccupiedRect())
            deepest = Mathf.Max(deepest, grid.GetDepth(cell));
        return deepest >= HeavySnowDepth ? SnowLevel.Heavy : deepest >= LightSnowDepth ? SnowLevel.Light : SnowLevel.None;
    }
}

/// <summary>
/// The snow overlay graphics: a light and a heavy one for every lean-to def, from that def's own tier and size
/// (<c>Snow/&lt;TierTex&gt;Snow_Light</c> and <c>_Heavy</c>, with <c>_south</c>, <c>_north</c> and <c>_east</c>), so each is clipped to its
/// own roof. Built at startup on the main thread, as vanilla requires of a class holding graphics. Graphic_Multi mirrors east for
/// west, as the building's own graphic does.
/// </summary>
[StaticConstructorOnStartup]
public static class SnowOverlays
{
    // Just above the building's own altitude (AltInc is 0.0385), so the overlay draws over the roof and under whatever is next up.
    private const float Lift = 0.0096f;
    private const string TexturePath = "Things/Building/Furniture/LeanTo/Snow/";

    private static readonly Dictionary<ThingDef, (Graphic light, Graphic heavy)> ByDef = Build();

    public static Graphic For(ThingDef def, CompLeanTo.SnowLevel level)
    {
        if (!ByDef.TryGetValue(def, out var pair)) return null;
        return level == CompLeanTo.SnowLevel.Heavy ? pair.heavy : pair.light;
    }

    private static Dictionary<ThingDef, (Graphic, Graphic)> Build()
    {
        var map = new Dictionary<ThingDef, (Graphic, Graphic)>();
        foreach (var def in DefDatabase<ThingDef>.AllDefs)
        {
            if (def.graphicData?.texPath == null || !def.comps.Any(c => c is CompProperties_LeanTo)) continue;
            // The building's own texture name is the tier and size: ".../WideBrushLeanTo" gives WideBrushLeanToSnow_Light.
            string stem = def.graphicData.texPath.Substring(def.graphicData.texPath.LastIndexOf('/') + 1);
            map[def] = (Make(stem + "Snow_Light", def.graphicData), Make(stem + "Snow_Heavy", def.graphicData));
        }
        return map;
    }

    // The overlay textures share the building's canvas, which reaches past the footprint's head end, so they take its drawSize
    // and per-rotation offsets.
    private static Graphic Make(string name, GraphicData own) => new GraphicData
    {
        texPath = TexturePath + name,
        graphicClass = typeof(Graphic_Multi),
        shaderType = ShaderTypeDefOf.Transparent,
        drawSize = own.drawSize,
        drawOffset = own.drawOffset + new Vector3(0f, Lift, 0f),
        drawOffsetSouth = Lifted(own.drawOffsetSouth),
        drawOffsetNorth = Lifted(own.drawOffsetNorth),
        drawOffsetEast = Lifted(own.drawOffsetEast),
        drawOffsetWest = Lifted(own.drawOffsetWest),
    }.Graphic;

    private static Vector3? Lifted(Vector3? offset) => offset.HasValue ? offset.Value + new Vector3(0f, Lift, 0f) : (Vector3?)null;
}
