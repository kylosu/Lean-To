using HarmonyLib;
using Verse;

namespace LeanTo;

public class LeanToMod : Mod
{
    public const string HarmonyId = "kylemhb.leanto";

    public LeanToMod(ModContentPack content) : base(content)
    {
        // Only lifecycle hooks here; the rest attach with the first lean-to (LeanToHooks).
        LeanToHooks.Init(new Harmony(HarmonyId));
    }
}
