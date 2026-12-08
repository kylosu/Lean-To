using Verse;

namespace LeanTo;

/// <summary>
/// Kept only so saves from before ticket 09 still load: their lean-tos are stored under this class name. New lean-tos are plain
/// <see cref="Building"/>s, so removing the mod from a save leaves only vanilla's missing-def errors. Behaviour lives in
/// <see cref="CompLeanTo"/> and <see cref="LeanToCover"/>, keyed on the def, so old and new lean-tos act the same.
/// </summary>
public class Building_LeanTo : Building
{
}
