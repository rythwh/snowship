# Plan: finish the entity system

Written 2026-09-28. **Status: M1 done (2026-09-28, [devlog](../devlog/2026-09-28-entity-m1.md)); M2 done (2026-09-29, [devlog](../devlog/2026-09-29-entity-m2.md)); M3 done (2026-12-12, [devlog](../devlog/2026-12-12-entity-m3-walls.md)); ENT-5 moves to the plants work in M4. M4 next.** Tick tasks off and update the milestone status as work lands.
Issue details live in [../issues.md](../issues.md). This plan only orders them and says when each step
counts as done. How the system works today is in [../systems/entity.md](../systems/entity.md).

## Goal
Make the component-based `Entity` path able to replace legacy `ObjectPrefab`/`ObjectInstance` for
buildable objects, one vertical slice at a time. Each milestone ends with something you can see work
in Play mode (Quick Start, with *Snowship Debug Settings → Use Entity System for Buildings* on).

## Where it stands
- *After M2:* with the debug flag on, placing an entity creates a translucent blueprint and an `EntityBuildJob`.
  - A colonist reserves the cost, fetches it from a container, works for the entity's `BuildTime`, and the cost is consumed.
  - The entity turns opaque and applies its building flags to its tile.
  - *Remove → Cancel* removes blueprints and releases the reserved resources.
- *After M3:* entities have layers (floor, object, roof) and share tiles with legacy objects by layer.
  - Walls build in any of 7 materials, connect visually (blueprints too), block light and colonists, and split regions.
  - Rotatable objects draw the sprite for their rotation.
  - Right-clicking an item with a material choice (the wall) opens a row of material buttons, as legacy variations do.
- Still missing:
  - any gameplay use of built entities (ENT-15, M4)
  - deconstructing a built entity
- *Before M1*, placing anything threw (ENT-1 to ENT-3), left an orphan entity behind (ENT-10),
  and nothing rendered (ENT-4).

Two data facts make the first slices cheap:
- Every ingredient id on a **buildable** (non-abstract) entity is already a valid legacy `EResource`
  name (`Wood`, `Brick`, `Iron`, `Cloth`, `Glass`, `Log`, `CottonSeed`, `Potato`, `WheatSeed`).
  `IResourceQuery.GetResourceByString` is a case-sensitive `Enum.Parse` on the enum name, so these
  resolve as they are.
- Every entity has a matching legacy sprite folder under `Assets/Resources/Sprites/Objects/<Name>/`.
  - Only a few have a plain `-base` sheet: `anvil`, `basket`, `roof`, `torch`, `wooden_lamp`, and `gin`/`wheat_farm` alongside a bitmask sheet.
  - Most have only a `-bitmask` sheet (rotation or connected sprites). That includes the chair, bed, table, doors, floors, chests and trading post, which need ENT-13 to look right.

The mixed id formats (ENT-6) only appear in the `MaterialOptions` cost overrides on the *abstract*
entities: wall, fence, furnace and splitting block.

## Decisions
**Decided 2026-09-29: the user chose the recommended option for all four (D1a, D2 legacy-now/bare-later, D3 MaterialOptions + material stats, D4 layer key on Building).** The table is kept for the reasoning. To change a decision, edit it here before starting the milestone that depends on it.

| # | Decision | Options | Recommended | Needed by |
|---|---|---|---|---|
| D1 | How entity costs reach the job and inventory system (MAT-2) | **(a)** Bridge now: one resolver maps `Ingredient.ResourceId` → legacy `Resource`, and everything downstream stays legacy. **(b)** Migrate inventory, hauling and crafting to `Material` first. | **(a).** MAT-2 touches inventory, jobs, crafting, trade, farms and UI, which would stall the entity work for a long time. Keep every conversion in one class so MAT-2 only has to replace that class. | M2 |
| D2 | Ingredient id scheme (MAT-1, ENT-6) | Legacy `EResource` names; `class/id`; bare material id | Short term, legacy names in `entities.json` (required by D1a). When MAT-2 happens, move to **bare material ids**, which is how `MaterialRegistry` keys them. Drop `class/id` from ingredient lists. | M2 (legacy names), M3 (the override lists) |
| D3 | Per-material variants: `variations` or `MaterialOptions` | Walls have 7 variations that only change `integrity`/`flammability`, *and* a `MaterialOptions` with 7 per-material cost overrides. That's the same axis described twice. | Use **`MaterialOptions` for "same shape, different material"**. Per-material stat differences go in material `modifiers` (`EStat.Integrity`, `EStat.Flammability` and `EStat.WalkSpeed` already exist), and are read through `StatService`. Keep `variations` for real shape/visual variants (the plant types). See ENT-16. | M3 |
| D4 | How several things share a tile | Legacy uses integer layers: floor, object and roof can coexist, and roofs aren't objects at all (`Tile.SetRoof`). Entities have no layer. | Add a `layer` key to the Building component data (`BuildingComponent.Layer`, default the object layer), and index entities per tile and layer in one place (the `EntityTileIndex` in M3). Keep roofs as `Tile.SetRoof` for now. | M3 |

## Milestones

### M1: Placing an entity works and it's visible ✅ (2026-09-28)
Scope: pipeline correctness only. No gameplay effect yet.
- [x] **ENT-1**: `Entity.AddComponent` keys by `component.GetType()`. `TryGet<T>`, `Remove<T>` and `LocationService` already use concrete types, so nothing else changes.
- [x] **ENT-2**: `BlueprintBuilder` depends on `IMaterialProvider` and reads `.Registry` when `CreateBlueprint` is called, not in its constructor (`Registry` is null until `StartAsync` finishes). Remove `RegisterEntryPoint<MaterialRegistry>` from `ResourceServiceInstaller`. `BlueprintBuilder` is the only class that injects `MaterialRegistry` (`CraftableComponent` already goes through `IMaterialProvider`), so nothing else breaks.
- [x] **ENT-3**: when an entity has no `MaterialOptions`, it gets no `MaterialComponent`. Otherwise use `MaterialOptions.DefaultMaterialId`. Remove the hard-coded `"wood/plank"` from `SelectionManager`. A material picker comes later (M3).
- [x] **ENT-10**: make `CreateBlueprint` all-or-nothing. Build the entity off-registry and add it to `EntityRegistry` only after all its components are attached, or remove it on failure. That also gives ENT-4 the right event order.
- [x] **ENT-4**:
  - Make sure `EntityViewManager` actually gets created, for example by resolving it from an entry point, or by building it from `GameLifetimeScope`.
  - Fire `OnEntityCreated` only after the entity is fully built.
  - Let views refresh when components change: add an `Entity.OnComponentsChanged` event, or have `LocationService` notify.
  - Tint blueprints (translucent) differently from built entities.
- [x] **ENT-6 (sprites only)**: set `sprite_path` for each entity to its legacy sheet, e.g. `Sprites/Objects/Torch/torch-base`.
  - The files are lowercase and hyphenated.
  - Bitmask-only entities can point at their `-bitmask` sheet and show its first sprite as a placeholder until ENT-13.
  - [S] Check what `Resources.Load<Sprite>` returns for a multi-sprite sheet. It may need `LoadAll<Sprite>(...)[0]`, in both `EntityView` and `JsonEntity.Icon`.
  - ~~Delete or move `Assets/StreamingAssets/BaseGame/Entities/house.png`.~~ Left in place; it's unused.
- [x] **ENT-7 / FLOW-6, job icon**: `JobRegistry.LoadIcon` logs `InvalidKeyException` for `ui_icon_job_EntityBuild` on every Quick Start, before anything is placed. Either the user adds that Addressables entry in the Editor (the only Editor-side task in M1), or the entity job falls back to the entity's icon and skips the lookup. *Done:* `LoadIcon` now checks that the key exists and logs a warning instead. The Addressables entry is still missing; adding it is an Editor task for the user.
- [x] **ENT-14**: filter the entity build menu the same way the legacy one is filtered (no Farm, and no Terraform unless variations are expanded), until farms get their own milestone.
- [x] **MAT-3**: remove the per-material `Debug.Log`, so the console is readable while testing.
- [ ] *Optional but useful:* an EditMode test (or a *Snowship* menu validator) that checks every non-abstract definition:
  - it builds through `JsonEntityLoader`
  - each ingredient resolves through the D1 resolver
  - each `sprite_path` loads

  `com.unity.test-framework` 1.8.0 is already in the manifest, but this needs a new test `.asmdef` that references `Snowship`. That's a project-structure change, so ask first.

**Done when:** with the flag on, placing a `torch` on grass shows a translucent torch sprite, and the console has no errors from Quick Start through placement. Cancelling blueprints comes in M2.

**Result (2026-09-28):** passed. Three torches were placed through `SelectionManager.OnSelectCanceled`:
- The console had 0 errors, and 1 warning for the missing job icon.
- The views sat at the tile centres with `torch-base` at 50% alpha.
- After unpausing, colonists finished all three jobs and the views turned opaque.

The optional data validator was not added; it needs the `.asmdef` decision.

### M2: One simple entity built end-to-end
The slice is `torch`: 1×1, walkable, no material choice, costs 2 Wood, and has a plain `-base` sprite, so it looks right before ENT-13. It won't emit light until M4.

Prerequisites. Entity jobs go through the same `Close`/`ReturnJob`/`OnJobFinished` path as legacy jobs, so these are blockers, not side quests:
- [x] **JOB-1**, **JOB-2**, **JOB-3**: close/return re-entry and the null checks
- [x] **JOB-5**: consume the reserved resources. Otherwise building is free on both paths.
- [x] **JOB-4**: unsubscribe jobs from `OnTimeChanged` when they're removed
- [x] Found and fixed along the way: JOB-9 (a queued job could be taken twice), JOB-10 (double Started transition), JOB-11 (collect jobs dropped their parent), RES-7 (`TakeReservedResources` deducted twice), LIFE-6 (`SleepJob` stalled every colonist after the first night), LIFE-7/LIFE-8 (eating and fetching food), JOB-12 (crafting jobs dropped without releasing the worker)

Entity work:
- [x] **D1 resolver**: `EntityCostBridge` in `Assets/Code/Entity/Components/Cost/` turns `List<Ingredient>` into `List<ResourceAmount>` through `EResource` names, and throws clearly on an unknown id.
- [x] **ENT-7 / ENT-11**, `EntityBuildJob` (the preview is hidden; legacy `TimeToBuild` was ported into `entities.json` as `BaseStats.BuildTime`):
  - fill `RequiredResources` from the entity's `RequiredResourcesComponent` through the bridge
  - call `SetTimeToWork` and set `Experience` from `StatService.TryGet(entity, EStat.BuildTime)`, falling back to a base stat or the definition default
  - set the `JobPreviewObject` sprite the same way `BuildJob.SetJobPreviewObject` does, or hide it and let `EntityView` draw the blueprint (pick one, so the object doesn't render twice)
- [x] **ENT-7**, cancel and remove (added a *Remove → Cancel* tool, `CancelJobDefinition`, since the refactor had left no way to cancel jobs): when an `EntityBuildJob` is cancelled or removed before it finishes, call `LocationService.Despawn` and `EntityRegistry.Remove`.
- [x] **ENT-12 (minimum)**: `EntityTileService` puts a finished entity on its tiles, and `Tile` folds in walkable, blocks light and walk speed. Added `NoBuiltEntity` so entities can't stack. M3 grows this into a per-layer index.

**Done when:** in Quick Start, a colonist picks up Wood, walks to the blueprint, works on it, and the torch turns opaque. The colony's Wood total drops by the cost. Cancelling a blueprint removes it. No console errors.

**Result (2026-09-29):** passed. With a legacy chest holding the Wood (Quick Start has none):
- The chest dropped by exactly 2 Wood per torch, and a torch without Wood waited.
- The built tiles got walk speed 0.5.
- Cancelling mid-haul returned the reservation and removed the blueprint.
- A full in-game day of soak (including sleep) logged 0 errors.

See the [devlog](../devlog/2026-09-29-entity-m2.md). Reusable test snippets are in `tools/playtest/`.

### M3: Walls, and multiple things on a tile
Prerequisites:
- [x] **MAP-8**: sort the legacy object layers (`PostChangeObject` depends on the order)
- [x] **MAP-9**: split regions when a wall divides one, and merge them when a tile opens up. Mining uses the same code.
- [x] Decisions **D3** and **D4** made (2026-09-29)

Entity work:
- [x] **ENT-12**:
  - ~~Add an `EntityTileIndex` service~~ *Done differently:* each `Tile` holds one entity per layer (blueprints included), written only by `EntityTileService`, which `LocationService` calls. One source of truth instead of a second index beside `Tile.Entities`.
  - Make `Tile.PostChangeObject` fold in the entities it holds:
    - `walkable`, `buildable`, `blocksLight` and walk speed
    - calls to `RecalculateLighting` and `RecalculateRegionsAtTile`
  - Give the selection conditions entity-aware versions: `NoSameLayerEntity`, and checks that cover the whole `BuildingComponent.GetFootprint`, not just the anchor tile. *They live in `EntityBuildJobParams`, because definition conditions only get the definition's layer.*
  - Derive the job layer from the entity's layer. *Legacy actually uses just `prefab.layer` (`BuildJobParams.Layer` starts at 0), so entity jobs use the entity layer, and the two kinds of build job see each other.*
- [x] **ENT-13**: rendering for connected sprites and rotations (`sprite_mode`, `material_sprite_paths`, `EntitySprites`):
  - Walls, fences and doors need the legacy bitmask behaviour (`Assets/Code/Map/Runtime/MapRuntime.Rendering.cs` and `ObjectPrefab`'s `-bitmask` sheets).
  - Rotatable objects need a sprite per rotation.
  - Handle the rotation TODO in `EntityView`.
- [x] **ENT-16 / D3**: move the per-material integrity and flammability into material modifiers, read building stats through `StatService`, and drop the wall variations. *Also dropped the fence, furnace and splitting-block variations.*
- [ ] **ENT-5**: decide what's left for variations (the plant types), then apply them in `JsonEntityLoader`: merge each variation's component `data` over the base's by component type, and build under the variation id. *Only `plant` has variations now, and Terraform is hidden from the entity build menu, so this can move to the farms/plants work in M4.*
- [x] **ENT-6 (ids)**: rewrite the `MaterialOptions` cost overrides using the D2 scheme. Add the missing materials (`mudbrick`, `brick`, `compacted_snow`, class `refined`) to `materials.json`, or remove them from `allowed`. *Added them; costs use the `objects.txt` amounts.*
- [x] Material picker in the build menu: variation-style sub-buttons over `MaterialOptions.Allowed*`, which feed `EntityBuildJobParams.SetMaterial` (already wired through to `CreateBlueprint`). *The user chose the legacy variation row (right-click) over a row that opens on left-click.*

**Done when:** you can build a wood wall and a granite wall in a line, they connect visually, block light and colonists, and splitting a room with a wall creates two regions.

**Result (2026-12-12):** passed, with granite chosen through `EntityBuildJobParams.SetMaterial` in a playtest snippet (the picker came after; `pick-wall-material.cs` checks it through the buttons' own click handlers). A 5×5 ring (bottom side granite, the rest wood) was placed through `SelectionManager`, hauled and built by colonists:
- 60 Wood went to 5, exactly 11 walls × 5.
- Every wall tile was unwalkable and blocked light, with a null region.
- The 3×3 inside became its own 9-tile region and stayed visible.
- The granite corner connects to the wood wall above it.
- 0 console errors.

A first run found a visibility bug (the split hid the enclosed tiles; MAP-13) and a corner cut off before it was built (JOB-13). See the [devlog](../devlog/2026-12-12-entity-m3-walls.md). Snippets: `tools/playtest/place-wall-ring.cs`, `wall-status.cs`.

### M4: Entities that do something
Each entity type needs a consumer. Today every consumer finds objects through a legacy static registry (ENT-15). Port them one at a time, each ending in its own Play-mode check:
- [ ] **ENT-8 / ENT-15**: replace the `EntityProvider` stub with a query service: entities by component type, by tile (`Tile.GetEntityAtLayer` / `Tile.Entities`), and nearest-with-component.
- [ ] Beds: sleep job lookup uses entity `BedComponent` as well as `Bed.Beds`. *Check:* a tired colonist sleeps in an entity bed.
- [ ] Containers: hauling targets `ContainerComponent.Inventory`, and `ResourceManager` counts it. *Check:* resources are hauled into an entity chest and the colony total includes them.
- [ ] Lights: add a Light component (append `EEntityComponent.Light`, plus a factory and an editor inspector) and hook it into lighting like `LightSource` does. Give the torch and lamp the component. *Check:* the torch lights its surroundings at night.
- [ ] Crafting: `CraftingComponent` gets recipes. Materials' `Craftable.craftWithEntities` names entity ids, which ties into MAT-2. *Check:* a colonist smelts ore at a furnace.
- [ ] Doors, farms (`PlantComponent` growth), and the trading post (CAR-1) come last, each with its own check.

### M5: Stats, quality, traits (ENT-8)
- [ ] Wire `StatService` into build time, walk speed, integrity and value.
- [ ] Give `QualityComponent` a source, e.g. the builder's skill when the build finishes.
- [ ] Instantiate `Material.Traits` blueprints onto entities made from a material.

### M6: Lifetime and saving
- [ ] **FLOW-2**: clear `EntityRegistry` and the entity views on quit to menu (the per-tile entity layers go with the map).
- [ ] **PERS-1**: make entities `ISaveable`. Save each entity's definition id, material, location and mutable component state; rebuild from definitions on load.

### M7: Cutover
- [ ] Make the entity path the default, then remove the debug flag.
- [ ] Remove the legacy build path: `BuildJob`, `SetupIndividualBuildButton`, the `objects.txt` build entries, and the `ObjectPrefab` sprite loading, once nothing reads them.
- [ ] **ED-1**: delete `Assets/Editor/JsonEditors/old_JsonEntitiesEditor.cs`. **ENT-9**: rename one of the `ILocation` interfaces.
- [ ] Update `docs/systems/entity.md` and `docs/systems/resources-objects.md` to match.

## Not in this plan
- The full MAT-2 migration (inventories on `Material`) is a separate plan. D1 keeps it from blocking this one.
- Non-building entities (items, colonists as entities).
