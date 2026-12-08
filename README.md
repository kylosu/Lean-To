# Lean-To

A RimWorld 1.7 mod that adds a cheap wooden lean-to you build over a bed or sleeping spot, so a colony without a roof stops waking up to "Slept outside".

## Features

- Two buildings in Architect > Furniture, right after the sleeping spots: a lean-to for 1x2 beds and a wide lean-to for 2x2 beds. Each is a thatch slope on poles along one long side of the bed, drawn above the sleeper.
- A pawn asleep on a covered cell does not get "Slept outside". This holds in a bed, on a sleeping spot or on bare ground.
- The same pawn handles 5°C more cold and heat while asleep. The lean-to lowers its minimum comfortable temperature by 5°C and raises its maximum by 5°C, which also delays hypothermia and heatstroke. "Slept in the cold" and "Slept in the heat" only appear when the night was more than 5°C past the pawn's normal comfort.
- "Slept on ground" is untouched. A sleeping spot still gives it.
- 25 wood for the lean-to, 40 for the wide one. No research and no construction skill needed.
- The lean-to does not change rooms, roofs, the Outdoors need, rain or light.

## Using it

Place a lean-to on empty ground, or exactly over a bed of the same size. Over a bed it has to face the same way as the bed. A bed that only partly overlaps it, a wall or another edifice, or another lean-to blocks placement, and the message says why. A bed can be built or moved under a standing lean-to, and the lean-to stays if the bed is removed. It can be uninstalled and reinstalled like other furniture, and it burns.

The minimum comfortable temperature breakdown shows "Sleeping under a lean-to: -5°C" while the pawn sleeps there. The lean-to's inspect pane says what it does.

## Compatibility

- RimWorld 1.7. Requires [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077).
- Safe to add to an existing game.
- Works with Big Bed Buff and VFE Classical.

## Installation

Subscribe on the Steam Workshop, or copy this folder into `RimWorld/Mods`. Enable Harmony first, then Lean-To.

## Building from source

```
dotnet build Source/LeanTo.csproj -c Release
```

The build writes `1.7/Assemblies`. Build paths default to the author's install; override them with `-p:RimWorldPath=... -p:HarmonyPath=... -p:TranslateTool=...`. To copy the built mod into `RimWorld/Mods/Lean-To`, run `powershell -ExecutionPolicy Bypass -File deploy.ps1`.

## Translations

English, Simplified Chinese and Russian.

## License

Released under the **GNU General Public License v3.0**. See [`LICENSE`](LICENSE) for the complete terms.

Commercial use is allowed. Distributed modified versions must remain under GPLv3 and make corresponding source available as required by the license.

## Links

Support me on Ko-fi.

[![Support me on Ko-fi](https://img.shields.io/badge/Support_me_on_Ko--fi-72a4f2?style=for-the-badge&logo=kofi&logoColor=white)](https://ko-fi.com/I7L525WMJ6)
