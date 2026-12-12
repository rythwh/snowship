# 2026-12-12: Design review after M3, plan reordered

## Goal
After M3 the user asked whether the code design is heading in a good direction, and what to change before M4 goes deeper.

## Changes
- `docs/plans/entity-system.md`:
  - New decisions D5 (entities become saveable from M4, not all at once later) and D6 (cut over straight after M4; freeze the legacy object side now). The user chose (b) for both.
  - M4 starts with an entity save DTO and a round-trip check; each new component gets its saved state in the same change.
  - Milestones reordered: M5 is now the cutover (was M7, and it gained the bridge removal, ENT-17 and FLOW-2), M6 stats/quality/traits (was M5), M7 plugging entity saves into the game save (was M6).
  - New table "Improvements to fold in when they fit": ENT-18, TEST-1, FLOW-9, MAP-15, each with its natural moment.
- `docs/issues.md`: new ENT-18, TEST-1, MAP-15; a *When* line on FLOW-9; the entity id traps added to PERS-1.
- `Assets/Code/Resource/WorldObjects/WorldObjectQuery.cs`: comment points at the cutover's new number (M5).
- `CLAUDE.md`, `docs/systems/entity.md`: decision and milestone references.

## Verification
Docs only, plus one comment change. `tools/check-docs.sh` run.

## Issues
- New: ENT-18, TEST-1, MAP-15 (added to ../issues.md)

## Follow-ups / notes for next time
- The review's view: the new entity code (component bags from JSON, materials as modifiers, one writer per piece of state, one bridge class between legacy and entities) is a sound direction. The risks were timing, not design: saving late, and a long period with both object systems live.
- Save traps to settle in M4: `Entity.Id` is a static per-session counter, and `Human` has no id.
