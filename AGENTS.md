# Project instructions

Read and follow `E:\Coding\Templates\AGENTS.md`. For RimWorld game knowledge read `E:\Coding\Rimworld\AGENTS.md` and its `GAME.md`.

Lean-To (packageId `kylemhb.leanto`, working title) is a RimWorld 1.7 mod that adds a cheap wooden lean-to built over an existing bed or sleeping spot. A pawn sleeping under it doesn't get "Slept outside" and is a little better insulated against cold and heat while asleep; a sleeping spot still gives "Slept on ground". Requires Harmony. The idea is `kylosu/mod-ideas` issue #28; its spec is that repo's `specs/lean-to.md`. Specs and tickets go in `.scratch/lean-to/`.

## Rules

- Player-facing text goes through `Translate()` with keys starting `LeanTo_`.
- Suppress only `ThoughtDefOf.SleptOutside`, plus `SleptInCold` or `SleptInHeat` when the temperature is within the lean-to's insulation of the pawn's threshold. Leave the vanilla `SleptOnGround` rule alone (no bed, or a bed with no build cost).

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

## Testing

Authorized 2026-12-06, on the same terms as Makers and Takers and the Lumen repos. Agents may launch RimWorld to run this mod's Dev Tests batches, and may use computer use for visual and UI checks and for failures the report and log can't explain. Prefer the shell launcher over computer use. Launches are serial: one agent at a time, across every repo that uses the shared runner. Each batch uses a fresh disposable quickstart in the shared runner's own save-data folder. Never touch the user's saves, active colony or `ModsConfig.xml`. Respect any explicit stop.

Reusable test execution lives in `E:/Coding/Rimworld/RimWorldDevTests`. This mod's cases and hooks go in `DevTests/`, set up by ticket 01. Until this repo has its own test orchestration doc, follow Lumen Stones' [test orchestration](../Lumen%20Stones/docs/agents/test-orchestration.md) for the run contract, triage order, working rules and guardrails, reading its commands and paths as this mod's equivalents. Before creating test cases, read its [test setup recipes](../Lumen%20Stones/docs/agents/test-setup-recipes.md). For this testing work, these rules replace the shared verification and no-test-harness rules. The DevTests DLL never goes into `1.7/Assemblies`. Close the runner session when finished.

## Agent skills

### Issue tracker

For specs and tickets, use local Markdown under `.scratch/<feature>/`. See [issue tracker](docs/agents/issue-tracker.md).

### Triage labels

For triage status, use the five canonical labels. See [triage labels](docs/agents/triage-labels.md).
