# 2026-09-28: Plan for finishing the entity system

## Goal
The user wants the entity system closer to done. Before touching code, plan the work on top of the
existing ENT issues.

## Changes
- New `docs/plans/entity-system.md`:
  - four design decisions (D1 resource bridge vs. MAT-2 first, D2 id scheme, D3 variations vs. `MaterialOptions`, D4 tile layering), each with a recommended default
  - milestones M1–M7, each with a Play-mode "done when" check
  - the legacy JOB/MAP fixes that block M2 and M3
- `docs/issues.md`:
  - new ENT-10 (orphan entity on a failed blueprint), ENT-11 (`EntityBuildJob` sets no cost, work time or preview), ENT-12 (placement rules and tile state ignore entities), ENT-13 (no bitmask/rotation rendering), ENT-14 (build menu shows Farm entities), ENT-15 (gameplay systems only query legacy static registries) and ENT-16 (building stats duplicated between `BuildingComponent` fields and `EStat`)
  - ENT-3 corrected: the wood material's id is `wood`, and no buildable entity has `MaterialOptions`, so the material has to become optional
  - ENT-6 refined: base-recipe ids on buildable entities are all valid `EResource` names; the mixed formats appear only in the abstract entities' overrides
  - MAT-4 moved to Resolved (the user reverted `materials.json`)
- `docs/systems/entity.md` (status box: the work is now committed, with a link to the plan), `docs/README.md` (added a `plans/` row), and `CLAUDE.md` (Current state, knowledge-base list).

## Verification
Docs only; no code changed. Facts behind the new issues were checked by reading the code and data:
- `entities.json` summarised with a script: component types, variations, and ingredient ids per entity
- each base ingredient checked against the `EResource` enum
- each entity name checked for a folder under `Assets/Resources/Sprites/Objects/`
- `JobDefinition` defaults (`TimeToWork`, `HasPreviewObject`) and `SelectionConditions` read directly

Not verified:
- ENT-11's double-render is marked [S].
- What `Resources.Load<Sprite>` returns for a multi-sprite sheet is flagged [S] in M1.

## Issues
- New: ENT-10, ENT-11, ENT-12, ENT-13, ENT-14, ENT-15, ENT-16
- Fixed: MAT-4 (reverted by the user)

## Follow-ups / notes for next time
- Get the user's answers on D1–D4 before starting M2. M1 doesn't depend on any of them.
- The optional M1 data validator needs a new test `.asmdef`; ask before adding it.
