# Changelog

<!-- Agent read route: read only the newest relevant release; locate older versions by searching `^## ` headings. -->

## 0.1.3 (2026-12-10)

### Changed

- A lean-to over a bed can now face either way along it, so you choose which end the roof rises over. Turning it to the opposite direction used to be refused with a message that it covered only part of the bed.

## 0.1.2 (2026-12-09)

### Changed

- Lean-To now adds nothing to the game until the first lean-to is built, and removes it all again when the last one goes. A colony without a lean-to runs none of the mod's code.

## 0.1.1 (2026-12-09)

### Fixed

- Fixed Lean-To spending time on every pawn's comfortable temperature in a colony with no lean-to built. It now does no work until the first one goes up.

### Changed

- Made the check for whether a sleeping pawn is under a lean-to about twice as fast.

## 0.1.0 (2026-12-08)

### Added

- Added brush, plain and log lean-tos, wooden shelters built over a 1x2 or 2x2 bed, a sleeping spot or bare ground. Each comes in a single and a wide size, costing 10 to 80 wood, and none needs research.
- Added removal of "Slept outside" for any pawn asleep under a lean-to. "Slept on ground" is unchanged.
- Added insulation against cold and heat for a pawn asleep under a lean-to: 3°C under brush, 5°C under the plain lean-to and 8°C under logs, shown in the comfortable temperature breakdowns. It delays "Slept in the cold", "Slept in the heat", hypothermia and heatstroke by the same amount.
- Added snow that settles on lean-to roofs as it builds up on the ground and melts off again.
- Added a lengthways sleeping pose for people asleep on bare ground under a lean-to, so the roof covers them as it does a bed's sleeper.
- Added placement messages for a partly covered bed, a blocking building, a second lean-to and a wrong rotation.
- Added Simplified Chinese and Russian translations.
