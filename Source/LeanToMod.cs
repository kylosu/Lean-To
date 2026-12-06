using HarmonyLib;
using Verse;

namespace LeanTo;

public class LeanToMod : Mod
{
    public const string HarmonyId = "kylemhb.leanto";

    public LeanToMod(ModContentPack content) : base(content)
    {
        new Harmony(HarmonyId).PatchAll(typeof(LeanToMod).Assembly);
    }
}
