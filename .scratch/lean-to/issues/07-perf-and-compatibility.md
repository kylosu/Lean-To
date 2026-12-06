# 07: Timing and compatibility checks

Type: build
Status: ready-for-agent
Blocked by: 02, 03
Recommended model: sonnet

## What to build

From the [spec](../spec.md), sections "Compatibility" and "Testing seams" (Perf, Save):

- `perf.*` cases timing the StatPart across many pawns and the postfix per call, and a run of the harness `perf` batch. If the covered-cell check is slow, switch to the map grid the spec describes.
- Compatibility runs with Big Bed Buff (Workshop 3201556342), VFE Classical, Soft Warm Beds and Camping Tent. Cover the thought and warmth cases, and record whether effects stack or clash.
- Add the mod to an existing save, then remove it.

## Done when

- The perf cases and the harness `perf` batch pass, and their results are recorded under Comments.
- Each compatibility mod has a result under Comments: works, works with a known stacking effect, or a conflict with a proposed fix. Any conflict that needs code has its own ticket.
- Adding and removing the mod logs nothing beyond the missing-def warning on removal.
- The spec's "Compatibility" section is updated with the results.

## Comments
