# Entity System (component-based world objects)

> **Status: live.** Since the cutover (plan M5, 2026-12-15, [devlog](../devlog/2026-12-15-entity-m5-cutover.md)) entities are the only buildable objects:
> walls, floors, roofs, doors, furniture, containers, lights, crafting stations, farms and trading posts. Wild plants are
> still legacy (`Plant`, see [resources-objects.md](resources-objects.md)).
>
> **Roadmap: [../plans/entity-system.md](../plans/entity-system.md).** Next: M6 (stats, quality, traits), then M7 (the game save).

## Concepts
- **`Entity`** (`Assets/Code/Entity/Entity.cs`): an id, the `DefinitionId` it was built from (e.g. `wall`), and a type→component dictionary. It also keeps cached lists of `IStatProvider` and `ICostProvider` components.
  - API: `AddComponent`, `TryGet<T>`, `Get<T>`, `Remove<T>`/`Remove(Type)`.
  - Components are keyed by their **runtime type** (`component.GetType()`), so there is at most one component per concrete class, and `TryGet<T>` must be asked for the concrete class (not an interface such as `IEntityLocation`).
  - `OnComponentsChanged` fires after every add or remove. `EntityView` uses it to redraw.
- **`IComponent`** (`Assets/Code/Entity/Components/IComponent.cs`): optional `OnAttach(Entity)` and `OnDetach()` default methods. Components that need their entity (e.g. to find their tile) keep the one passed to `OnAttach`.
- **`EntityRegistry`**: the live entity list, with `OnEntityCreated`/`OnEntityRemoved`. Entities are built first and then passed to `Add(entity)`, so `OnEntityCreated` listeners always see a fully built entity.
- **Definitions** (`JsonEntity`, loaded from `Assets/StreamingAssets/BaseGame/Data/entities.json` by `JsonEntityService` into `JsonEntityRegistry`):
  - id, name, category and sub-category (these drive the build menu)
  - `is_abstract`
  - `components[{type, data}]`
  - `variations[]` (not applied yet, ENT-5). Only for real shape variants (the plant types). Per-material differences use `MaterialOptions` plus material modifiers (decision D3).
- **Factories.**
  - Each `IJsonComponentFactory` maps an `EEntityComponent` id to a component built from `JsonArgs` (a typed accessor over `JObject`).
  - Factories are registered in `EntityServiceInstaller` and collected by `JsonComponentFactoryRegistry`.
  - `JsonEntityLoader.BuildFromDef(def)` creates the entity and adds its components. It does **not** register it; the caller does that once the entity is complete.

## Components (`Assets/Code/Entity/Components/`)
| `EEntityComponent` (int) | Component | Factory data keys |
|---|---|---|
| 0 BaseRecipe | `BaseRecipeComponent` (`ICostProvider`) | `ingredients[{id, amount}]` |
| 1 BaseStats | `BaseStatsC` (in `Assets/Code/Materials/Stats/`) | `EStat` name → value: `BuildTime`, `Integrity`, `Flammability`, ... |
| 2 MaterialOptions | `MaterialOptions` | `allowed.{classes,materials}`, `defaults.{class,material}`, `cost.{byClass,byMaterial}.<key>.{mode: ReplaceAll/Delta, recipe/add/remove}` |
| 3 Building | `BuildingComponent` | `width, height, layer` (0 roof, 1 floor, 2 object; default 2), `blocks_light, walkable, buildable` (default true: can be built on), `walk_speed`, `placement` (list of `EPlacementRule`), `floor_under`, `drag_outline` (see Placement rules); `GetFootprint(rotation)`, `GetCentreOffset(rotation)` |
| 4 Bed | `BedComponent` (`IBed`) | `comfort_amount` |
| 5 Container | `ContainerComponent` (holds an `Inventory`; `IContainer`, saveable) | `weight, volume` (0 means no limit) |
| 6 Crafting | `CraftingComponent` (orders, fuels, on/off; saveable) | — (its recipes come from `materials.json`, see Services) |
| 7 Plant | `PlantComponent` (growth state; saveable) | `growth_time_days`, `sow_cost[{id, amount}]` (empty: free planting), `harvest[{id, min, max}]` (max inclusive); ids are `EResource` names |
| 8 Quality | `QualityComponent` (`IStatProvider`) | `value_multiplier, build_work_multiplier` |
| 9 Rendering | `RenderingComponent` | `sprite_mode` (`single`, `rotations`, `connected`, `growth`), `sprite_path` (`Resources` path), `material_sprite_paths` (material id → path), `pivot_x, pivot_y` |
| 10 Light | `LightComponent` (`ILightSource`) | `radius` (tiles), `colour` (hex without `#`, e.g. `E67E22`) |
| 11 Door | `DoorComponent` (open or closed; not saved) | `open_sprite_path` (a sheet with the same frames as the closed one) |
| 12 TradingPost | `TradingPostComponent` (a marker) | — |

In `entities.json` the `type` is the enum **name** (`"type": "Rendering"`) since ENT-18; the loader still reads the old integers. So never rename a value, and keep appending rather than inserting.

Components added at runtime, not from JSON:
- `MaterialComponent` (the chosen material; stat and cost provider)
- `RequiredResourcesComponent` (needed and delivered amounts)
- `BlueprintMarkerComponent`
- location components: `WorldLocationComponent` (tile and rotation), `InventoryLocationComponent`, `AttachedToEntityComponent`
- `OccupiedTilesComponent`

`LocationService` guarantees an entity has at most one location component.

## Services
- **Built entities (`EntityProvider`: `IEntityQuery`, `IEntityEvents`).** An entity is *built* when it is on its tiles and has no `BlueprintMarkerComponent`.
  - Query: `BuiltEntities`, `IsBuilt`, `GetBuiltComponents<T>()` (every built entity's T), `TryGetTile` (the anchor). By tile, use `Tile.GetEntityAtLayer` / `Tile.Entities`.
  - Events: `OnEntityBuilt` and `OnEntityUnbuilt`, fired after the tiles are updated. `EntityTileService` is the only writer (`Place`, `Remove`, `Refresh` call `UpdateBuiltState`).
  - Jobs, needs, trade and lighting ask `IWorldObjectQuery` instead: containers, beds, lights, trading posts, and `HasObjectOfSubCategory(tile, "Chairs")`. It answers with interfaces (`IContainer`, `IBed`, `ILightSource`), so they don't know the component classes. See [resources-objects.md](resources-objects.md).
- **`EntityLightService`** casts a `LightComponent` when its entity is built and clears it when it is unbuilt. The casting itself is `LightCasting`.
- **Crafting (`EntityCraftingService`, `Assets/Code/Entity/Crafting/`).** A station offers the recipes of the materials whose `Craftable` trait names its definition id in `craftWithEntities` (`CraftingRecipeBook`, built from `materials.json` on first use). `CraftingComponent` holds the player's orders in priority order (`ECraftMode`: `MakeCount`, `KeepStock`, `Forever`), the fuels it may burn (preferred first; none by default) and on/off.
  - Every game minute, each built station that is on and idle starts its first order that wants more and that the colony can supply. `CraftingPlanner` takes the inputs plus enough fuel for the recipe's energy, and an `EntityCraftJob` has the worker fetch them, work the recipe's `time` at the station, and carry the output away. One craft per station at a time; a `MakeCount` order goes when it is done.
  - Inputs, outputs and fuels are legacy Resources through `MaterialResourceBridge` (material id → `EResource`, e.g. `baked_potato` → `BakedPotato`), the crafting counterpart of `EntityCostBridge`.
  - Trap: the output stays in the worker's inventory. Colonists don't empty their inventory on their own (JOB-15), so only that colonist can use it until the player empties it.
  - The player gives orders in `UIStationPanel`, opened by clicking a built station (`StationSelectionService`; see [ui.md](ui.md)).
  - Not yet: unattended crafting (`activeCrafting: false`, ENT-20), the station's active sprite (ENT-21).
- **Doors (`EntityDoorService`).** Every frame, a built door with a human (colonist or trader) within 0.9 tiles of its centre opens; it closes 0.5 real seconds after the last one leaves. On a change it calls `EntityTileService.Refresh`, so the tile's flags and view update. An open door doesn't block light (`Tile.PostChangeObject`) and draws from `open_sprite_path`. A door is walkable whether open or closed, so it never splits a region: inside and outside a ring of walls with a door are one region.
- **Farms (`EntityFarmService`).** A field is a built entity with a `Building` and a `Plant`. Building or sowing one turns dirt into mud.
  - States (`EPlantState`, saved by name): `Growing` → `Grown` → harvested → `Empty` → sown → `Growing`. A new field starts `Growing` (free planting).
  - Every game minute a growing field adds `CalculateGrowthRate(tile)` minutes: brightness × a precipitation multiplier × a temperature multiplier, clamped to 0–1 (static methods). `growth_time_days` is in game days at a full rate.
  - A ripe field gets an `EntityHarvestJob`: the worker gets `Random.Range(min, max + 1)` of each harvest resource. An empty field gets an `EntitySowJob` (work time from `BuildTime`, cost `sow_cost`) only once no field in its region is ripe, so colonists harvest first and then re-sow (the user's rule; job priorities aren't applied, JOB-7).
  - The field's job is `PlantComponent.CurrentJob`; unbuilding cancels it. A loaded field queues its job again on the next minute. `GrowAll()` ripens every field (debug command `growfarms`).
  - Kept open for later (the user's wish): `sow_cost` can hold seeds or the crop itself, and the build menu is the place to gate crops behind research or purchase.
- **Trading posts.** `TradingPostComponent` is only a marker: caravans head for one in their spawn region (`IWorldObjectQuery.GetTradingPostTilesInRegion`). It has no storage, so colonists don't haul into it. Trade itself is [../plans/trade.md](../plans/trade.md).
- **`CostService.ComputeFinalCost(entity)`** starts from the base recipe, applies a material override (by material, then by class) if the material has one, then applies any other `ICostProvider`s.
- **`StatService.TryGet(entity, stat)`** returns `(base + Σadd) × Πmul` over the `IStatProvider` modifiers. `EntityBuildJob` uses it for `EStat.BuildTime`.
  - Every buildable entity has a `BaseStats` component with `BuildTime`, ported from the old object data.
  - Material modifiers apply on top, e.g. `wood` has a ×0.95 `BuildTime` modifier.
  - `Integrity` and `Flammability` are stats too (D3, ENT-16): e.g. a wall has base `Integrity` 1000, and granite multiplies it by 4. A modifier applies to everything made of that material.
- **`EntityCostBridge.ToResourceAmounts(ingredients)`** turns entity `Ingredient`s into legacy `ResourceAmount`s, so the job, hauling and inventory code can pay entity costs (decision D1).
  - Ingredient ids must be `EResource` names (decision D2); anything else throws `KeyNotFoundException`.
  - It is the only place that maps between the two resource models, so MAT-2 only has to replace this class.
- **Entities on tiles (`EntityTileService`).** Each tile holds at most one entity per layer (`Tile.GetEntityAtLayer`, `Tile.Entities`), **blueprints included**, so nothing else can be planned on that layer.
  - `EntityTileService` is the only writer. `LocationService.MoveToTile` calls `Place` after it sets `OccupiedTilesComponent`, and `RemoveAnyLocation`/`Despawn` call `Remove`. So the tiles always match the entity's location.
  - `Refresh(entity)` re-applies an entity to its tiles after it changes, e.g. when a blueprint is built.
  - `Tile.PostChangeObject` and `SetWalkSpeed` fold in only **built** entities (no `BlueprintMarkerComponent`): walkable, blocks light, walk speed, and `buildable` from the highest layer that has one. The roof layer is left out of the walk speed, so a roof doesn't slow the ground under it. Walkability changes update regions (see [map.md](map.md)).
  - `OnTilesChanged` tells `EntityViewManager` to redraw the entities on and around those tiles (connected sprites).
- **`BlueprintBuilder.CreateBlueprint(registry, defId, materialId, tile, rotation)`** does, in order:
  1. build the entity from its definition (unregistered)
  2. only if it has `MaterialOptions`: resolve the material from `IMaterialProvider.Registry`, add a `MaterialComponent`, and check `MaterialOptions.IsAllowed`
     - `materialId` null → `DefaultMaterialId` → the first material of `DefaultClassId`
     - an unknown or disallowed id throws; nothing is registered in that case
  3. add `RequiredResourcesComponent(cost)` and `BlueprintMarkerComponent`
  4. `LocationService.MoveToTile`
  5. `EntityRegistry.Add`
- **`BlueprintBuilder.RemoveEntity(registry, entity)`** despawns and unregisters an entity, blueprint or built (on cancel, when setting up its job fails, and on deconstruction).
- **`EntityTeardownService`** empties the world on `EState.QuitToMenu`: it cancels the build and remove jobs, then unbuilds and unregisters every entity, so lights, containers, field jobs and views go through their normal events (FLOW-2).
- **Rendering.**
  - `EntityViewManager` (MonoBehaviour, on its own root GameObject) creates an `EntityView` per entity. It is resolved eagerly from a `RegisterBuildCallback` in `EntityServiceInstaller`, because nothing injects it.
  - An `EntityView` positions itself from `WorldLocationComponent` (the centre of its footprint, `BuildingComponent.GetCentreOffset`, plus the `pivot_x`/`pivot_y` correction), sorts at `SortingOrder.Object + layer` (floors under furniture), takes its tile's light colour each frame it changes, and draws at 50% alpha while the entity has a `BlueprintMarkerComponent`.
  - **A built roof isn't drawn**, only its blueprint: its sprite is the menu icon, and drawn it would hide the room. The debug command `viewroofs` shows where roofs are.
  - `EntitySprites.GetSprite(entity)` picks the sprite. The sheet comes from the door's `open_sprite_path` while it is open, else `material_sprite_paths[material]`, falling back to `sprite_path`. Then, by `sprite_mode`:
    - `single`: the sheet's first sprite.
    - `rotations`: the sprite at the `WorldLocationComponent.Rotation` index. `EntityBuildJobParams.SetRotation` wraps at the sheet length. The transform is never rotated. A multi-tile sheet (`gin`, 2x1) needs each sprite drawn centred on its rotated footprint; `EntityDataTests` checks it.
    - `growth`: the sheet split evenly over the plant's growth (`PlantComponent.GetSpriteIndex`); the last sprite once ripe.
    - `connected`: each of the 8 neighbours holding an entity with the same `DefinitionId` on the same layer adds its bit, and a diagonal counts only if both orthogonal neighbours beside it match. The sum maps through `Map.bitmaskMap` to one of 47 sprites. Blueprints count, so planned walls already show their shape, and materials don't matter (a wood wall joins a granite wall).
  - `EntitySpriteLoader.LoadSheet(path)` caches whole sliced sheets with `Resources.LoadAll<Sprite>`. `Load(path)` returns the first sprite (icons).
  - `sprite_path` values are e.g. `Sprites/Objects/Torch/torch-base`. A `-bitmask` sheet is either `connected` (walls, fences, floors) or `rotations` (furniture); its name doesn't say which.

## Build path
1. `UIActionsPanelPresenter.CreateBuildButtons` groups the non-abstract `JsonEntity`s by category and sub-category, leaving out the `Farm` and `Terraform` categories. `CreateFarmButtons` lists the `Farm` category under the Farm button (harvesting and sowing are automatic).
2. Clicking one calls `SelectionManager.SetSelectedJob<EntityBuildJob, EntityBuildJobDefinition>(new EntityBuildJobParams(def))`.
   - An entity with `MaterialOptions` gets a row of variations: right-click opens one button per material (`EntityBuildJobParams.GetMaterialIds`: the listed materials in order, then members of allowed classes), each showing that material's sprite.
   - Picking one calls `SetMaterial` and renames the item (e.g. "Granite Wall"). The pick is kept for later drags; it starts at the default material.
3. On drag-release, `SelectionManager.CreateJobAtTile` runs for each tile:
   - Placement was already checked by `EntityBuildJobParams` (see Placement rules). It is checked again just before each blueprint is created, because an earlier one in the same drag may overlap.
   - It calls `BlueprintBuilder.CreateBlueprint(...)` with `EntityBuildJobParams.MaterialId` (null means the default material). The job's `Layer` is the entity's layer.
   - It creates the `EntityBuildJob` and calls `InitializeEntity(entity)`, which:
     - fills `RequiredResources` from `RequiredResourcesComponent` via `EntityCostBridge`
     - sets the work time and XP from `StatService` `BuildTime`
     - hides the base job preview, since `EntityView` draws the blueprint
   - Then `JobManager.AddJob`.
   - If anything throws, the blueprint and job are removed again and the exception is logged.
4. A colonist reserves the cost, collects it from containers (`CollectResourcesJob`), walks to the blueprint and works on it.
5. On finish, `EntityBuildJob.OnJobFinished`:
   - the base job consumes the resources
   - `BlueprintBuilder.CompleteBuild` removes the `BlueprintMarkerComponent` (the view turns opaque) and calls `EntityTileService.Refresh`, which applies the now-built entity to its tiles (e.g. a torch sets walk speed 0.5, and a wall makes its tile unwalkable, blocks light and splits the region if it cuts one) and fires `OnEntityBuilt` (a torch starts to light)
6. **Cancel:** *Remove → Cancel* drags over tiles, and `JobManager.CancelJobsAtTiles` calls `IJob.Cancel()`.
   - Reservations are released, and any collect job in progress is closed.
   - `EntityBuildJob.OnJobCancelled` removes the blueprint entity.
   - Only blueprints are cancelled this way. Built entities are taken down with *Remove* (below).

### Placement rules
`EntityBuildJobParams.TileAllowed` checks every tile of the footprint. The base rules: walkable, buildable, no plant, and nothing on the entity's layer (entity, blueprint or job). The definition's `Building` data adds to or changes them:

| Key | Effect | Used by |
|---|---|---|
| `placement: ["OnWater"]` | Liquid water, in place of buildable ground | dock |
| `placement: ["NoRoof"]` | Nothing that already has a roof | roof, farms |
| `placement: ["NearSupport"]` | Something to hold it within 5 tiles (`SelectionConditions.SupportDistance`) | roof |
| `placement: ["NoFarm"]` | Not on a field | floors, dock |
| `placement: ["NoObjects"]` | No floor or object | farms |
| `floor_under: true` | Floors can be built under it although it can't be walked through | fence |
| `drag_outline: true` | Dragging an area places its outline | wall, fence |

To add a rule: append to `EPlacementRule` (the JSON holds the names), handle it in `EntityBuildJobParams`, and give `EntityDataTests` the entities that should have it.

### Deconstructing
- *Remove* queues a `RemoveJob` on the topmost built entity of each tile: the object first, then the floor. A multi-tile entity gets one job. *Remove Roof* queues a `RemoveRoofJob`.
- `RemoveJob.Deconstruct(entity, worker)` gives the worker the **whole** cost back and everything that was in a container, sends jobs that had reserved from that container back to Ready, gets a sleeper out of a bed, and removes the entity. With `worker` null nothing is given back (debug console).
- Trap: the materials stay in the worker's inventory (JOB-15).
- `RemoveRoofJob` on a natural mountain roof only clears the roof and gives nothing.

Confirmed in Play mode: hauling, building and cancelling ([M2](../devlog/2026-09-29-entity-m2.md)), walls ([M3](../devlog/2026-12-12-entity-m3-walls.md)), placement rules and deconstructing ([M5](../devlog/2026-12-15-entity-m5-cutover.md)).

## Saving (decision D5)
The rest of the game can't save yet (PERS-1), so nothing calls this outside the round-trip check until plan M7.
- **`EntitySaveService.Save()`** returns `EntitiesSaveData` (`version`, `entities[]`); `ToJson`/`FromJson` read and write it. Each `EntitySaveData` holds:
  - `id` (the `Entity.Id` when saved), `definition`, `material` (if any), the anchor tile's `x`/`y`, `rotation`, and `built`
  - `components`: `ISaveableComponent.SaveKey` → that component's state. Everything else comes back from the definition.
- **`Load(data)`** rebuilds each entity through `BlueprintBuilder.CreateBlueprint`, then `CompleteBuild` if it was built, then applies the component states. A blueprint gets its build job back through `IBlueprintJobFactory` (`EntityBuildJobFactory` in NJob, so the entity code doesn't depend on jobs). An entity that fails to load is logged and skipped. It returns saved id → new entity: ids are a per-session counter (`IdProvider<Entity>`), so a loaded entity gets a new `Id`, and anything that refers to another entity must go through this map.
- **What is saved per component:** Container, its contents by `EResource` name. Reserved amounts are saved as plain contents, because reservations belong to jobs, which aren't saved. Bed: nothing (a `Human` has no id, so the occupant is left out; the colonist goes back to bed). Plant: its state and growth (nothing for a fresh field); an unknown state loads as `Growing` with a warning. Door: nothing (it opens again when someone passes). Trading post: nothing. Light: nothing (it has no on/off yet; it lights while built). Crafting: its orders (output, mode, amount), fuels, and `active` when off; the current craft isn't saved (the next minute starts one again), and an order or fuel for a material that no longer exists is dropped with a warning. Required resources: nothing (recomputed from the definition and material).
- **Rule:** a component with state the definition can't give back implements `ISaveableComponent` in the same change, and the round-trip check (`tools/playtest/m4-roundtrip.cs`) covers it.

## Adding a component type
1. Append a value to `EEntityComponent`. **Never rename or reorder**: JSON stores the name, and old files the integer.
2. Create the component (`IComponent`) and a factory (`IJsonComponentFactory`) under `Assets/Code/Entity/Components/Definitions/`.
3. Register the factory in `EntityServiceInstaller` (`builder.Register<IJsonComponentFactory, XFactory>(Lifetime.Singleton)`), and add it to the factory list in `EntityDataTests.LoadData`.
4. Update the Entities JSON editor if it needs a custom inspector: `Assets/Editor/JsonEditors/Editors/EntitiesEditor/JsonEntitiesEditorComponents.cs`.
5. If it has state the definition can't give back, implement `ISaveableComponent` (see Saving).
6. If a gameplay system should find it, query `IEntityQuery.GetBuiltComponents<T>()`; add it to `IWorldObjectQuery` when jobs or needs use it.

## Open issues
Open: ENT-5, ENT-8, ENT-20, ENT-21, ENT-22, JOB-7, JOB-15, MAT-1, MAT-2. Fixed in M1: ENT-1 to ENT-4, ENT-10, ENT-14. Fixed in M2: ENT-7, ENT-11. Fixed in M3: ENT-6, ENT-12, ENT-13, ENT-16. Fixed in M4: ENT-15, ENT-18, ENT-19. Fixed in M5: ENT-9, ENT-17, ED-1. See [issues.md](../issues.md).
