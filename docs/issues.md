# Known Issues & Unfinished Work

The single source of truth for bugs, half-built features and tech debt. System docs in
[systems/](systems/) link here by ID; details live **only** here.

- **IDs are stable.** Never renumber. When an item is fixed, move it to [Resolved](#resolved) with the
  date and a devlog link, and do not reuse its ID.
- **Confidence tags:**
  - **[C] Confirmed.** Verified by reading the code, and certain to behave as described.
  - **[S] Suspected.** Needs a runtime check before you build a fix on it.
- **Priority:**
  - **P0:** won't compile or run.
  - **P1:** breaks the core loop (menu → planet → colony → simulation → jobs → pause/quit).
  - **P2:** a feature that was started but not finished.
  - **P3:** tech debt, performance, cleanup.
- Cite files and symbols, not line numbers.

Last full review: 2026-09-28 (see [devlog](devlog/2026-09-28-initial-review.md)).

---

## P0: Build blockers

*(none open. The project compiles on Unity 6000.6.3f1 as of 2026-09-28; see Resolved BUILD-1, BUILD-2, TOOL-1, GIT-1.)*

---

## P1: Core loop broken

### Entity system (in-progress work; see [systems/entity.md](systems/entity.md))
The order to fix these in, and the design decisions they depend on, are in [plans/entity-system.md](plans/entity-system.md).
- **ENT-5 [C] Variations are never applied.**
  - `JsonEntity.Variations` are parsed but `JsonEntityLoader` never applies them.
  - Abstract entities are filtered out of the build menu (`UIActionsPanelPresenter.CreateBuildButtons`) and not expanded into their variations: `wall`, `fence`, `furnace`, `splitting_block`, `plant`.
  - So walls and fences can't be built through the entity path.
- **ENT-6 [C] `entities.json` data is inconsistent:**
  - Ingredient ids mix three formats:
    - legacy `EResource` names (`Wood`, `Snow`, `TreeSeed`, `Blueberry`). Every base-recipe ingredient on a *non-abstract* entity uses these, and all of them exist in `EResource` (checked 2026-09-28).
    - `class/id` paths (`wood/log`, `refined/mudbrick`), only in the `MaterialOptions` cost overrides of the abstract entities
    - materials that don't exist in `materials.json` (`mudbrick`, `brick`, `compacted_snow`, class `refined`)
  - ~~Every `sprite_path` is empty.~~ Fixed 2026-09-28 (M1): each non-abstract entity points at its legacy sheet under `Assets/Resources/Sprites/Objects/<Name>/`.
    - The abstract entities (`wall`, `fence`, `furnace`, `splitting_block`, `plant`) still have empty paths; their sprites live in per-variation sub-folders (M3).
    - Only `anvil`, `basket`, `roof`, `torch`, `wooden_lamp`, `gin` and `splitting_log` use a `-base` sheet. The rest point at a `-bitmask` sheet and show its first sprite until ENT-13.
  - `Assets/StreamingAssets/BaseGame/Entities/house.png` is unused (it can't be loaded through `Resources`). It was left in place.

  What's left is the id scheme; see decision D2 and MAT-1.
- **ENT-12 [C] Placement rules and tile state only partly know about entities.**
  - *Partly fixed 2026-09-29 (M2):*
    - Built entities are added to their tiles through `EntityTileService`, and `Tile.PostChangeObject`/`SetWalkSpeed` fold in their `BuildingComponent` (walkable, blocks light, walk speed).
    - `SelectionConditions.NoBuiltEntity` stops another entity being placed on a built one.
  - Still open:
    - Entity jobs never collide with legacy objects on other layers. A torch blueprint was placed on a legacy chest's tile in testing.
  - Every `EntityBuildJob` uses layer 100, so a floor and an object can't both be blueprinted on one tile. Legacy uses `Definition.Layer + prefab.layer`.
  - Only the anchor tile is checked, not the whole `BuildingComponent.GetFootprint`.
  - Entities have no layer model. In legacy code, floors, objects and roofs share a tile by layer, and roofs aren't objects at all (`Tile.SetRoof`).
  - Entities don't set `buildable`. Making a tile unwalkable still relies on the broken region split (MAP-9), exactly as for legacy walls.
- **ENT-13 [C] Entity rendering can't draw walls, fences or rotated objects.** `RenderingComponent` holds one `sprite_path`. Legacy objects use per-rotation sprites and bitmask (connected) sheets (`ObjectPrefab`, `-bitmask`), and `EntityView` has a rotation TODO.
- **ENT-15 [C] No gameplay system can find entities.** Needs, hauling, crafting, lighting, farming and trade locate objects through legacy static registries (`Bed.Beds`, `Container.containers`, `CraftingObject.craftingObjectInstances`, `LightSource.lightSources`, `Farm.farms`, `TradingPost.tradingPosts`). Those registries are read in `SleepJob`, `ResourceManager`, `Colonist`, `Human`, `MineJob` and `DebugManager`, so a built entity bed, chest or furnace is invisible to all of them. `torch` and `wooden_lamp` have no light component at all (no `EEntityComponent` exists for one). The query side belongs in `EntityProvider` (ENT-8).

### Map generation ([systems/map.md](systems/map.md))
- **MAP-1 [C] Seeds are never applied.** `Snowship.Random.Seed(uint)` is never called anywhere. The planet and colony seeds shown in the UI do nothing, and generation isn't reproducible.
- **MAP-2 [C] The seed is passed as the start hour.** `MapGenContext(map, data, startDecimalHour)` receives `mapData.mapSeed` as the start hour from both `PlanetManager.CreatePlanet` and `MapManager.CreateMap`. `StartDecimalHour` is otherwise unused.
- **MAP-3 [C] `MapGenerator` is registered Transient but keeps per-run state in fields:**
  - the fields: `directionPrecipitations`, `windStrengthMapSum`, `primaryWindDirection`
  - `PlanetManager` and `MapManager` each hold one instance and reuse it.
  - On a second planet preview (Refresh/Randomize) or a second colony, `directionPrecipitations` gets 8 more lists, but indices 0–7 still read the first run's data. `windStrengthMapSum` keeps growing.
  - Fix: reset the fields at the start of `Run`, or move them into `MapGenContext`.
- **MAP-4 [C] Shadow directions are cached once per session.** `MapGenerator.CachedShadowDirectionsAtTime` / `ShadowDirectionsCalculated` are static and computed once, using the first map's `equatorOffset`. Later colonies in the same session reuse them, and calling `.Add` again would throw.
- **MAP-5 [C] Resource veins remove the wrong tile.** `PlaceResourceVeins` picks `frontier.RandomElement()` and then calls `frontier.RemoveAt(0)`, which removes a different tile. Vein shapes and sizes come out wrong.
- **MAP-6 [C] River start points aren't spread out.** `CreateRivers` adds `startTile` instead of `otherStartTile` to `removeTiles`, so nearby start candidates are never removed.
- **MAP-7 [C] `SetBiomes` doesn't stop at the first match.** The last matching range wins, and `SetBiome`/`SetPlant` can run several times per tile, creating and destroying plant GameObjects each time.
- **MAP-8 [C] Object layers are never sorted.** In `Tile.AddObjectInstanceToLayer`, the result of `objectInstances.OrderBy(...)` is thrown away. `PostChangeObject` assumes lowest-to-highest layer order when it picks the final `buildable` value.
- **MAP-9 [C] Regions aren't split when a wall divides one.** `Map.RecalculateRegionsAtTile` (`MapRuntime.Regions.cs`) ends in `// TODO Fix`. Regions go wrong after building walls, which breaks pathing checks, job region filtering and visibility.

### Jobs ([systems/jobs.md](systems/jobs.md))
- **JOB-6 [C] The region filter in `JobManager.AssignJobs` is wrong.**
  - The condition is `region != && !walkable && All(...)`, which lets walkable jobs in unreachable regions through.
  - `SurroundingTiles` can contain nulls, which causes an NRE at map edges.
- **JOB-7 [C] Professions and priorities aren't applied.** `AssignJobs` has TODOs for profession and priority weighting. `ProfessionsComponent` exists but is never consulted.

### State flow & UI ([systems/core.md](systems/core.md), [systems/ui.md](systems/ui.md))
- **FLOW-1 [C] "Exit to Menu" does nothing.** The pause menu requests `EState.MainMenu`, but `PauseMenuState.ValidNextStates` is `{ Simulation }`, so the transition is rejected with a warning.
- **FLOW-2 [C] Leaving a colony tears nothing down.**
  - `QuitToMenuState` has no transition actions.
  - Tiles, humans, jobs, entities, static registries (RES-5) and event subscriptions all survive.
  - Starting a second colony in the same session is therefore undefined.
- **FLOW-3 [S] Escape probably never opens the pause menu.** `UISimulationPresenter.OnEscapePerformed` only opens it when `uiM.OpenViewCount() == 0`. That count includes UISimulation's own children (UIDateTime, UIActionsPanel), so it is always ≥ 2.
- **FLOW-4 [C] `UIGroup.Close()` only closes the first child.**
  - The loop has a `break`, apparently to avoid modifying the collection mid-iteration.
  - Other children, which are parented to the canvas and not their parent, stay alive.
  - Fix: iterate over a copy.
- **FLOW-5 [C] All UI element components share one RectTransform.** `UIElementComponent.rectTransform` is `static`, so every component gets the first instance's RectTransform.
- **FLOW-6 [C] Missing Addressables keys** (checked against `Assets/AddressableAssetsData/AssetGroups`):
  - `UI/UILoadColony`, `UI/UILoadSave`, `UI/Element/UILoadColonyElement` and `UI/Element/UILoadSaveElement` are missing, so the main-menu Load button fails.
  - `ui_icon_job_EntityBuild` is missing too. Before 2026-09-28 every Quick Start logged `InvalidKeyException: No Location found for Key=ui_icon_job_EntityBuild`. `JobRegistry.LoadIcon` now checks that a key exists and logs a warning instead, so missing job icons no longer show up as errors. The entry itself still needs adding in the Editor. FLOW-7's race was not observed.
- **FLOW-7 [S] QuickStart may race resource loading.** `DebugManager.QuickStart` waits only for `TileManager.TilePrefab`, not for `ResourceManager.StartAsync`. That is where `TileType`, `Biome` and `ResourceVein` data are initialised, after an `await`, so `TileType.GetTileTypeByEnum` may return null during planet creation. It was not seen in the June 2026 log, so this is an ordering hazard rather than a known crash.

---

## P2: Half-implemented features

- **ENT-8 [C] The entity pipeline stops at data.**
  - `EntityProvider` is an empty stub.
  - Material trait blueprints (`Material.Traits` / `IItemTraitBlueprint.Create`) are never instantiated onto entities.
  - `StatService` and `IStatProvider` are never queried.
  - `QualityComponent` has no source of quality.
- **MAT-1 [C] Material id scheme is inconsistent.** Materials reference other materials as `class/id` (e.g. `fuels/anthracite` in `CraftableBlueprint`), but `MaterialRegistry` keys by bare id. `CraftableBlueprint.Create` would throw.
- **MAT-2 [C] Two resource models coexist.**
  - Legacy: `Resource`/`EResource`, from `Assets/Resources/Data/resources.txt`.
  - New: `Material`, from `materials.json`.
  - Inventory, jobs, crafting, trade, farms and UI all still use `Resource`.
  - A migration plan and a bridge are needed.
- **ENT-16 [C] Building stats are described twice.** `BuildingComponent` stores `Integrity`, `WalkSpeed` and `Flammability` as plain fields, while `EStat` has `Integrity`, `WalkSpeed` and `Flammability` for `StatService`/material modifiers. The wall's 7 variations only change `integrity`/`flammability` per material, and the wall also has a `MaterialOptions` with 7 per-material cost overrides: the same axis twice. Pick one mechanism (decision D3 in [plans/entity-system.md](plans/entity-system.md)).
- **PERS-1 [C] The new persistence framework has nothing to save or load.**
  - The framework: `PersistenceManager`, `SaveRegistry`, `ISaveable`, `SaveContext`/`LoadContext`.
  - No `ISaveRootProvider` is registered.
  - Only `Map` implements `ISaveable` (`MapSaveable.cs`): `Save` returns an empty DTO, and `Load`/`OnAfterLoad` throw `NotImplementedException`.
  - `LocateOrCreateInstance` needs a parameterless constructor, which `Map` doesn't have.
  - Loaded `Data` arrives as `JObject` and needs converting.
  - Save, Continue and Load are commented out or disabled in the UI (`UIPauseMenuPresenter`, `UIMainMenuPresenter`).
  - The old persistence code is parked in `NonIncludedResources/Snowship_OldPersistenceCode_Temp`.
- **FOG-1 [C] Fog of war isn't wired up.**
  - `ColonistManager.SetInitialRegionVisibility` is never called.
  - `RedrawTiles` is always called with `careAboutColonistVisibility=false`.
  - `Region.SetVisible` exists but has no caller.
- **LIFE-1 [C] Humans ignore their generation data.**
  - The `Life` constructor ignores `LifeData.Gender` and rolls a random gender. The name was picked for a possibly different gender.
  - `HumanData.Skills` is never used.
- **LIFE-2 [C] Humans don't get day/night tinting.** `LifeManager.Life` is never populated, so `OnMapLightingUpdated` does nothing, and `Life.Remove` removes from an empty dictionary.
- **LIFE-3 [C] Death isn't implemented.** When health reaches 0, `IsDead` is set, but `Die()` is never called ("dead state" TODO).
- **LIFE-9 [C] A hungry colonist reserves whole food stacks from a container.**
  - In `CollectFoodJob.OnJobTaken`, each food `ResourceAmount` (the whole stack) is reserved, but the nutrition target only goes down by one unit's nutrition per stack.
  - One colonist can therefore take all 10 Potato from a chest, eat 5, and carry the rest, while the next hungry colonist finds nothing and loops on `CollectFood`. Seen in Play mode 2026-09-29.
  - Fix: reserve only as many units as the target needs.
- **LIFE-4 [C] Only two needs exist.** Only Rest and Food are implemented; the other `ENeed` values are commented out. `NeedUtilities` maps only these two, so adding a need to `colonist-needs.txt` would throw.
- **CAR-1 [S] Caravans and trading are untested since the DI refactor.**
  - Boat caravans are a TODO.
  - Traders rely on `TradingPost` and the legacy inventory.
  - `CaravanManager.SetSelectedCaravan` opens `UITradeMenu`.
- **UNI-1 [C] Placeholder managers.**
  - Universe/Ship/Simulation are placeholders: `ShipManager` and `SimulationManager` are empty, and `UniverseManager` holds only a name.
  - `BuildableManager` is also empty.

---

## P3: Tech debt, performance, cleanup

- **CORE-1 [C] Models use a static service locator.** `GameManager.Get<T>()` is called throughout model code (`Tile`, `Job`, `Life`, `Region`, `Inventory`, ...). It hides dependencies and silently returns `default` if something isn't registered.
- **CORE-2 [S] `RegisterEntryPoint` is used on classes with no entry-point interface.**
  - Affected: `EntityRegistry`, `MaterialRegistry`, `ColonyManager`, `UIManager`, `PlanetManager`, `UniverseManager`, `SimulationManager`, `PersistenceManager`, `ResourceLoader`.
  - It is misleading. `ColonyManager` subscribes to events in its constructor, and `ResourceLoader` does all its work there.
- **CORE-3 [C] Early input subscribers can attach to a discarded instance.**
  - The `InputManager.InputSystemActions` getter lazily creates an instance, and `Initialize()` then replaces it.
  - Anything that subscribes before `Initialize` attaches to the discarded instance.
  - `DisableInputSystem` is never used.
- **CORE-4 [C] Settings bugs.**
  - The resolution parse in `SettingsState` compares `refreshRateRatio.value - refreshRate > 0.01` without taking the absolute value.
  - [S] `SetDefaults()` is never called, so on first launch the zero `Resolution` may be applied.
- **CORE-5 [C] Version strings disagree.** `GameManager.GameVersion` is `(3, "2025.1")`, but the README says "Development Version 2026.1".
- **FLOW-8 [C] Presenters are registered in the root container as well.** `UIServiceInstaller` registers every presenter as a root singleton, but `UIConfig.CreatePresenter` registers the presenter in a child scope. The root registrations are unused, and resolving one at root would fail because its view isn't registered there.
- **FLOW-9 [C] Event subscriptions leak.**
  - `UISimulationPresenter` subscribes a lambda to `OnHumanSelected` and never unsubscribes.
  - `NeedsComponent` and `MoodsComponent` never unsubscribe from `OnTimeChanged`.
  - `CameraManager.OnMapSet` re-subscribes to input on every map.
  - `TimeManager` only unsubscribes on `Simulation → QuitToMenu`.
- **INPUT-1 [C] Legacy `UnityEngine.Input` is still used.** Used in `HumanManager`, `CaravanManager`, `SelectionManager` (`Input.mousePosition`) and `UIMainMenuView`. It works only because `activeInputHandler: 2` (Both) is set in `ProjectSettings/ProjectSettings.asset`. Migrate to `InputSystemActions`.
- **RES-1 [C] Inventory overflow math is wrong.** `Inventory.ChangeResourceAmount` computes overflow against *max* capacity rather than *remaining* capacity, and divides by `resource.weight`/`volume`, which throws for zero.
- **RES-2 [C] `Inventory.ContainsResourceAmount` has its comparison inverted** (`<=`).
- **RES-3 [C] Resource totals are recalculated twice per change.** `ResourceManager.CalculateResourceTotals` runs on every inventory change: once directly, and again through `AnyInventoryChanged`. Each time it walks every inventory.
- **RES-4 [C] The `ObjectInstance` constructor assigns to the wrong variable.** It assigns the "closest tile" to the `tile` *parameter*, not the field.
- **RES-5 [C] Static registries are never cleared.**
  - Examples: `Container.containers`, `Farm.farms`, `ObjectInstance.ObjectInstances`, `Plant.smallPlants`, `LightSource.lightSources`, `Bed.Beds`, `TradingPost.tradingPosts`, `CraftingObject.craftingObjectInstances`, `TileType.tileTypes`, `Biome.biomes`, `ResourceVein`, `NeedPrefab`, `SkillPrefab`, `ProfessionPrefab`, `MoodModifierGroup`.
  - They leak between sessions and block re-initialisation.
- **RES-6 [C] Most game data still uses the legacy text format.** Tiles, biomes, veins, plants, objects, resources, needs, moods, skills and professions are parsed from `Assets/Resources/Data/*.txt` by `PersistenceUtilities.GetKeyValuePairsFromLines`. Candidates for JSON, alongside entities and materials.
- **PERF-1 [C] Pathfinding is slow.**
  - `Path.FindPathToTile` re-sorts a `List` with `OrderBy` every step and uses `List.Find` for its closed set.
  - Its cost function calls `RegionBlockDistance`, a nested search, for every neighbour.
  - Fix: use a priority queue and `HashSet`s, and cache region-block distances.
- **PERF-2 [C] Region code uses `List.Contains` inside loops**, in both region generation/merging and `Map.DetermineVisibleRegionBlocks`. Both are quadratic.
- **PERF-3 [C] Map generation redraws every tile at each step.** `MapGenerator.UpdateProgress` redraws all tiles at every generation step.
- **MAP-10 [C] `TileCanBeShadowed` has a redundant expression:** `!blocksLight || (!blocksLight && HasRoof())`. The second half adds nothing. Check what was intended.
- **MAP-11 [C] Maps can't be generated headless.** The `Tile` constructor instantiates a GameObject. The planet map creates GameObjects for every tile and then destroys them in the `PlanetTile` constructor.
- **MAP-12 [S] Drainage basin naming doesn't match the loop.** `DetermineDrainageBasins` iterates tiles in *ascending* height, yet names the start tile `highestTileInRegion` / `HighestTile`. Either the naming or the sort order is wrong.
- **LIFE-5 [C] A spawn loop in `ColonistManager.SpawnColonists` does nothing.** Its minimum-distance loop measures `currentTile` instead of `tile`.
- **ENT-9 [C] Two unrelated `ILocation` interfaces exist:** `Snowship.NUtilities.ILocation` (anything with a `Name`) and `Snowship.NEntity.ILocation` (a location component marker).
- **JOB-8 [C] `JobDefinition<TJob, TJobParams>` can't be registered.** Its constructor takes `(group, subGroup, name, icon)`, but `JobRegistry.CreateJobDefinition` calls `(group, subGroup, name)`, so any subclass would fail to register. It's latent: nothing uses it yet.
- **ED-1 [C] A superseded entity editor is still around.** `Assets/Editor/JsonEditors/old_JsonEntitiesEditor.cs` has been replaced, but its menu item "Snowship/Entity JSON Editor" still sits next to the new "Entities JSON Editor".

---

## Resolved

Format: `- **ID** — fixed YYYY-MM-DD: summary (devlog link)`.

- **BUILD-1** — fixed 2026-09-28: the Unity 6000.6.3f1 upgrade broke VContainer, UniTask and LitMotion (CS0619 on `GetInstanceID`/`TreeView`). The user updated all three git packages to newer upstream commits ([devlog](devlog/2026-09-28-unity-6.6-compile-fix.md)).
- **BUILD-2** — fixed 2026-09-28: the only project code broken by 6.6 was `Assets/Editor/RecentAssetsWindow.cs`, which used `EditorApplication.hierarchyWindowItemOnGUI` and `EditorUtility.EntityIdToObject(int)`. It now uses `hierarchyWindowItemByEntityIdOnGUI` with an `EntityId` parameter. The Editor reports 0 errors and 0 warnings ([devlog](devlog/2026-09-28-unity-6.6-compile-fix.md)).
- **TOOL-1** — fixed 2026-09-28: `com.unity.pipeline` 0.8.0-exp.1 was installed through the Package Manager, and `unity` is now on PATH. `tools/unity.sh status/recompile/command` connect to the live Editor ([devlog](devlog/2026-09-28-unity-6.6-compile-fix.md)).
- **GIT-1** — fixed 2026-09-28: split the working tree into 6 commits (Unity upgrade; entity components/registry/view; job/selection/build-menu wiring; entity JSON editor inspectors; `entities.json` data; docs & tooling). `materials.json` (MAT-4) was deliberately left uncommitted pending review ([devlog](devlog/2026-09-28-commit-split.md)).
- **MAT-4** — fixed 2026-09-28: the user reverted the uncommitted `materials.json` edit that had replaced every metal's ore ingredient with `fuels/anthracite`. The committed file keeps the ore ingredients (`iron_ore` etc.) and the wood material's id `wood` ([devlog](devlog/2026-09-28-entity-plan.md)). The cause (possibly the JSON editor) wasn't investigated.
- **ENT-1** — fixed 2026-09-28: `Entity.AddComponent` keys components by `component.GetType()`, so components added through an `IComponent` reference (every JSON component) are found by `TryGet<Concrete>()` ([devlog](devlog/2026-09-28-entity-m1.md)).
- **ENT-2** — fixed 2026-09-28: the stray `RegisterEntryPoint<MaterialRegistry>` is gone from `ResourceServiceInstaller`. `BlueprintBuilder` depends on `IMaterialProvider` and reads `.Registry` when a blueprint is created ([devlog](devlog/2026-09-28-entity-m1.md)).
- **ENT-3** — fixed 2026-09-28: entities without `MaterialOptions` get no `MaterialComponent`. With `MaterialOptions`, a null material id resolves to `DefaultMaterialId`, falling back to the first material of `DefaultClassId`. `SelectionManager` passes null (no picker yet) ([devlog](devlog/2026-09-28-entity-m1.md)).
- **ENT-4** — fixed 2026-09-28: `EntityViewManager` is resolved from a build callback, so its GameObject exists (confirmed in Play mode; nothing had created it before). Entities are registered only once fully built. `EntityView` refreshes on `Entity.OnComponentsChanged` and draws blueprints at 50% alpha. It also had a bug where the pivot offset overwrote the tile position; that's fixed too ([devlog](devlog/2026-09-28-entity-m1.md)).
- **ENT-10** — fixed 2026-09-28: `JsonEntityLoader.BuildFromDef` no longer registers the entity; `BlueprintBuilder` calls `EntityRegistry.Add` last. `SelectionManager` creates the blueprint before the job and skips the tile (logging the exception) if it fails ([devlog](devlog/2026-09-28-entity-m1.md)).
- **ENT-14** — fixed 2026-09-28: the entity build menu hides the `Farm` and `Terraform` categories, like the legacy menu ([devlog](devlog/2026-09-28-entity-m1.md)).
- **MAT-3** — fixed 2026-09-28: removed the per-material `Debug.Log` from `MaterialProvider.BuildRegistry` ([devlog](devlog/2026-09-28-entity-m1.md)).
- **JOB-1** — fixed 2026-09-29: `Job.Close()` runs once and calls `JobComponent.OnJobClosed` instead of `AssignJob(null)`, so a closing job no longer closes itself again (throwing in `RemoveJob`) or gets reset to Ready ([devlog](devlog/2026-09-29-entity-m2.md)).
- **JOB-2** — fixed 2026-09-29: `JobComponent.ReturnJob` clears `ActiveJob` before closing a non-returnable job ([devlog](devlog/2026-09-29-entity-m2.md)).
- **JOB-3** — fixed 2026-09-29: `Close()` null-checks `JobPreviewObject` and `Worker`, and `JobManager.RemoveJob` tolerates untracked jobs ([devlog](devlog/2026-09-29-entity-m2.md)).
- **JOB-4** — fixed 2026-09-29: `Close()` unsubscribes the job from `TimeManager.OnTimeChanged` ([devlog](devlog/2026-09-29-entity-m2.md)).
- **JOB-5** — fixed 2026-09-29: `Job.ConsumeRequiredResources` releases the worker's own reservation, then subtracts the cost. Confirmed in Play mode for entity torches and a legacy `BuildJob` torch (a chest's Wood dropped by exactly the cost) ([devlog](devlog/2026-09-29-entity-m2.md)).
- **JOB-9** — found and fixed 2026-09-29: a job waiting in one colonist's backlog (while they collected its resources) still reported `CanBeAssigned()`, so another colonist could take it too. Queued jobs now carry `QueuedWorker` ([devlog](devlog/2026-09-29-entity-m2.md)).
- **JOB-10** — found and fixed 2026-09-29: when the worker was already on the job's tile, `AssignWorker` advanced the job to Started, then `JobComponent.StartJob` (and `HumanArrivedAtJob`) tried again and logged "Must progress from WorkerMoving -> Started" ([devlog](devlog/2026-09-29-entity-m2.md)).
- **JOB-11** — found and fixed 2026-09-29: finishing a `CollectResourcesJob` went through `ReturnJob`, which dropped the parent job from the backlog, and the base `OnJobFinished` subtracted the pickup from the worker as if it were a cost. `CollectResourcesJob`/`TransferResourcesJob` now override `ConsumeRequiredResources`, and a finished helper hands over to the next backlog job ([devlog](devlog/2026-09-29-entity-m2.md)).
- **RES-7** — found and fixed 2026-09-29: `Inventory.TakeReservedResources` subtracted reserved resources from the source inventory a second time (reserving had already removed them), so a container with spare stock lost double ([devlog](devlog/2026-09-29-entity-m2.md)).
- **LIFE-6** — found and fixed 2026-09-29: `SleepJob` threw on `bed.StartSleeping` when there was no free bed, and on the never-assigned `colonist` field when it finished. The exception stopped `Close()`, so after the first night every colonist was stuck on a Finished sleep job ([devlog](devlog/2026-09-29-entity-m2.md)).
- **ENT-7** — fixed 2026-09-29: `EntityBuildJob` pays its cost through `EntityCostBridge`, removes its blueprint when cancelled, and puts the finished entity on its tiles via `EntityTileService`. The missing `ui_icon_job_EntityBuild` icon is tracked under FLOW-6 ([devlog](devlog/2026-09-29-entity-m2.md)).
- **ENT-11** — fixed 2026-09-29: `EntityBuildJob` takes its work time and XP from `StatService` (`EStat.BuildTime`; the legacy `TimeToBuild` values were ported into `entities.json` as `BaseStats`) and hides the base job preview, since `EntityView` draws the blueprint ([devlog](devlog/2026-09-29-entity-m2.md)).
- **LIFE-7** — found and fixed 2026-09-29: `EatJob` used a `colonist` field that was never assigned. `OnJobFinished` threw, and the colonist was stuck on a Finished eat job. It now uses `Worker` ([devlog](devlog/2026-09-29-entity-m2.md)).
- **LIFE-8** — found and fixed 2026-09-29: `CollectFoodJob` took its reservation from the worker's own inventory instead of the container's, and it reserved the container's own `ResourceAmount` objects. Reserving zeroed them, so the food vanished. It now clones the amounts and takes from `container.Inventory` ([devlog](devlog/2026-09-29-entity-m2.md)).
- **JOB-12** — found and fixed 2026-09-29: `CraftingObject` (toggling a resource or fuel, deactivating) and the legacy `RemoveJob` dropped crafting jobs with a bare `JobManager.RemoveJob`, leaving them attached to their worker and ticking. They now call `Cancel()`. `CreateResourceJob.OnJobCancelled` clears `CreateResource.Job`, and it no longer subtracts `RequiredResources` a second time after the base job. **Not tested in Play mode:** nothing exercises crafting yet ([devlog](devlog/2026-09-29-entity-m2.md)).
