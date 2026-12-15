# 2026-12-15: Entity M5: the cutover

## Goal
The user asked to commit M4 and continue with M5 of the [entity plan](../plans/entity-system.md): make entities the only buildable objects and delete the legacy side. M4 was committed first (`f3dc880`).

## Changes
**Deleted:** `ObjectPrefab`, `ObjectInstance` and its subclasses, `objects.txt`, `BuildJob`, `CreateResourceJob`, `PlantFarmJob`, `HarvestFarmJob`, `SelectionModifiers`, the legacy crafting and priority classes and their UI elements, the old entity editor, the crafting sections of `resources.txt`, and the *Use Entity System for Buildings* flag.

**Placement (ENT-17).** Rules are data now (`placement`, `floor_under`, `drag_outline` in the Building component), checked by `EntityBuildJobParams`. `IJobParams` gained `SelectionType` and `PreviewOffset`.
- The fence is buildable. The dock goes on water. Walls and fences drag as an outline.
- A built roof is an entity that `Tile.HasRoof()` sees. It isn't drawn once built, and it doesn't change the walk speed under it. Both were wrong at first: a capture showed the menu icon lying over the map.
- The gin rotates. `EntityView` centres the sprite on the footprint.

**Deconstructing (new).** `RemoveJob` and `RemoveRoofJob` work on entities. The whole cost comes back, as does what was in a container.

**Planting (JOB-16).** *Terraform → Plant* threw on every tile. It now has its own params, a row of plantings and a biome check, and uses one seed.

**Teardown (FLOW-2, entities).** `EntityTeardownService` clears the world on quit to menu.

**Bridges.** `WorldObjectQuery` reads entities only. `ResourceManager.Start` is synchronous, which closes FLOW-7. `EatJob` finds chairs and tables by sub-category.

**Trade.** The colony offers what is in its containers, in place of the removed trading posts (interim, see CAR-1).

**Debug console.** `changetileobj`, `removetileobj`, `listtileobjs`, `growfarms` and `selectcontainer` work on entities.

**Tests.** `EntityDataTests` has 4 more: placement rules, sprites centred on their footprint, chair and table sub-categories, planting seeds.

## Verification
- `tools/unity.sh recompile`: 0 errors, 0 warnings. EditMode: 34 of 34 pass.
- Play mode with Quick Start, 0 console errors or warnings, through the real placement and job code (`tools/playtest/m5-*.cs`, not the mouse):
  - Every placement rule on real tiles. A 4×4 wall drag gives 12 tiles, a floor drag 16.
  - Colonists took down a wall, roof, fence, farm, floor, chair, table, gin and a chest holding 7 Wood. The refunds matched the costs exactly (35 Wood and 2 Iron in all).
  - A chest removed while a colonist had Granite reserved in it: the job went back to Ready and was finished later from the remover's inventory.
  - A chest, bed, torch and granite wall built by colonists; the save round-trip identical; one colonist slept in the bed.
  - Eating moods with a chair and table, a chair only, and neither.
  - A Tree planted for one Tree Seed.
  - Quit to menu: entities, views, containers, lights and entity jobs all 0.
- **Not verified:**
  - Placing with the actual mouse, and the Entities JSON editor's new fields.
  - Docks, fences and roofs built by colonists (their rules and free builds were checked).
  - Removing a natural mountain roof, a bed with someone asleep in it, or a station at work.
  - Crafting, doors and farm harvests since the cutover (they passed in M4).
  - Planting the Apple Tree and Cactus (the test biome allowed neither), the Bush and the Blueberry Bush.
  - Trade, and a second colony in one session (FLOW-1 blocks the way out).

## Issues
- Fixed: ENT-9, ENT-17, ED-1, FLOW-7, JOB-16
- Closed with the code they were in: RES-4, RES-8, JOB-14
- Narrowed: FLOW-2, RES-5, RES-6, ENT-5, CAR-1
- New: LIFE-12 (nobody goes to a chair to eat), LIFE-13 (tired colonists pick the same bed), DATA-1 (unused Addressable)

## Follow-ups / notes for next time
Choices made without asking, easy to change:
- Deconstructing gives back the full cost (`RemoveJob.Deconstruct`).
- Removing a mountain roof gives nothing. Legacy gave 3 Wood.
- The starting farm seeds and the Apple Seed from eating were kept. An Apple Seed plants an Apple Tree; Wheat and Cotton Seeds still have no use.
- MAP-15 (splitting `Tile`) was left as its own change.

Next is M6. Trade T1 can also start now.
