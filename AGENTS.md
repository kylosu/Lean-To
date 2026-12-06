# Project instructions

Read and follow `E:\Coding\Templates\AGENTS.md`. For RimWorld game knowledge read `E:\Coding\Rimworld\AGENTS.md` and its `GAME.md`.

Lean-To (packageId `kylemhb.leanto`, working title) is a RimWorld 1.7 mod that adds a cheap wooden lean-to built over an existing bed or sleeping spot. A pawn sleeping under it doesn't get "Slept outside" and sleeps a little warmer; a sleeping spot still gives "Slept on ground". Requires Harmony. The idea is `kylosu/mod-ideas` issue #28; its spec is that repo's `specs/lean-to.md`. Specs and tickets go in `.scratch/lean-to/`.

## Rules

- Player-facing text goes through `Translate()` with keys starting `LeanTo_`.
- Suppress only `ThoughtDefOf.SleptOutside`. Leave the vanilla `SleptOnGround` rule alone (no bed, or a bed with no build cost).

## Layout

- `Source/`: the mod's C#. Intermediates go to `work/obj/`.
- `1.7/Assemblies`: build output, selected by `LoadFolders.xml`.
- `Languages/English/Keyed/LeanTo.xml`: English text.

## Commands

- Build: `dotnet build Source/LeanTo.csproj -c Release`
- Build paths default to the author's `E:` install; override with `-p:RimWorldPath=... -p:HarmonyPath=... -p:TranslateTool=...`.
- Translation check: runs after every build; by hand, `python ../RimWorldTranslate/rwtranslate.py --mod . check`
- Deploy to `RimWorld/Mods/Lean-To`: `powershell -ExecutionPolicy Bypass -File deploy.ps1`
- Enable the commit hook once per clone: `git config core.hooksPath .githooks`
