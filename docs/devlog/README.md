# Devlog

One file per work session or change set: `YYYY-MM-DD-<short-slug>.md`. These are the "memories" of
what was done and why, so later sessions can see the history behind the current code without
digging through git.

Template:

```markdown
# YYYY-MM-DD: <title>

## Goal
What was asked / why.

## Changes
- `path/to/File.cs`: what changed (symbol-level).

## Verification
How it was checked (compile via `tools/unity-log.sh errors`, play-mode steps, debug commands). Say plainly what was NOT verified.

## Issues
- Fixed: ID, ID (moved to Resolved in ../issues.md)
- New: ID (added to ../issues.md)

## Follow-ups / notes for next time
Decisions made, dead ends, things to watch.
```

## Entries
- [2026-09-28-initial-review.md](2026-09-28-initial-review.md): full codebase review, docs and tooling set up
- [2026-09-28-unity-6.6-compile-fix.md](2026-09-28-unity-6.6-compile-fix.md): project compiles on 6000.6.3f1, Unity CLI connected
- [2026-09-28-commit-split.md](2026-09-28-commit-split.md): working tree split into 6 commits, Quick Start play-tested
- [2026-09-28-entity-plan.md](2026-09-28-entity-plan.md): roadmap for finishing the entity system, new issues ENT-10 to ENT-16
- [2026-09-28-entity-m1.md](2026-09-28-entity-m1.md): entity M1: blueprints place, render and turn opaque when built (ENT-1/2/3/4/10/14 fixed)
- [2026-09-29-entity-m2.md](2026-09-29-entity-m2.md): entity M2: torches hauled, built and cancelled end-to-end; job lifecycle fixed (JOB-1 to 5, 9 to 12, RES-7, LIFE-6 to 8)
- [2026-12-12-entity-m3-walls.md](2026-12-12-entity-m3-walls.md): entity M3: walls built, connected and splitting regions; entity layers; material picker (MAP-8/9, ENT-6/12/13/16)
- [2026-12-12-design-review.md](2026-12-12-design-review.md): design review after M3: saving moves into M4, cutover moves up to M5 (D5, D6); ENT-18, TEST-1, MAP-15 added
- [2026-12-12-entity-m4-consumers-saving.md](2026-12-12-entity-m4-consumers-saving.md): entity M4 part 1: beds, containers and lights used by gameplay, entity save round-trip (ENT-18, LIFE-10, LIFE-11, MAP-16 fixed; first EditMode tests, TEST-1)
- [2026-12-12-entity-m4-crafting.md](2026-12-12-entity-m4-crafting.md): entity M4 crafting engine: stations craft the materials.json recipes, furnace and splitting block buildable (FLOW-6 icon part fixed; JOB-14, JOB-15, ENT-20, ENT-21 new)
- [2026-12-12-entity-m4-crafting-panel.md](2026-12-12-entity-m4-crafting-panel.md): entity M4 crafting panel: click a station to give it orders; prefabs built by an Editor script; play-tested (FLOW-5 fixed)
- [2026-12-12-entity-m4-doors-farms-trading.md](2026-12-12-entity-m4-doors-farms-trading.md): entity M4 doors, farms and trading post: M4 done; trade gets its own plan (ENT-15, ENT-19, CAR-2 fixed; ENT-22, RES-8, CAR-3 new)
- [2026-12-15-entity-m5-cutover.md](2026-12-15-entity-m5-cutover.md): entity M5 cutover: entities are the only buildable objects, with placement rules and deconstructing; legacy objects deleted (ENT-9, ENT-17, ED-1, FLOW-7, JOB-16 fixed; RES-4, RES-8, JOB-14 closed; LIFE-12, LIFE-13, DATA-1 new)
