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
