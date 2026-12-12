# 2026-12-12: Entity M4 part 1: beds, containers, lights, and entity saving

## Goal
Continue the entity roadmap ([plan](../plans/entity-system.md)) with M4: entities that do something. While this was under way, the design review ([devlog](2026-12-12-design-review.md)) moved entity saving into M4 (D5) and froze the legacy object side to fixes and bridges (D6). So this change does both: the first three consumers (beds, containers, lights) and the entity save format with a round-trip check. Crafting, doors, farms and the trading post are left for the rest of M4.

## Changes
- **Query service (ENT-8, ENT-15)**, `Assets/Code/Entity/EntityProvider.cs`:
  - The stub became `EntityProvider : IEntityQuery, IEntityEvents`: built entities (on their tiles, no blueprint marker), `GetBuiltComponents<T>()`, `TryGetTile`, and `OnEntityBuilt`/`OnEntityUnbuilt`.
  - `EntityTileService` is its only writer (`Place`/`Remove`/`Refresh` call `UpdateBuiltState`).
- **Bridge (decision D6)**, new `Assets/Code/Resource/WorldObjects/`:
  - `IContainer` (an `IInventoriable` with a `Tile`), `IBed`, `ILightSource`. Legacy `Container`, `Bed` and `LightSource` implement them, and so do `ContainerComponent`, `BedComponent` and the new `LightComponent`.
  - `WorldObjectQuery : IWorldObjectQuery` merges the legacy static lists with built entity components. It's the only place that does.
  - `LightCasting` is the legacy light algorithm, shared by both kinds of light. Its `litTiles` now include the light's own tile.
- **Containers:**
  - Hauling, pickups, food, clothing, `Human.Die`, `ResourceManager` totals and the debug console's "add to all containers" use `IContainer` through the query. Changed: `ContainerPickup`, `CollectResourcesJob`, `EmptyInventoryJob`, `PickupResourcesJob`, `TransferResourcesJob`, `CollectFoodJob`, `WearClothesJob`, `Job.CalculateWorkerResourcePickups`, `Colonist`, `NeedUtilities`, `Human`, `DebugManager`.
  - `ContainerComponent`: weight or volume 0 means no limit, as the legacy `Max` did. The entity data had 0 for the "Max" weight, which would have refused everything.
  - `ResourceManager` recounts totals when an entity container is built or unbuilt. It now also unsubscribes `Inventory.AnyInventoryChanged` in `Dispose` (FLOW-9 rule: fix a class's pairs when it's touched).
- **Beds:**
  - `SleepJob` takes an `IBed` from the query.
  - LIFE-10: it chose the bed after `base.OnJobTaken()`, which had already started the job on the colonist's own tile, so no bed was ever occupied. It now chooses first, picks the *nearest* of equally comfortable beds (it picked the farthest), only frees a bed this colonist is in, and sleeps on the ground if the bed was taken on the way.
  - LIFE-11: `SetTimeToWork(sleepTime)`, so a sleep lasts 8 game hours less the bed's comfort.
  - `BedComponent.SetOccupant` became `StartSleeping`/`StopSleeping`. Legacy `Bed.Occupant` became a property.
- **Lights:**
  - `EEntityComponent.Light` (appended), `LightComponent`, `LightFactory` (`radius`, `colour`), and a Light inspector in `JsonEntitiesEditorComponents`.
  - `EntityLightService` (entry point) casts on built and clears on unbuilt.
  - `torch` (radius 10) and `wooden_lamp` (radius 7) got the component, with the legacy `E67E22` colour.
  - `Tile.lightSourceBrightnesses`/`primaryLightSource` are keyed by `ILightSource`.
  - MAP-16: `Tile.PostChangeObject` recasts the lights in range when `blocksLight` changes. The legacy constructor re-cast ran too early for a 1x1 wall and was removed. `MineJob` uses `LightCasting.RecastLightsNear`.
- **ENT-18:** `StringEnumConverter` on `JsonEntityComponent.Type`, `JsonMaterialStatMod.Stat`/`Operation` and `JsonMaterialTrait.Type`. `entities.json` (129 values) and `materials.json` (41) now store names.
- **Saving (D5)**, new `Assets/Code/Entity/Save/`:
  - `EntitiesSaveData`/`EntitySaveData` (versioned DTOs with `ToJson`/`FromJson`), `ISaveableComponent` (`SaveKey`, `SaveState`, `LoadState`), `EntityLoadContext`.
  - `EntitySaveService` saves and loads. `IBlueprintJobFactory`, implemented by `Assets/Code/Job/Jobs/TaskJobs/EntityBuildJobFactory.cs`, rebuilds a loaded blueprint's job.
  - `ContainerComponent` saves its contents by `EResource` name, with reserved amounts folded back in. On load it skips a resource name it doesn't know.
  - `BlueprintBuilder.CompleteBuild` (shared by `EntityBuildJob.OnJobFinished` and the loader).
- **Tests (TEST-1)**, after the user approved a test assembly: `Assets/Tests/EditMode/Snowship.Tests.EditMode.asmdef` (Editor only, references `Snowship`, `VContainer`, NUnit and Newtonsoft) and `EntityDataTests`. There are 9 tests over the real data files: every buildable definition, material stats and cost overrides, wall material order, lights, container limits, enum names, and the save DTO JSON.
  - The definition test found ENT-19: the farms' harvest data are placeholders. Farms are left out of it until the farms work.
- `tools/playtest/`: `m4-place`, `m4-status`, `m4-haul`, `m4-wall-by-torch`, `m4-sleep`, `m4-roundtrip`.

## Verification
- `tools/unity.sh recompile`: 0 errors, 0 warnings after each step.
- `tools/unity.sh command run_tests --mode EditMode`: 9 of 9 pass (plus the Addressables package's stub test). Container save/load can't be unit-tested yet, because `Inventory` reaches `GameManager` (TEST-1). The unknown-resource skip in `ContainerComponent.LoadState` was added after the Play-mode round-trip and was only compiled.
- Play mode, Quick Start, *Use Entity System for Buildings* on. Results are in the plan's M4 "Result so far":
  - containers: hauled into and paid from an entity chest, and counted in the totals
  - lights: a torch lights 257 tiles, and a wall beside it shadows the tile behind
  - beds: after LIFE-10/11, one colonist holds the entity bed for a full sleep
  - save: a 23-entity round-trip with identical results
- **The first bed runs found the bugs:**
  - Every colonist walked to the one bed, and the bed never had an occupant. They had been sleeping on the ground under it: LIFE-10.
  - Each sleep lasted about 10 game minutes: LIFE-11.
- **Not verified:**
  - legacy beds, chests and torches after the interface change (same code paths, but not run)
  - the legacy-wall shadow case
  - the wooden lamp (no Glass in Quick Start)
  - light colours by eye
  - a full day/night soak
  - real mouse input
  - clothing and food pickups from an entity chest (same `IContainer` path as hauling)
- The console showed two analyzer warnings, in `SharedReferences.cs` (CS0109) and `SaveRegistry.cs` (UAC0005), after a domain reload. Neither file was touched, and the `recompile` reports showed 0 warnings.

## Issues
- Fixed: ENT-18, LIFE-10, LIFE-11, MAP-16 (moved to Resolved in ../issues.md)
- New: ENT-19 (farm harvest placeholders)
- Started: TEST-1 (now covers data and pure logic)
- Updated: ENT-15 (beds, containers, lights bridged; crafting, farms, trading posts, doors left), ENT-8 (provider done), PERS-1 (entity part exists), JOB-13 (walls can also shut a colonist in; seen with `place-wall-ring.cs`)

## Follow-ups / notes for next time
- A built entity `trading_post` counts as a plain container until the trading post is ported (ENT-15).
- Entity ids: loading gives new ids and returns saved id → entity. If saved ids ever need to survive (e.g. other saved systems refer to entities), move `IdProvider<Entity>` past the highest loaded id instead.
- `IWorldObjectQuery` is the cutover's removal list (plan M5): when legacy objects go, it reads entities only, or callers move to `IEntityQuery`.
- Eval snippets can't name `JsonConvert`: `Unity.Localization.ThirdParty.Editor` also defines it. Use `EntitiesSaveData.ToJson`/`FromJson`.
- The world round-trip stays a Play-mode snippet until a map can be built without GameObjects (MAP-11).
