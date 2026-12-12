# Entity System (new, component-based world objects)

> **Status: work in progress, not yet connected to gameplay.** It is meant to replace
> `ObjectPrefab`/`ObjectInstance` (see [resources-objects.md](resources-objects.md)). Everything
> described here is committed (2026-09-28). Treat failures here as *unfinished*, not regressions.
>
> **The roadmap for finishing it is [../plans/entity-system.md](../plans/entity-system.md):** open
> design decisions D1–D4 and milestones M1–M7, each with a Play-mode "done when" check.

## Concepts
- **`Entity`** (`Assets/Code/Entity/Entity.cs`): an id, the `DefinitionId` it was built from (e.g. `wall`), and a type→component dictionary. It also keeps cached lists of `IStatProvider` and `ICostProvider` components.
  - API: `AddComponent`, `TryGet<T>`, `Get<T>`, `Remove<T>`/`Remove(Type)`.
  - Components are keyed by their **runtime type** (`component.GetType()`), so there is at most one component per concrete class, and `TryGet<T>` must be asked for the concrete class (not an interface such as `ILocation`).
  - `OnComponentsChanged` fires after every add or remove. `EntityView` uses it to redraw.
- **`IComponent`** (`Assets/Code/Entity/Components/IComponent.cs`): optional `OnAttach(Entity)` and `OnDetach()` default methods.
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
| 3 Building | `BuildingComponent` | `width, height, layer` (0 roof, 1 floor, 2 object; default 2), `blocks_light, walkable, buildable` (default true: can be built on), `walk_speed`; `GetFootprint(rotation)` |
| 4 Bed | `BedComponent` | `comfort_amount` |
| 5 Container | `ContainerComponent` (legacy `Inventory`) | `weight, volume` |
| 6 Crafting | `CraftingComponent` (empty marker) | — |
| 7 Plant | `PlantComponent` | `growth_time_days, seed_resource, harvest_materials[]` (legacy `Resource` ids) |
| 8 Quality | `QualityComponent` (`IStatProvider`) | `value_multiplier, build_work_multiplier` |
| 9 Rendering | `RenderingComponent` | `sprite_mode` (`single`, `rotations`, `connected`), `sprite_path` (`Resources` path), `material_sprite_paths` (material id → path), `pivot_x, pivot_y` |

Components added at runtime, not from JSON:
- `MaterialComponent` (the chosen material; stat and cost provider)
- `RequiredResourcesComponent` (needed and delivered amounts)
- `BlueprintMarkerComponent`
- location components: `WorldLocationComponent` (tile and rotation), `InventoryLocationComponent`, `AttachedToEntityComponent`
- `OccupiedTilesComponent`

`LocationService` guarantees an entity has at most one location component.

## Services
- **`CostService.ComputeFinalCost(entity)`** starts from the base recipe, applies a material override (by material, then by class) if the material has one, then applies any other `ICostProvider`s.
- **`StatService.TryGet(entity, stat)`** returns `(base + Σadd) × Πmul` over the `IStatProvider` modifiers. `EntityBuildJob` uses it for `EStat.BuildTime`.
  - Every buildable entity has a `BaseStats` component with `BuildTime`, ported from the legacy `objects.txt` `TimeToBuild`.
  - Material modifiers apply on top, e.g. `wood` has a ×0.95 `BuildTime` modifier.
  - `Integrity` and `Flammability` are stats too (D3, ENT-16): e.g. a wall has base `Integrity` 1000, and granite multiplies it by 4. A modifier applies to everything made of that material.
- **`EntityCostBridge.ToResourceAmounts(ingredients)`** turns entity `Ingredient`s into legacy `ResourceAmount`s, so the job, hauling and inventory code can pay entity costs (decision D1).
  - Ingredient ids must be `EResource` names (decision D2); anything else throws `KeyNotFoundException`.
  - It is the only place that maps between the two resource models, so MAT-2 only has to replace this class.
- **Entities on tiles (`EntityTileService`).** Each tile holds at most one entity per layer (`Tile.GetEntityAtLayer`, `Tile.Entities`), **blueprints included**, so nothing else can be planned on that layer.
  - `EntityTileService` is the only writer. `LocationService.MoveToTile` calls `Place` after it sets `OccupiedTilesComponent`, and `RemoveAnyLocation`/`Despawn` call `Remove`. So the tiles always match the entity's location.
  - `Refresh(entity)` re-applies an entity to its tiles after it changes, e.g. when a blueprint is built.
  - `Tile.PostChangeObject` and `SetWalkSpeed` fold in only **built** entities (no `BlueprintMarkerComponent`): walkable, blocks light, walk speed, and `buildable` when the entity is on a higher layer than any legacy object. Walkability changes update regions (see [map.md](map.md)).
  - `OnTilesChanged` tells `EntityViewManager` to redraw the entities on and around those tiles (connected sprites).
- **`BlueprintBuilder.CreateBlueprint(registry, defId, materialId, tile, rotation)`** does, in order:
  1. build the entity from its definition (unregistered)
  2. only if it has `MaterialOptions`: resolve the material from `IMaterialProvider.Registry`, add a `MaterialComponent`, and check `MaterialOptions.IsAllowed`
     - `materialId` null → `DefaultMaterialId` → the first material of `DefaultClassId`
     - an unknown or disallowed id throws; nothing is registered in that case
  3. add `RequiredResourcesComponent(cost)` and `BlueprintMarkerComponent`
  4. `LocationService.MoveToTile`
  5. `EntityRegistry.Add`
- **`BlueprintBuilder.RemoveBlueprint(registry, entity)`** despawns and unregisters a blueprint (on cancel, or when setting up its job fails).
- **Rendering.**
  - `EntityViewManager` (MonoBehaviour, on its own root GameObject) creates an `EntityView` per entity. It is resolved eagerly from a `RegisterBuildCallback` in `EntityServiceInstaller`, because nothing injects it.
  - An `EntityView` positions itself from `WorldLocationComponent` (tile centre plus the `pivot_x`/`pivot_y` correction), sorts at `SortingOrder.Object + layer` like legacy objects (floors under furniture), takes its tile's light colour each frame it changes, and draws at 50% alpha while the entity has a `BlueprintMarkerComponent`.
  - `EntitySprites.GetSprite(entity)` picks the sprite. The sheet comes from `material_sprite_paths[material]`, falling back to `sprite_path`. Then, by `sprite_mode`:
    - `single`: the sheet's first sprite.
    - `rotations`: the sprite at the `WorldLocationComponent.Rotation` index. `EntityBuildJobParams.SetRotation` wraps at the sheet length, as legacy `BuildJobParams` does. The transform is never rotated.
    - `connected`: the legacy bitmask rule (`ResourceManager.BitSumObjects`). Each of the 8 neighbours holding an entity with the same `DefinitionId` on the same layer adds its bit, and a diagonal counts only if both orthogonal neighbours beside it match. The sum maps through `Map.bitmaskMap` to one of 47 sprites. Blueprints count, so planned walls already show their shape, and materials don't matter (a wood wall joins a granite wall).
  - `EntitySpriteLoader.LoadSheet(path)` caches whole sliced sheets with `Resources.LoadAll<Sprite>`, the same call (so the same sprite order) as legacy `ObjectPrefab`. `Load(path)` returns the first sprite (icons).
  - `sprite_path` values point into the legacy sheets, e.g. `Sprites/Objects/Torch/torch-base`. The legacy rule picks the mode: objects with `Bitmasking` are `connected`; others with a `-bitmask` sheet are `rotations`.

## Build path (behind a debug flag)
1. Enable *Snowship → Snowship Debug Settings → "Use Entity System for Buildings"*. The flag is stored in `PlayerPrefs` as `DebugSettings/Use Entity System for Buildings`.
2. `UIActionsPanelPresenter.CreateBuildButtons` groups the non-abstract `JsonEntity`s by category and sub-category, leaving out the `Farm` and `Terraform` categories.
3. Clicking one calls `SelectionManager.SetSelectedJob<EntityBuildJob, EntityBuildJobDefinition>(new EntityBuildJobParams(def))`.
   - An entity with `MaterialOptions` gets the legacy variation row: right-click opens one button per material (`EntityBuildJobParams.GetMaterialIds`: the listed materials in order, then members of allowed classes), each showing that material's sprite.
   - Picking one calls `SetMaterial` and renames the item (e.g. "Granite Wall"). The pick is kept for later drags; it starts at the default material.
4. On drag-release, `SelectionManager.CreateJobAtTile` runs for each tile:
   - Placement was already checked by `EntityBuildJobParams`: every footprint tile must be walkable, buildable and plant-free, with nothing on the entity's layer (legacy object, entity or blueprint, or a job on that layer). It is checked again just before each blueprint is created, because an earlier one in the same drag may overlap.
   - It calls `BlueprintBuilder.CreateBlueprint(...)` with `EntityBuildJobParams.MaterialId` (null means the default material). The job's `Layer` is the entity's layer, the same numbering as legacy `BuildJob`.
   - It creates the `EntityBuildJob` and calls `InitializeEntity(entity)`, which:
     - fills `RequiredResources` from `RequiredResourcesComponent` via `EntityCostBridge`
     - sets the work time and XP from `StatService` `BuildTime`
     - hides the base job preview, since `EntityView` draws the blueprint
   - Then `JobManager.AddJob`.
   - If anything throws, the blueprint and job are removed again and the exception is logged.
5. A colonist reserves the cost, collects it from containers (`CollectResourcesJob`), walks to the blueprint and works on it.
6. On finish, `EntityBuildJob.OnJobFinished`:
   - the base job consumes the resources
   - the `BlueprintMarkerComponent` is removed, and the view turns opaque
   - `EntityTileService.Refresh` applies the now-built entity to its tiles (e.g. a torch sets walk speed 0.5, and a wall makes its tile unwalkable, blocks light and splits the region if it cuts one)
7. **Cancel:** *Remove → Cancel* drags over tiles, and `JobManager.CancelJobsAtTiles` calls `IJob.Cancel()`.
   - Reservations are released, and any collect job in progress is closed.
   - `EntityBuildJob.OnJobCancelled` removes the blueprint entity.
   - Only blueprints are cancelled this way. There is no deconstruct job for built entities yet.

Steps 5–7 were confirmed in Play mode on 2026-09-29, with Wood hauled from a legacy chest; see the [M2 devlog](../devlog/2026-09-29-entity-m2.md). Walls (a 5×5 ring of wood and granite) were confirmed on 2026-12-12; see the [M3 devlog](../devlog/2026-12-12-entity-m3-walls.md).

## Adding a component type
1. Append a value to `EEntityComponent`. **Never reorder**: JSON stores the integer.
2. Create the component (`IComponent`) and a factory (`IJsonComponentFactory`) under `Assets/Code/Entity/Components/Definitions/`.
3. Register the factory in `EntityServiceInstaller` (`builder.Register<IJsonComponentFactory, XFactory>(Lifetime.Singleton)`).
4. Update the Entities JSON editor if it needs a custom inspector: `Assets/Editor/JsonEditors/Editors/EntitiesEditor/JsonEntitiesEditorComponents.cs`.

## Open issues
Open: ENT-5, ENT-8, ENT-9, ENT-15, ENT-17, MAT-1, MAT-2. Fixed in M1: ENT-1 to ENT-4, ENT-10, ENT-14. Fixed in M2: ENT-7, ENT-11. Fixed in M3: ENT-6, ENT-12, ENT-13, ENT-16. See [issues.md](../issues.md).
