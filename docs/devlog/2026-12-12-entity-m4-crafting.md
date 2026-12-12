# 2026-12-12: Entity M4 crafting engine

## Goal
Next M4 consumer after beds, containers and lights ([plan](../plans/entity-system.md), check: "a colonist smelts ore at a furnace"). Reading the legacy code first turned up three things the plan didn't know:
- Legacy crafting never worked: `CreateResourceJob` consumes no inputs and no fuel, ignores the crafting time, and makes its output from nothing (JOB-14).
- No live UI gives a crafting object orders. The only panel is in `UIManagerOld` (`#if OLD_CODE`), so a player can't start crafting at all.
- The entity `furnace` and `splitting_block` were abstract with no sprite, so they couldn't be built.

The user decided (AskUserQuestion): recipes come from `materials.json`'s `Craftable` trait rather than bridging the legacy `resources.txt` recipes, and the crafting panel is built in M4 too (concept first).

## Changes
- `materials.json`: `craftWithEntities` now names entity definition ids (`furnace`, `splitting_block,splitting_log`, ...). Added the missing legacy recipes and the materials they need: firewood, charcoal, glass, cotton, cloth, potato, baked potato, apple, baked apple, gold/silver/bronze coins, sweater, shirt, small backpack, plus recipes for mudbrick and brick. 22 recipes now. A fractional legacy input of 1/n became 1 in, n out. `wood` got the legacy fuel energy 12 (was 5) and weight 50/volume 100/value 15 (was 0). Metals keep `materials.json`'s 2 per ore (legacy made 1).
- `entities.json`: `furnace` (rotations, 4 materials) and `splitting_block` (3 materials) are buildable, with `material_sprite_paths` like the wall.
- `Materials/Traits/Definitions/CraftableComponent.cs`: `CraftWithEntities` is a list of station ids (`CraftableFactory.ParseStationIds`), not `List<Entity>`. `MaterialRegistry.All` (file order).
- New `Materials/MaterialResourceBridge.cs`: material id → legacy `Resource` (`baked_potato` → `BakedPotato`, exceptions such as `leaves` → `Leaf`). The only such mapping (decision D1).
- New `Entity/Crafting/`: `CraftingRecipeBook` (recipes per station and fuels, from the material registry), `CraftingOrder` + `ECraftMode` (`MakeCount`, `KeepStock`, `Forever`; saved by name), `CraftingPlanner.TryPlan` (inputs, then fuel for the energy in the station's fuel order; a fuel that is also an input isn't counted twice), `EntityCraftingService` (`IInitializable`: every game minute, each built, idle station that is on starts its first order it can supply; cancels the craft when the station is unbuilt).
- `CraftingComponent`: was an empty marker. Now orders (priority = list order; add, remove, move, set), fuels (none by default), on/off, the current craft, an `OnChanged` event for the panel, and `ISaveableComponent` (`"Crafting"`: orders, fuels, `active` when off; unknown materials or modes are dropped with a warning).
- New `Job/Jobs/TaskJobs/EntityCraftJob.cs`: `RequiredResources` = inputs + fuel, work time = the recipe's `time`, the output goes into the worker's inventory, and the station is told when the craft ends.
- `RegisterJobAttribute.IconName`: reuse another job's icon. `EntityBuild` now uses `Build`'s, so Quick Start has no `ui_icon_job_EntityBuild` warning (FLOW-6); `EntityCraft` uses `CreateResource`'s.
- `EntityLoadContext` carries the `MaterialRegistry`; `EntitySaveService` passes it.
- Tests: new `Assets/Tests/EditMode/CraftingTests.cs` (planner, order modes, order moves, saved state, unknown saved entries, material → resource mapping). `EntityDataTests` checks that every recipe is made at a buildable station from materials that map to legacy resources, that every station offers a recipe, and furnace iron.
- Playtest: `tools/playtest/m4-craft-place.cs`, `m4-craft.cs`. `m4-roundtrip.cs` compares stations' orders and fuels.

## Verification
- `tools/unity.sh recompile`: 0 errors, 0 warnings.
- EditMode: 22/22 pass (21 project tests and the Addressables stub). `EveryBuildableDefinitionBuildsWithACostAndSprites` now covers the furnace and splitting block in each material.
- Play mode (Quick Start, *Use Entity System for Buildings*):
  - `m4-craft-place` built a granite furnace from a legacy chest (cost 5 Granite). It offers 11 recipes and drew correctly (game-view capture, deleted).
  - `m4-craft` ordered 4 Iron with Coal: two crafts, each 1 Iron Ore + 2 Coal (50 energy at 30). Iron 0 → 4, Iron Ore 4 → 2, Coal 10 → 6. The finished order removed itself.
  - With orders `iron KeepStock 10`, `glass MakeCount 3` and fuels coal, wood, `m4-roundtrip` passed (save identical after reload, world identical). The removal cancelled the running craft and released its reservations; a new craft started the next minute.
  - It then ran until the ore ran out: 4 Iron Ore and 8 Coal in total made 8 Iron. The station went idle (glass had no sand). The console had 0 errors and 0 warnings for the run.
- Not verified: other stations (anvil, gin, loom, brick former, splitting block/log), food and clothing outputs, wood burnt as fuel in play, two stations sharing scarce inputs, turning a station off with a craft running, and any of it through real mouse input (no panel yet).

## Issues
- Fixed: FLOW-6 (the `ui_icon_job_EntityBuild` part)
- New: JOB-14 (legacy crafting consumes nothing), JOB-15 (colonists never empty their inventory on their own: the crafter keeps the output), ENT-20 (unattended crafting), ENT-21 (no active sprite)
- Updated: ENT-15 (crafting done for entities), MAT-2 (the two bridges), TEST-1

## Follow-ups / notes for next time
- **Crafting panel:** concept drawn (station header with on/off, orders with mode/amount/priority/remove and a progress bar on the current craft, a dimmed order showing the missing input in red, a "Make" list of the station's recipes with inputs and energy, fuel toggles with their burn order). Waiting for the user's approval. Building it needs a click-to-select for entities (`HumanManager.SetSelectedHumanFromClick` is the model; a click must not open it while a build job is selected), a prefab and an Addressables entry the user makes in the Editor.
- One craft per station at a time (legacy allowed one per order, so one furnace could have several colonists at once).
- The output stays with the crafter until JOB-15 is fixed. It still counts in the colony totals, so `KeepStock` sees it.
