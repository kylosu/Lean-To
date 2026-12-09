using System.Collections.Generic;
using System.Linq;
using Verse;

namespace LeanTo;

public static class LeanToCover
{
    // Indexed by ThingDef.index: the lean-to settings, or null for anything else. Built on first use, after defs have loaded.
    private static CompProperties_LeanTo[] leanToProps;

    // The lean-tos on one map, by cell index, so a cover lookup is one array read instead of a scan of the cell's things.
    private sealed class MapGrid
    {
        public readonly Thing[] cells;
        public int count;
        public MapGrid(Map map) => cells = new Thing[map.cellIndices.NumGridCells];
    }

    // Only maps with a lean-to have a grid; a map's grid goes when its last lean-to does. Not saved: spawning on load rebuilds it.
    // Tied to the game it belongs to: leaving to the menu doesn't despawn things, so a new or loaded game starts empty.
    private static readonly Dictionary<Map, MapGrid> grids = new();
    private static int spawnedCount;
    private static Game gridGame;
    // Most lookups in a row are for the same map, so the last answer (a grid or none) saves the dictionary lookup.
    private static Map lastMap;
    private static MapGrid lastGrid;

    /// <summary>True when any lean-to is spawned on any map of the current game.</summary>
    public static bool AnySpawned => spawnedCount > 0 && gridGame == Current.Game;

    /// <summary>Forgets every lean-to and detaches the hooks. Called before a new or loaded game spawns anything.</summary>
    public static void Reset()
    {
        gridGame = Current.Game;
        grids.Clear();
        spawnedCount = 0;
        lastMap = null;
        lastGrid = null;
        LeanToHooks.SetActive(false);
    }

    /// <summary>Called by <see cref="CompLeanTo"/> when its lean-to spawns.</summary>
    public static void Register(Thing leanTo)
    {
        if (gridGame != Current.Game) Reset();
        else PruneRemovedMaps();

        var map = leanTo.Map;
        if (!grids.TryGetValue(map, out var grid)) grids[map] = grid = new MapGrid(map);
        foreach (var cell in leanTo.OccupiedRect())
            if (cell.InBounds(map)) grid.cells[map.cellIndices.CellToIndex(cell)] = leanTo;
        grid.count++;
        spawnedCount++;
        lastMap = null;
        LeanToHooks.SetActive(true);
    }

    /// <summary>Called by <see cref="CompLeanTo"/> when its lean-to despawns from <paramref name="map"/>.</summary>
    public static void Unregister(Thing leanTo, Map map)
    {
        if (gridGame != Current.Game || map == null || !grids.TryGetValue(map, out var grid)) return;
        foreach (var cell in leanTo.OccupiedRect())
        {
            if (!cell.InBounds(map)) continue;
            int i = map.cellIndices.CellToIndex(cell);
            if (grid.cells[i] == leanTo) grid.cells[i] = null;
        }
        spawnedCount--;
        if (--grid.count <= 0) grids.Remove(map);
        lastMap = null;
        if (spawnedCount <= 0) LeanToHooks.SetActive(false);
    }

    /// <summary>Drops the grids of removed maps: a map that's removed (a caravan leaving a site, say) is disposed without despawning
    /// its things. Detaches the hooks when no lean-to is left.</summary>
    public static void PruneRemovedMaps()
    {
        if (!grids.Keys.Any(m => m.Disposed)) return;
        foreach (var map in grids.Keys.Where(m => m.Disposed).ToList())
        {
            spawnedCount -= grids[map].count;
            grids.Remove(map);
        }
        lastMap = null;
        if (spawnedCount <= 0) LeanToHooks.SetActive(false);
    }

    /// <summary>A lean-to def's settings, or null if the def isn't a lean-to. Keyed on the def, not the thing's class, so a lean-to
    /// can be a plain Building and saves from before ticket 09 (class <see cref="Building_LeanTo"/>) behave the same.</summary>
    public static CompProperties_LeanTo Props(ThingDef def)
    {
        if (leanToProps == null)
        {
            var defs = DefDatabase<ThingDef>.AllDefsListForReading;
            var props = new CompProperties_LeanTo[defs.Count == 0 ? 0 : defs.Max(d => d.index) + 1];
            foreach (var d in defs)
                props[d.index] = d.GetCompProperties<CompProperties_LeanTo>();
            leanToProps = props;
        }
        return def != null && def.index < leanToProps.Length ? leanToProps[def.index] : null;
    }

    /// <summary>True for a lean-to def: one with <see cref="CompProperties_LeanTo"/>.</summary>
    public static bool IsLeanTo(ThingDef def) => Props(def) != null;

    /// <summary>True when the pawn's current cell has a lean-to on it.</summary>
    public static bool IsCovered(Pawn pawn) => Insulation(pawn) != null;

    /// <summary>The insulation of the lean-to on the pawn's cell, or null when it isn't covered.</summary>
    public static float? Insulation(Pawn pawn)
    {
        if (pawn?.MapHeld == null) return null;
        var leanTo = LeanToAt(pawn.MapHeld, pawn.PositionHeld);
        return leanTo == null ? null : Props(leanTo.def).insulationC;
    }

    /// <summary>The lean-to on the cell, or null.</summary>
    public static Thing LeanToAt(Map map, IntVec3 cell)
    {
        if (!AnySpawned || map == null) return null;
        if (map != lastMap)
        {
            grids.TryGetValue(map, out lastGrid);
            lastMap = map;
        }
        if (lastGrid == null || !cell.InBounds(map)) return null;
        return lastGrid.cells[map.cellIndices.CellToIndex(cell)];
    }
}
