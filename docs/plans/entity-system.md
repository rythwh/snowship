# Plan: finish the entity system

Written 2026-09-28. **Status: M1 done (2026-09-28, [devlog](../devlog/2026-09-28-entity-m1.md)); M2 done (2026-09-29, [devlog](../devlog/2026-09-29-entity-m2.md)); M3 done (2026-12-12, [devlog](../devlog/2026-12-12-entity-m3-walls.md)); ENT-5 moves to the plants work in M4. M4 next. Reordered 2026-12-12 (D5, D6): entity saving starts in M4, and the cutover moved up from M7 to M5. M4 in progress: saving, the query service, beds, containers and lights done (2026-12-12, [devlog](../devlog/2026-12-12-entity-m4-consumers-saving.md)); the crafting engine done (2026-12-12, [devlog](../devlog/2026-12-12-entity-m4-crafting.md)) and its panel (2026-12-12, [devlog](../devlog/2026-12-12-entity-m4-crafting-panel.md)); doors, farms and the trading post done (2026-12-12, [devlog](../devlog/2026-12-12-entity-m4-doors-farms-trading.md)). M4 done; M5 (cutover) done (2026-12-15, [devlog](../devlog/2026-12-15-entity-m5-cutover.md)). M6 next. Trade is its own plan, [trade.md](trade.md), after M4.** Tick tasks off and update the milestone status as work lands.
Issue details live in [../issues.md](../issues.md). This plan only orders them and says when each step
counts as done. How the system works today is in [../systems/entity.md](../systems/entity.md).

## Goal
Make the component-based `Entity` path able to replace legacy `ObjectPrefab`/`ObjectInstance` for
buildable objects, one vertical slice at a time. Each milestone ends with something you can see work
in Play mode (Quick Start). Until M5 the entity path sat behind a debug flag, so M1–M4 below mention one;
the replacement itself happened in M5.

## Where it stands
- *After M2:* with the debug flag on, placing an entity creates a translucent blueprint and an `EntityBuildJob`.
  - A colonist reserves the cost, fetches it from a container, works for the entity's `BuildTime`, and the cost is consumed.
  - The entity turns opaque and applies its building flags to its tile.
  - *Remove → Cancel* removes blueprints and releases the reserved resources.
- *After M3:* entities have layers (floor, object, roof) and share tiles with legacy objects by layer.
  - Walls build in any of 7 materials, connect visually (blueprints too), block light and colonists, and split regions.
  - Rotatable objects draw the sprite for their rotation.
  - Right-clicking an item with a material choice (the wall) opens a row of material buttons, as legacy variations do.
- *M4 so far:* colonists sleep in entity beds, haul into and out of entity chests (the colony totals count them), and entity torches and lamps light their surroundings. Every entity can be saved to JSON and loaded back (not yet part of a game save). Stations craft from orders given in their panel. Doors open as colonists pass, farms grow and are harvested and re-sown on their own, and caravans head for an entity trading post.
- *After M5:* entities are the only buildable objects. The legacy objects, their data file, the bridges and the debug flag are gone. *Remove* takes down built entities and gives their cost back, each entity has its own placement rules, and leaving a colony clears its entities.
- Still missing:
  - stats, quality and traits (M6), and entities in the game save (M7)
  - trade from the colony's storage ([trade.md](trade.md))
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
| D4 | How several things share a tile | Legacy uses integer layers: floor, object and roof can coexist, and roofs aren't objects at all (`Tile.SetRoof`). Entities have no layer. | Add a `layer` key to the Building component data (`BuildingComponent.Layer`, default the object layer), and index entities per tile and layer in one place (the `EntityTileIndex` in M3). Keep roofs as `Tile.SetRoof` for now. *(Changed in M5: built roofs are layer-0 entities, and `Tile.HasRoof()` is true for one. `SetRoof` is only the natural mountain roof.)* | M3 |
| D5 | When entities become saveable | **(a)** All at once in a late milestone (the old M6). **(b)** A minimal entity save/load round-trip in M4, then every new component is saveable when it's added. | **(b).** Components hold live references (`Tile`, `Human`, other entities). Retrofitting saves onto ~15 components at once is where hard-to-save designs get found too late. The rest of the game can't save yet (PERS-1), so M4 only builds the entity part, and M7 wires it into the game save. | M4 |
| D6 | How long legacy objects and entities both stay live | **(a)** Cut over at the end (the old M7), after stats and saving. **(b)** Cut over straight after M4, and freeze the legacy side now. | **(b).** While both are live, every gameplay feature needs an interface over both (`IBed` over `Bed` and `BedComponent`), and the two sets of placement rules drift apart (ENT-17). M4 needs those interfaces anyway; stats and quality (now M6) shouldn't. **Freeze rule:** from now on the legacy object side gets bug fixes and the bridge interfaces only, no new features. | M4 (freeze), M5 (cutover) |

**D5 and D6 decided 2026-12-12: the user chose (b) for both.**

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
- [ ] **ENT-5**: decide what's left for variations (the plant types), then apply them in `JsonEntityLoader`: merge each variation's component `data` over the base's by component type, and build under the variation id. *Only `plant` has variations now, and Terraform is hidden from the entity build menu, so this can move to the farms/plants work in M4.* *Farms didn't need it (2026-12-12): each crop is its own definition. Left for the wild plants, which are still legacy `Plant`s.*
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
Each entity type needs a consumer. Today every consumer finds objects through a legacy static registry (ENT-15). Port them one at a time, each ending in its own Play-mode check.

Saving comes first (D5), so each component below is saveable when it's written:
- [x] **Entity save format (PERS-1, entity part only).** *Done 2026-12-12: `EntitySaveService`, `EntitiesSaveData` (versioned). Saved ids map to the new entities on load (the counter isn't moved). Bed occupancy is left out; lights have no on/off yet, so nothing is saved for them.* One DTO per entity: definition id, material, anchor tile position, rotation, built or blueprint, and each component's mutable state (a container's inventory, a bed's occupant, a light's on/off). Static data comes back from the definition on load. Rules:
  - References are stable keys, never object references: a tile by its position, another entity by its saved id.
  - `Entity.Id` comes from `IdProvider<Entity>`, a static per-session counter that never resets. Either save the id and move the counter past the highest loaded id, or give entities a separate saved id.
  - `Human` has no id, so a bed's occupant can't be referenced yet. Leave occupancy out of the save (the colonist goes back to bed after load), or add a human id, which colonists will need for PERS-1 anyway.
  - Component types are saved by name, not by `EEntityComponent` number (ENT-18).
- [x] **Round-trip check.** *Done 2026-12-12 as `tools/playtest/m4-roundtrip.cs`. The world round-trip needs a map, so it stays a snippet (MAP-11); EditMode tests cover the save DTO JSON and the data (TEST-1).* Snapshot every entity to DTOs, despawn them all, rebuild them from the DTOs, and compare tiles, layers, materials and component state. This can be a playtest snippet; it's also the best first EditMode test if TEST-1 is approved. *Check:* a wall ring, a built torch and a blueprint come back identical, with no console errors.
- [x] From here on, each new component (Light, and changes to Bed and Container) gets its saved state and a line in the round-trip check in the same change. *Container saves its contents; Light and Bed have nothing to save yet. Crafting saves its orders, fuels and on/off. The rule stays for doors and farms.*

Consumers:
- [x] **ENT-8 / ENT-15**: replace the `EntityProvider` stub with a query service: entities by component type, by tile (`Tile.GetEntityAtLayer` / `Tile.Entities`), and nearest-with-component. *Done: `IEntityQuery`/`IEntityEvents`. "Nearest" stays with the callers, which sort by region-block distance as before. Gameplay reaches entities through the legacy-side bridge `IWorldObjectQuery` until the cutover.*
- [x] Beds: sleep job lookup uses entity `BedComponent` as well as `Bed.Beds`. *Check:* a tired colonist sleeps in an entity bed.
- [x] Containers: hauling targets `ContainerComponent.Inventory`, and `ResourceManager` counts it. *Check:* resources are hauled into an entity chest and the colony total includes them.
- [x] Lights: add a Light component (append `EEntityComponent.Light`, plus a factory and an editor inspector) and hook it into lighting like `LightSource` does. Give the torch and lamp the component. *Check:* the torch lights its surroundings at night.
- [x] Crafting engine: `CraftingComponent` gets recipes. Materials' `Craftable.craftWithEntities` names entity ids, which ties into MAT-2. *Check:* a colonist smelts ore at a furnace. *Done 2026-12-12. The user chose recipes from `materials.json` (all 22 legacy recipes moved there) over bridging the legacy ones, with `MaterialResourceBridge` mapping materials to legacy Resources. The furnace and splitting block became buildable (per-material sprites). Found on the way: legacy crafting consumes nothing (JOB-14) and no live UI reaches it.*
- [x] Crafting panel (the user chose to build it in M4). *Concept v3 approved 2026-12-12 after two rounds:* top-left like the old crafting panel. Header: station picture, name, On/Off. Left column: (1) Make, each recipe with its name, inputs by name, fuel energy and an Add button; (3) Fuel, tiles with names, click to allow, a number for the burn order. Right column, full height: (2) Orders, top first, reordered by drag and drop; each row has its name, a red "No <input>" tag when it can't be made, Make / Keep / Always with an amount and a one-line explanation ("Make 4 more, then stop", "Keep 10 in the colony", "Never stop"), a settings button (shown greyed until per-order settings exist) and a red remove button at the far right. Clicking a built station opens it. Needs a prefab and an Addressables entry made in the Editor. *Done 2026-12-12:* code and the 4 prefabs (built by `StationPanelPrefabBuilder`); every control was driven through the real presenter in Play mode ([devlog](../devlog/2026-12-12-entity-m4-crafting-panel.md)). *Check:* a player orders iron at a furnace with the mouse alone, and a colonist smelts it.
- [x] Doors, farms (`PlantComponent` growth; fix the placeholder harvests first, ENT-19), and the trading post (CAR-1) come last, each with its own check. *Done 2026-12-12 ([devlog](../devlog/2026-12-12-entity-m4-doors-farms-trading.md)). The user decided (AskUserQuestion):*
  - *Doors open while a colonist passes and let light through while open (placeholder open sprite, ENT-22).*
  - *Free planting: fields cost nothing to place or sow. The design stays open for seeds, the crop as its own seed (`sow_cost`), and crops unlocked by research or purchase (the build menu).*
  - *Automatic re-sow, harvest first: a region's empty fields are sown once none of its fields is ripe.*
  - *The trading post is a marker caravans walk to, with no storage. The rest of the user's trade idea (anything the colony owns can be traded, colonists carry the goods, coins) is [trade.md](trade.md), after M4.*
  - *Checks:* a colonist walks through a door in a wall ring and it opens and closes; two wheat fields grow, are harvested and re-sown; caravans head for an entity trading post.

**Result (2026-12-12): passed.** Doors, farms and the trading post are in their own [devlog](../devlog/2026-12-12-entity-m4-doors-farms-trading.md): a door in a wall ring opened (light through, open sprite) while colonists passed and closed 0.5 s after; two wheat fields were built for free, grew, were grown to full by the snippet, harvested by two colonists (Wheat 6, Straw 9 in all) and re-sown, with sowing held back while a field was ripe; the farm round-trip matched; caravans headed for the entity trading post and their traders gathered round it. Earlier the same day: saving, the query service, beds, containers, lights, the crafting engine and the crafting panel. Crafting is in its own [devlog](../devlog/2026-12-12-entity-m4-crafting.md). The part 1 checks, with Quick Start and the flag on, through the real placement code:
- A wooden chest, bed and torch were hauled and built from a legacy chest (Wood 20 → 11, exactly 3 + 4 + 2).
- *Containers:* a colonist's 11 Wood went into the entity chest through `FindValidContainersToEmptyInventory`/`EmptyInventory`, and the colony totals counted it. A wall and a second torch were then paid for from the entity chest alone (11 → 4).
- *Lights:* the built torch lit 257 tiles and was its own tile's main light. A wall built 2 tiles east of it darkened the tile behind (brightness 1 → 0, 257 → 230 tiles). At 19:00 a tile it lit read about twice as bright as a shadowed one. Not checked by eye in a capture.
- *Beds:* the first runs found that no bed, legacy or entity, was ever occupied (LIFE-10), and that a sleep lasted minutes (LIFE-11). After the fixes, one tired colonist held the entity bed for a full 8-hour sleep and woke Well Rested; the other two slept on the ground.
- *Round-trip:* 23 entities (chest with Wood 7 and Granite 3, bed, torch, a 16-wall ring of wood and granite, 4 torch blueprints with their jobs) were saved, all removed, loaded from the JSON text, and saved again. The second save matched the first apart from ids, and tiles, layers, walkability, light, walk speed, costs, lit-tile counts, container totals and job counts all matched. The ring's inside was still its own 9-tile region.
- The console had only the known `ui_icon_job_EntityBuild` warning.

See the [devlog](../devlog/2026-12-12-entity-m4-consumers-saving.md). Snippets: `tools/playtest/m4-*.cs`.

### M5: Cutover (was M7; moved up by D6)
Needs every M4 consumer, so nothing a player can build today is lost.
- [x] Make the entity path the default, then remove the debug flag.
- [x] Remove the legacy build path: `BuildJob`, `SetupIndividualBuildButton`, the `objects.txt` build entries, and the `ObjectPrefab` sprite loading, once nothing reads them.
- [x] Remove the bridges: `WorldObjectQuery` and the `IBed`/`IContainer`/`ILightSource` interfaces read entities only, and the legacy static registries go (fixes RES-5 for objects). *The interfaces stay: they keep jobs and lighting off the component classes.*
- [x] **ENT-17**: port the legacy per-object placement rules that are still missing, so only one rule set remains.
- [x] **FLOW-2 (entities)**: clear `EntityRegistry` and the entity views on quit to menu (the per-tile entity layers go with the map). Once entities are the default, a second colony in one session would otherwise keep the first one's entities. *The rest of FLOW-2 (map, humans, other jobs) is open.*
- [x] **ED-1**: delete the old entity editor (`old_JsonEntitiesEditor`). **ENT-9**: rename one of the `ILocation` interfaces (the entity one is now `IEntityLocation`).
- [x] Update `docs/systems/entity.md` and `docs/systems/resources-objects.md` to match.
- [x] With legacy objects gone from `Tile`, consider MAP-15 (split what `Tile` does). *Considered: it is a map refactor with nothing in M6 waiting for it, so it stays its own change.*
- [x] Legacy farms go with the cutover (RES-8 goes with them). The starting `WheatSeed` and `CottonSeed` (`ColonistManager`) and the `AppleSeed` from eating (`EatJob`) then have no use: drop them, or keep them for a seed rule if one is chosen later. *Kept. An Apple Seed now plants an Apple Tree.*
- [x] Legacy trade reads the colony's side from legacy `TradingPost` inventories (CAR-1). Removing them leaves nothing to offer until [trade.md](trade.md) T1, so either do T1 first or accept that trade offers nothing in between. *Interim: the colony offers what is in its containers in the traders' region. A trade still can't be completed (CAR-1).*
- Not in the original list, needed so nothing was lost: deconstructing built entities (`RemoveJob`, `RemoveRoofJob`), and *Terraform → Plant*, which had been broken.

**Result (2026-12-15): passed in Play mode through the real placement and job code, not with the mouse.** Every placement rule was checked on real tiles. Colonists built a chest, bed, torch and granite wall, and took down nine kinds of entity; the refunds matched their costs exactly. The save round-trip still matches. Quitting to the menu left 0 entities, views and entity jobs. 0 compile errors or warnings, 34 EditMode tests, and no console errors. What wasn't checked is listed in the [devlog](../devlog/2026-12-15-entity-m5-cutover.md). Snippets: `tools/playtest/m5-*.cs`.

### M6: Stats, quality, traits (ENT-8; was M5)
- [ ] Wire `StatService` into build time, walk speed, integrity and value.
- [ ] Give `QualityComponent` a source, e.g. the builder's skill when the build finishes.
- [ ] Instantiate `Material.Traits` blueprints onto entities made from a material.
- [ ] Quality and traits are mutable state: add them to the entity save and the round-trip check (D5).

### M7: Entities in the game save (PERS-1; was M6)
The entity DTOs exist from M4. This milestone plugs them into the game's save once the rest of PERS-1 (map, colonists, a save root) can save.
- [ ] Make entities `ISaveable` through `PersistenceManager`, using the M4 DTOs.
- [ ] Load order: the map first, then entities (they need their tiles), then anything that references entities.

## Improvements to fold in when they fit
Not milestones of their own. Each one has a natural moment when it's cheap; do it then, in the same change. Details are in [../issues.md](../issues.md).

| Issue | What | When |
|---|---|---|
| ~~ENT-18~~ | ~~Component types (and `EStat`/`EStatOperation`) are integers in the JSON~~ | Done 2026-12-12, before the save format |
| TEST-1 | Only data and pure logic are tested (`Assets/Tests/EditMode/`, started 2026-12-12) | Add tests with each new pure piece; farms put the Farm category back into `EntityDataTests` (ENT-19) |
| FLOW-9 | Event subscriptions leak | Whenever a class with subscriptions is touched; the M4 consumers are the next ones |
| MAP-15 | `Tile` does too much | Any time now: legacy objects are gone (M5). Best before the map can be saved (M7) |

## Not in this plan
- The full MAT-2 migration (inventories on `Material`) is a separate plan. D1 keeps it from blocking this one.
- Non-building entities (items, colonists as entities).
