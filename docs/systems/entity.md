# Entity System (new, component-based world objects)

> **Status: work in progress, not yet connected to gameplay.** It is meant to replace
> `ObjectPrefab`/`ObjectInstance` (see [resources-objects.md](resources-objects.md)). Everything
> described here is committed (2026-09-28). Treat failures here as *unfinished*, not regressions.
>
> **The roadmap for finishing it is [../plans/entity-system.md](../plans/entity-system.md):** open
> design decisions D1–D4 and milestones M1–M7, each with a Play-mode "done when" check.

## Concepts
- **`Entity`** (`Assets/Code/Entity/Entity.cs`): an id plus a type→component dictionary. It also keeps cached lists of `IStatProvider` and `ICostProvider` components.
  - API: `AddComponent`, `TryGet<T>`, `Get<T>`, `Remove<T>`/`Remove(Type)`.
  - Components are keyed by their **runtime type** (`component.GetType()`), so there is at most one component per concrete class, and `TryGet<T>` must be asked for the concrete class (not an interface such as `ILocation`).
  - `OnComponentsChanged` fires after every add or remove. `EntityView` uses it to redraw.
- **`IComponent`** (`Assets/Code/Entity/Components/IComponent.cs`): optional `OnAttach(Entity)` and `OnDetach()` default methods.
- **`EntityRegistry`**: the live entity list, with `OnEntityCreated`/`OnEntityRemoved`. Entities are built first and then passed to `Add(entity)`, so `OnEntityCreated` listeners always see a fully built entity.
- **Definitions** (`JsonEntity`, loaded from `Assets/StreamingAssets/BaseGame/Data/entities.json` by `JsonEntityService` into `JsonEntityRegistry`):
  - id, name, category and sub-category (these drive the build menu)
  - `is_abstract`
  - `components[{type, data}]`
  - `variations[]` (not applied yet, ENT-5)
- **Factories.**
  - Each `IJsonComponentFactory` maps an `EEntityComponent` id to a component built from `JsonArgs` (a typed accessor over `JObject`).
  - Factories are registered in `EntityServiceInstaller` and collected by `JsonComponentFactoryRegistry`.
  - `JsonEntityLoader.BuildFromDef(def)` creates the entity and adds its components. It does **not** register it; the caller does that once the entity is complete.

## Components (`Assets/Code/Entity/Components/`)
| `EEntityComponent` (int) | Component | Factory data keys |
|---|---|---|
| 0 BaseRecipe | `BaseRecipeComponent` (`ICostProvider`) | `ingredients[{id, amount}]` |
| 1 BaseStats | `BaseStatsC` (in `Assets/Code/Materials/Stats/`) | stat name → value |
| 2 MaterialOptions | `MaterialOptions` | `allowed.{classes,materials}`, `defaults.{class,material}`, `cost.{byClass,byMaterial}.<key>.{mode: ReplaceAll/Delta, recipe/add/remove}` |
| 3 Building | `BuildingComponent` | `width, height, integrity, blocks_light, walkable, walk_speed, flammability`; `GetFootprint(rotation)` |
| 4 Bed | `BedComponent` | `comfort_amount` |
| 5 Container | `ContainerComponent` (legacy `Inventory`) | `weight, volume` |
| 6 Crafting | `CraftingComponent` (empty marker) | — |
| 7 Plant | `PlantComponent` | `growth_time_days, seed_resource, harvest_materials[]` (legacy `Resource` ids) |
| 8 Quality | `QualityComponent` (`IStatProvider`) | `value_multiplier, build_work_multiplier` |
| 9 Rendering | `RenderingComponent` | `sprite_path` (`Resources` path), `pivot_x, pivot_y` |

Components added at runtime, not from JSON:
- `MaterialComponent` (the chosen material; stat and cost provider)
- `RequiredResourcesComponent` (needed and delivered amounts)
- `BlueprintMarkerComponent`
- location components: `WorldLocationComponent` (tile and rotation), `InventoryLocationComponent`, `AttachedToEntityComponent`
- `OccupiedTilesComponent`

`LocationService` guarantees an entity has at most one location component.

## Services
- **`CostService.ComputeFinalCost(entity)`** starts from the base recipe, applies a material override (by material, then by class) if the material has one, then applies any other `ICostProvider`s.
- **`StatService.TryGet(entity, stat)`** returns `(base + Σadd) × Πmul` over the `IStatProvider` modifiers. Nothing calls it yet.
- **`BlueprintBuilder.CreateBlueprint(registry, defId, materialId, tile, rotation)`** does, in order:
  1. build the entity from its definition (unregistered)
  2. only if it has `MaterialOptions`: resolve the material from `IMaterialProvider.Registry`, add a `MaterialComponent`, and check `MaterialOptions.IsAllowed`
     - `materialId` null → `DefaultMaterialId` → the first material of `DefaultClassId`
     - an unknown or disallowed id throws; nothing is registered in that case
  3. add `RequiredResourcesComponent(cost)` and `BlueprintMarkerComponent`
  4. `LocationService.MoveToTile`
  5. `EntityRegistry.Add`
- **Rendering.**
  - `EntityViewManager` (MonoBehaviour, on its own root GameObject) creates an `EntityView` per entity. It is resolved eagerly from a `RegisterBuildCallback` in `EntityServiceInstaller`, because nothing injects it.
  - An `EntityView` positions itself from `WorldLocationComponent` (tile centre plus the `pivot_x`/`pivot_y` correction), loads its sprite from `RenderingComponent`, uses `SortingOrder.Object`, and draws at 50% alpha while the entity has a `BlueprintMarkerComponent`.
  - `EntitySpriteLoader.Load(path)` loads and caches sprites for both `EntityView` and `JsonEntity.Icon`. It uses `Resources.LoadAll<Sprite>` and takes the first sprite, because legacy sheets are sliced. There is no rotation or bitmask support yet (ENT-13).
  - `sprite_path` values point into the legacy sheets, e.g. `Sprites/Objects/Torch/torch-base`.

## Build path (behind a debug flag)
1. Enable *Snowship → Snowship Debug Settings → "Use Entity System for Buildings"*. The flag is stored in `PlayerPrefs` as `DebugSettings/Use Entity System for Buildings`.
2. `UIActionsPanelPresenter.CreateBuildButtons` groups the non-abstract `JsonEntity`s by category and sub-category, leaving out the `Farm` and `Terraform` categories.
3. Clicking one calls `SelectionManager.SetSelectedJob<EntityBuildJob, EntityBuildJobDefinition>(new EntityBuildJobParams(def))`.
4. On drag-release, `SelectionManager.OnSelectCanceled`, for each tile:
   - calls `BlueprintBuilder.CreateBlueprint(...)` with a null material (there's no picker yet)
   - if that throws, logs the exception and skips the tile, so no job is created
   - otherwise creates the `EntityBuildJob`, calls `InitializeEntity`, then `JobManager.AddJob`
5. When the job finishes, `EntityBuildJob.OnJobFinished` removes the `BlueprintMarkerComponent`, and the view turns opaque.
   - Confirmed in Play mode 2026-09-28.
   - The job is free and has no effect on the tile yet (ENT-7, ENT-11, ENT-12).

## Adding a component type
1. Append a value to `EEntityComponent`. **Never reorder**: JSON stores the integer.
2. Create the component (`IComponent`) and a factory (`IJsonComponentFactory`) under `Assets/Code/Entity/Components/Definitions/`.
3. Register the factory in `EntityServiceInstaller` (`builder.Register<IJsonComponentFactory, XFactory>(Lifetime.Singleton)`).
4. Update the Entities JSON editor if it needs a custom inspector: `Assets/Editor/JsonEditors/Editors/EntitiesEditor/JsonEntitiesEditorComponents.cs`.

## Open issues
Open: ENT-5 to ENT-9, ENT-11, ENT-12, ENT-13, ENT-15, ENT-16, MAT-1, MAT-2, JOB-5 (resource bridging). Fixed in M1: ENT-1 to ENT-4, ENT-10, ENT-14. See [issues.md](../issues.md).
