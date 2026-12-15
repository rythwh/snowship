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
  - Since D3 (2026-12-12), per-material differences use `MaterialOptions` plus material modifiers, so only `plant` still has real variations (tree, bush, cactus, apple tree, blueberry bush). The wall, fence, furnace and splitting-block variations were removed.
  - `plant` is still abstract, so the build menu leaves it out; it also has an empty `sprite_path`. (`furnace` and `splitting_block` became buildable with crafting, `fence` with the cutover.)
  - Entity farms (2026-12-12) didn't need variations: each crop is its own definition. What's left is the wild plants (trees, bushes, cacti), which are still legacy `Plant`s; this goes with porting them. Until then, what *Terraform → Plant* offers is a small table in code (`Planting` in `Assets/Code/Job/Jobs/Terraform/PlantJob.cs`).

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

### Jobs ([systems/jobs.md](systems/jobs.md))
- **JOB-6 [C] The region filter in `JobManager.AssignJobs` is wrong.**
  - The condition is `region != && !walkable && All(...)`, which lets walkable jobs in unreachable regions through.
  - `SurroundingTiles` can contain nulls, which causes an NRE at map edges.
- **JOB-7 [C] Professions and priorities aren't applied.** `AssignJobs` has TODOs for profession and priority weighting. `ProfessionsComponent` exists but is never consulted. Stand-in since 2026-12-12: `EntityFarmService` queues sow jobs in a region only once none of its fields is ripe, so harvesting comes first (the user's rule); with priorities this can become a lower sow priority.

### State flow & UI ([systems/core.md](systems/core.md), [systems/ui.md](systems/ui.md))
- **FLOW-1 [C] "Exit to Menu" does nothing.** The pause menu requests `EState.MainMenu`, but `PauseMenuState.ValidNextStates` is `{ Simulation }`, so the transition is rejected with a warning.
- **FLOW-2 [C] Leaving a colony tears nothing down.**
  - `QuitToMenuState` has no transition actions.
  - Entities, their views and their jobs are cleared since 2026-12-15 (`EntityTeardownService`, on `EState.QuitToMenu`).
  - Tiles, humans, other jobs, static registries (RES-5) and event subscriptions all survive.
  - Starting a second colony in the same session is therefore undefined.
- **FLOW-3 [S] Escape probably never opens the pause menu.** `UISimulationPresenter.OnEscapePerformed` only opens it when `uiM.OpenViewCount() == 0`. That count includes UISimulation's own children (UIDateTime, UIActionsPanel), so it is always ≥ 2.
- **FLOW-4 [C] `UIGroup.Close()` only closes the first child.**
  - The loop has a `break`, apparently to avoid modifying the collection mid-iteration.
  - Other children, which are parented to the canvas and not their parent, stay alive.
  - Fix: iterate over a copy.
- **FLOW-6 [C] Missing Addressables keys** (checked against `Assets/AddressableAssetsData/AssetGroups`):
  - `UI/UILoadColony`, `UI/UILoadSave`, `UI/Element/UILoadColonyElement` and `UI/Element/UILoadSaveElement` are missing, so the main-menu Load button fails.
  - `ui_icon_job_EntityBuild` was missing too. Before 2026-09-28 every Quick Start logged `InvalidKeyException: No Location found for Key=ui_icon_job_EntityBuild`. `JobRegistry.LoadIcon` now checks that a key exists and logs a warning instead, so missing job icons no longer show up as errors. Since 2026-12-12 `EntityBuild` uses the `Build` icon through `[RegisterJob(..., IconName = "Build")]`, so Quick Start logs no warning.
- **FLOW-10 [C] Opening the same UI view twice at once throws.** `UIConfig.GetViewPrefab` checks `UIManager.CachedComponents`, awaits the Addressables load, then calls `CachedComponents.Add`. A second open started during the await fails with "An item with the same key has already been added". Seen once on Quick Start (2026-12-12): `UISimulationPresenter.OnHumanSelected` opened `UIHumanInfoPanel` twice.

---

## P2: Half-implemented features

- **ENT-8 [C] The entity pipeline stops at data.**
  - ~~`EntityProvider` is an empty stub.~~ Done 2026-12-12: `IEntityQuery`/`IEntityEvents` (built entities, by component, built/unbuilt events).
  - Material trait blueprints (`Material.Traits` / `IItemTraitBlueprint.Create`) are never instantiated onto entities.
  - `StatService` is only queried for `BuildTime` (by `EntityBuildJob`); integrity, walk speed and value aren't read (M6).
  - `QualityComponent` has no source of quality.
- **MAT-1 [C] Material id scheme is inconsistent.** Materials reference other materials as `class/id` (e.g. `fuels/anthracite` in `CraftableBlueprint`), but `MaterialRegistry` keys by bare id. `CraftableBlueprint.Create` would throw.
- **MAT-2 [C] Two resource models coexist.**
  - Legacy: `Resource`/`EResource`, from `Assets/Resources/Data/resources.txt`.
  - New: `Material`, from `materials.json`.
  - Inventory, jobs, crafting, trade, farms and UI all still use `Resource`.
  - Two bridges hold every conversion so far (decision D1): `EntityCostBridge` (entity costs, whose ids are `EResource` names) and `MaterialResourceBridge` (material id → `Resource`, for crafting recipes, outputs and fuels; 2026-12-12).
  - A migration plan and a bridge are needed.
- **JOB-13 [C] A job cut off by new walls is never done.** When walls seal off a tile, a job or blueprint on it sits in its own region that no colonist can reach, so it is never done (with JOB-6, a colonist may still try for it and fail to find a path). Seen 2026-12-12: a wall-ring corner whose outer neighbours were stone was sealed by the two walls beside it. Placement could refuse it, or the player could be shown it. The same happens to colonists: a ring of walls built around a colonist shuts it in (seen 2026-12-12 with `place-wall-ring.cs`; the colonist can then reach no container or bed).
- **JOB-15 [C] Colonists never empty their inventory on their own.** Only the Inventory tab's button calls `Colonist.EmptyInventory`. What a colonist is left holding (crafted output, leftovers) stays with it: it counts in the colony totals, but only that colonist's own jobs can use it. Seen 2026-12-12: after four furnace crafts the crafter carried all 8 Iron. Legacy behaved the same since the DI refactor (the old automatic emptying is commented out in `Colonist.cs`). *Fix idea:* an idle colonist with a non-empty inventory takes an `EmptyInventoryJob` to the nearest container in its region.
- **PERS-1 [C] The new persistence framework has nothing to save or load.**
  - The framework: `PersistenceManager`, `SaveRegistry`, `ISaveable`, `SaveContext`/`LoadContext`.
  - No `ISaveRootProvider` is registered.
  - Only `Map` implements `ISaveable` (`MapSaveable.cs`): `Save` returns an empty DTO, and `Load`/`OnAfterLoad` throw `NotImplementedException`.
  - `LocateOrCreateInstance` needs a parameterless constructor, which `Map` doesn't have.
  - Loaded `Data` arrives as `JObject` and needs converting.
  - Save, Continue and Load are commented out or disabled in the UI (`UIPauseMenuPresenter`, `UIMainMenuPresenter`).
  - The old persistence code is parked in `NonIncludedResources/Snowship_OldPersistenceCode_Temp`.
  - Entities start saving in entity-system M4 (decision D5), without the rest of the game: a DTO per entity and a round-trip check. *Done 2026-12-12:* `EntitySaveService` and `tools/playtest/m4-roundtrip.cs`; saved ids map to new entities on load. Plugging it into the game save is plan M7. Ids are a trap there: `Entity.Id` is a static per-session counter (`IdProvider<Entity>`), and `Human` has no id at all.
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
- **LIFE-12 [C] Colonists never go to a chair to eat.** `EatJob` runs on the tile the colonist is standing on. It only checks whether that tile and its neighbours happen to have a chair and a table (`IWorldObjectQuery.HasObjectOfSubCategory`) to pick the mood (Full, AteWithoutATable, AteOnTheFloor), so furniture rarely matters. The old chair search was never called and went with the cutover. Fix: pick the nearest free chair in `OnJobTaken`, before `base.OnJobTaken()` (the LIFE-10 trap).
- **LIFE-13 [C] Colonists who get tired together all choose the same bed.** `SleepJob` picks the best free bed when the job is taken, but a bed is only occupied on arrival. The first to arrive gets it and the rest sleep on the ground on the same tile. Seen 2026-12-15 with three colonists and one bed; with more beds they would still all go to the best one. Fix: reserve the bed when it is chosen.
- **LIFE-4 [C] Only two needs exist.** Only Rest and Food are implemented; the other `ENeed` values are commented out. `NeedUtilities` maps only these two, so adding a need to `colonist-needs.txt` would throw.
- **CAR-1 [S] Caravans and trading are untested since the DI refactor.** To be redesigned in [plans/trade.md](plans/trade.md) after entity M4.
  - Boat caravans are a TODO.
  - Since 2026-12-15 (the cutover removed legacy trading posts) the colony offers what is in its containers in the traders' region, and the trader collects from those (`Trader.containersToCollectFrom`). An interim port, never run.
  - A trade can't be agreed, from reading the code: `TradeResourceAmount.SetTradeAmount` never stores the amount.
  - The trader's pickup would leave the reservation behind, also from reading: `TakeReservedResourcesWithoutTransfer` never removes it.
  - `CaravanManager.SetSelectedCaravan` opens `UITradeMenu`.
  - Checked 2026-12-12: caravans spawn and their traders walk to an entity trading post and wander there with no errors (after CAR-2). The trade menu and a full trade were not tried.
- **CAR-3 [C] Caravans can spawn where they can't reach the colony.** `CaravanManager.SpawnCaravan` picks any walkable map-edge tile, and the target (trading post or random tile) comes from that tile's region. Seen 2026-12-12: a caravan spawned in a 32-tile pocket at the map edge, so its trader never came near the colony or its trading post. Fix: pick spawn tiles in the colony's region (or a trading post's).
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
  - *When:* fix a class's pairs whenever it's touched, not in one sweep (plan: "Improvements to fold in"). A small helper that records each subscription and removes them all in `Dispose`/`OnClose` would make a missing `-=` hard to write.
- **INPUT-1 [C] Legacy `UnityEngine.Input` is still used.** Used in `HumanManager`, `CaravanManager`, `SelectionManager` (`Input.mousePosition`) and `UIMainMenuView`. It works only because `activeInputHandler: 2` (Both) is set in `ProjectSettings/ProjectSettings.asset`. Migrate to `InputSystemActions`.
- **RES-1 [C] Inventory overflow math is wrong.** `Inventory.ChangeResourceAmount` computes overflow against *max* capacity rather than *remaining* capacity, and divides by `resource.weight`/`volume`, which throws for zero.
- **RES-2 [C] `Inventory.ContainsResourceAmount` has its comparison inverted** (`<=`).
- **RES-3 [C] Resource totals are recalculated twice per change.** `ResourceManager.CalculateResourceTotals` runs on every inventory change: once directly, and again through `AnyInventoryChanged`. Each time it walks every inventory.
- **RES-5 [C] Static registries are never cleared.**
  - The object registries went with the cutover (2026-12-15). Left: `Plant.smallPlants`, `TileType.tileTypes`, `Biome.biomes`, `ResourceVein`, `NeedPrefab`, `SkillPrefab`, `ProfessionPrefab`, `MoodModifierGroup`.
  - They leak between sessions and block re-initialisation.
- **RES-6 [C] Most game data still uses the legacy text format.** Tiles, biomes, veins, plants, resources, needs, moods, skills and professions are parsed from `Assets/Resources/Data/*.txt` by `PersistenceUtilities.GetKeyValuePairsFromLines`. Candidates for JSON, alongside entities and materials.
- **PERF-1 [C] Pathfinding is slow.**
  - `Path.FindPathToTile` re-sorts a `List` with `OrderBy` every step and uses `List.Find` for its closed set.
  - Its cost function calls `RegionBlockDistance`, a nested search, for every neighbour.
  - Fix: use a priority queue and `HashSet`s, and cache region-block distances.
- **PERF-2 [C] Region code uses `List.Contains` inside loops**, in both region generation/merging and `Map.DetermineVisibleRegionBlocks`. Both are quadratic.
- **PERF-3 [C] Map generation redraws every tile at each step.** `MapGenerator.UpdateProgress` redraws all tiles at every generation step.
- **MAP-10 [C] `TileCanBeShadowed` has a redundant expression:** `!blocksLight || (!blocksLight && HasRoof())`. The second half adds nothing. Check what was intended.
- **MAP-11 [C] Maps can't be generated headless.** The `Tile` constructor instantiates a GameObject. The planet map creates GameObjects for every tile and then destroys them in the `PlanetTile` constructor.
- **MAP-12 [S] Drainage basin naming doesn't match the loop.** `DetermineDrainageBasins` iterates tiles in *ascending* height, yet names the start tile `highestTileInRegion` / `HighestTile`. Either the naming or the sort order is wrong.
- **MAP-13 [C] `Region.Visible` is never set.** `ColonistManager.SetInitialRegionVisibility` is never called, so the flag is false on every region, while each tile keeps its own `visible`. Region code reads tile visibility instead (`Map.MergeRegionsAtTile`). Either call it after map creation or drop the flag.
- **MAP-14 [S] Region blocks aren't updated when walkability changes.** `Path.RegionBlockDistance` compares `regionBlock.tileType.walkable` and `tiles[0].region` of the start and end blocks. After a wall is built on a block's first tile, that region is null, so the path cost may become infinite near walls. Check whether paths near walls are slower or worse.
- **LIFE-5 [C] A spawn loop in `ColonistManager.SpawnColonists` does nothing.** Its minimum-distance loop measures `currentTile` instead of `tile`.
- **MAP-15 [C] `Tile` does too much.** One class holds terrain, plants, natural roofs, entities by layer, the flags derived from them (`walkable`, `buildable`, `blocksLight`, walk speed, recomputed in `PostChangeObject`), lighting, region updates, visibility and its own `SpriteRenderer`. Every new thing that affects a tile has to remember to call `PostChangeObject`, and the class can't be tested without a GameObject (MAP-11). *When:* any time now; legacy objects stopped feeding into it with the cutover (2026-12-15), which left this as its own change. Likely shape: tile data apart from the tile's view, and the derived flags computed in one place from what's on the tile.
- **TEST-1 [C] Automated tests cover only data and pure logic.** Started 2026-12-12 (the user approved the test `.asmdef`): `Assets/Tests/EditMode/` (`Snowship.Tests.EditMode`) has `EntityDataTests`, which load the real `entities.json`, `materials.json` and `resources.txt` without a map or the DI container. It checks every buildable definition (builds, every material's cost resolves through `EntityCostBridge`, sprites load; the optional M1 validator), material stats and cost overrides, the wall material order, lights, container limits, enum names (ENT-18), the save DTO JSON, and since 2026-12-15 placement rules, sprites centred on their footprint, the chair and table sub-categories and the planting seeds. `CraftingTests` (2026-12-12) cover the crafting planner, orders, the station's saved state and the material → resource mapping, and `EntityDataTests` checks that every recipe is made at a buildable station from legacy resources. Still Play-mode only (`tools/playtest/`): the world round-trip (needs a map, MAP-11), anything with `Inventory` changes (`Inventory.ChangeResourceAmount` calls `GameManager.Get<ResourceManager>()`, null outside Play mode), jobs, regions and lighting. *Next:* add tests with each new pure piece; the world round-trip becomes testable after MAP-11/MAP-15.
- **ENT-20 [C] Unattended crafting isn't implemented.** The metals' `Craftable` traits say `activeCrafting: false`, meaning the station should work once loaded while the colonist leaves. Every entity craft is worked for its whole `time` instead (as legacy did). Needs a design: where the output waits (the station has no inventory) and whether the fuel burns over time.
- **ENT-21 [C] Stations don't show they are working.** The removed legacy crafting objects swapped to their `-active` sprite sheet while in use (`Furnace/<Material>/<material>-furnace-active`, `Splitting Block/.../-active`, ...). Entity stations always show their base sprite; `RenderingComponent` has no active state.
- **ENT-22 [C] The open door sprite is a placeholder.** `Sprites/Objects/Wooden Door/wooden-door-open-bitmask.png` (2026-12-12) is a quick 2-frame drawing (a thin edge-on panel for each rotation), made so the open state shows. It needs real art matching the closed sheet's frames.
- **JOB-8 [C] `JobDefinition<TJob, TJobParams>` can't be registered.** Its constructor takes `(group, subGroup, name, icon)`, but `JobRegistry.CreateJobDefinition` calls `(group, subGroup, name)`, so any subclass would fail to register. It's latent: nothing uses it yet.
- **DATA-1 [C] The Addressable `Prefabs/Game/Object` is unused.** It was the legacy objects' prefab; nothing loads it since the cutover (2026-12-15). Remove the entry and the prefab in the Editor.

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
- **MAP-8** — fixed 2026-12-12: `Tile.PostChangeObject` iterates objects in layer order, so the highest layer decides `buildable`. The thrown-away `OrderBy` in `AddObjectInstanceToLayer` is gone [devlog](devlog/2026-12-12-entity-m3-walls.md).
- **MAP-9** — fixed 2026-12-12: `PostChangeObject` updates regions only when the tile's walkability actually changes, in either direction, through `Map.UpdateRegionsAtTile`. A tile that becomes unwalkable leaves its region, and each cut-off part gets a new region (the flood fills grow from every side in turn, so the cost is proportional to the smaller side). A tile that becomes walkable merges its neighbours' regions and reveals hidden ones. `Tile.RedetermineRegion` (mining) uses the same code, which also fixes mining into a hidden cave (the cave region was never merged). Lighting is recalculated when `blocksLight` changes either way (removing a wall used to leave its shadow). Confirmed in Play mode: a 5x5 wall ring made its 3x3 inside a 9-tile region [devlog](devlog/2026-12-12-entity-m3-walls.md).
- **ENT-6** — fixed 2026-12-12: every `MaterialOptions` cost override uses legacy `EResource` names (decision D2) with the `objects.txt` amounts, e.g. a wood wall costs `Wood:5`. `mudbrick`, `brick` and `compacted_snow` were added to `materials.json` (class `refined`). The wall and fence point at their per-material sheets [devlog](devlog/2026-12-12-entity-m3-walls.md).
- **ENT-12** — fixed 2026-12-12: `BuildingComponent` has a `layer` (legacy numbering: 0 roof, 1 floor, 2 object) and `buildable`. `Tile` holds one entity per layer, blueprints included, written only by `EntityTileService` (which `LocationService` calls on every move or despawn). Only built entities change walkable, buildable, light and walk speed. `EntityBuildJobParams` checks the whole footprint on the entity's own layer, `EntityBuildJob.Layer` is that layer, and `SelectionManager` now passes the params to `GetSelectionArea` (their conditions were never run before). Rules still missing are under ENT-17 [devlog](devlog/2026-12-12-entity-m3-walls.md).
- **ENT-13** — fixed 2026-12-12: `RenderingComponent` has a `sprite_mode` (`single`, `rotations`, `connected`) and per-material `material_sprite_paths`. Connected entities use the legacy bitmask rule (same definition and layer, diagonals only with both orthogonals) through `Map.bitmaskMap`, blueprints included, and `EntityViewManager` redraws the neighbours when the tile index changes. Rotations pick the sheet's sprite and wrap at its length, as legacy does [devlog](devlog/2026-12-12-entity-m3-walls.md).
- **ENT-16** — fixed 2026-12-12 (decision D3): `integrity` and `flammability` moved out of the Building data into `BaseStats` (`Integrity`, `Flammability`), so material modifiers apply through `StatService`. The legacy wall values became modifiers: wood +1 flammability; mudbrick x0.7, brick x2.5, granite x4 (was x2), basalt x3, sandstone x2 and compacted snow x0.5 integrity; brick x2 and compacted snow x4 build time; compacted snow +1 flammability (as in legacy, though probably a data slip). Material modifiers apply to everything made of the material, e.g. a granite furnace now has 4x integrity [devlog](devlog/2026-12-12-entity-m3-walls.md).
- **ENT-18** — fixed 2026-12-12: the `type` of entity components, material traits (`ETrait`) and stat modifiers (`EStat`, `EStatOperation`) are read and written by name (`StringEnumConverter` on the DTO properties), and `entities.json`/`materials.json` were rewritten with names. Old integers still load. Rule now: never rename these enum values [devlog](devlog/2026-12-12-entity-m4-consumers-saving.md).
- **LIFE-10** — found and fixed 2026-12-12: `SleepJob` never occupied a bed. It chose the bed after `base.OnJobTaken()`, which had already run the job through to Started on the colonist's own tile, so `StartSleeping` was never called and every tired colonist shared one bed. It also picked the *farthest* of equally comfortable beds (`ThenByDescending` distance), and a colonist giving up its sleep could free a bed someone else was in. Legacy beds behaved the same. Confirmed in Play mode: one colonist holds the entity bed, the rest sleep on the ground [devlog](devlog/2026-12-12-entity-m4-consumers-saving.md).
- **LIFE-11** — found and fixed 2026-12-12: a sleep lasted only the definition's default work time (a few game minutes), because `SleepJob` computed `sleepTime` (8 game hours less the bed's comfort) but never set it as the work time. Colonists slept many times a night and Rest stayed near 50. Now a sleep lasts about 470 one-minute ticks and Rest drains over it [devlog](devlog/2026-12-12-entity-m4-consumers-saving.md).
- **FLOW-5** — fixed 2026-12-12: `UIElementComponent.rectTransform` was `static`, so every element component (each action-group button in `UIActionsPanel`, for one) resized the first instance's RectTransform. It is now cached per instance ([devlog](devlog/2026-12-12-entity-m4-crafting-panel.md)).
- **MAP-16** — found and fixed 2026-12-12: lights never moved their shadows when something that blocks light was built or removed next to them. The legacy re-cast in the `ObjectInstance` constructor ran before the object was set on its anchor tile (so a 1x1 wall never cast a shadow; only the extra tiles of a multi-tile object were already set), and nothing re-cast on removal. `Tile.PostChangeObject` now recasts every light in range when `blocksLight` changes, for legacy objects and entities alike. Confirmed with an entity wall 2 tiles from an entity torch: the tile behind went from lit to dark. The legacy-wall case wasn't run in Play mode [devlog](devlog/2026-12-12-entity-m4-consumers-saving.md).
- **ENT-15** — fixed 2026-12-12: every entity type the legacy objects had now has a consumer. Doors open while someone passes (`EntityDoorService`), farms grow, are harvested and re-sown (`EntityFarmService`, `EntitySowJob`, `EntityHarvestJob`), and caravans head for an entity trading post through `IWorldObjectQuery.GetTradingPostTilesInRegion`. Beds, containers, lights and crafting were done earlier the same day. Trade itself moves to [plans/trade.md](plans/trade.md) ([devlog](devlog/2026-12-12-entity-m4-doors-farms-trading.md)).
- **ENT-19** — fixed 2026-12-12: the farms in `entities.json` harvest the legacy ranges (cotton `Cotton` 4–8; potato `Potato` 2–3; wheat `Wheat` 2–6 and `Straw` 4–6, max inclusive) with the legacy growth days. `PlantFactory` reads `harvest[{id, min, max}]` and logs unknown resources instead of throwing. Planting is free (`sow_cost` and the base recipe are empty; the user's choice), and the Farm category is in the entity build menu ([devlog](devlog/2026-12-12-entity-m4-doors-farms-trading.md)).
- **CAR-2** — found and fixed 2026-12-12: `Trader.caravan` was never set, so every trader threw a `NullReferenceException` in `Trader.Update` each frame once it stopped walking (`caravan.targetTile`; 3385 in a few seconds). `Caravan.SpawnTrader` sets it ([devlog](devlog/2026-12-12-entity-m4-doors-farms-trading.md)).
- **ENT-17** — fixed 2026-12-15: each entity states its own placement rules in its `Building` data: `placement` (`OnWater`, `NoRoof`, `NearSupport`, `NoFarm`, `NoObjects`), `floor_under` and `drag_outline`. `EntityBuildJobParams` checks them over the whole footprint on top of the base rules. Docks go on water, floors can go under fences, walls and fences drag as an outline, and a built roof counts for `Tile.HasRoof()` and needs something to hold it within 5 tiles. `gin` rotates: views and previews are centred on the footprint ([devlog](devlog/2026-12-15-entity-m5-cutover.md)).
- **ENT-9** — fixed 2026-12-15: the entity location marker is now `IEntityLocation` ([devlog](devlog/2026-12-15-entity-m5-cutover.md)).
- **ED-1** — fixed 2026-12-15: the old entity editor and its menu item were deleted ([devlog](devlog/2026-12-15-entity-m5-cutover.md)).
- **RES-4** — closed 2026-12-15: `ObjectInstance` was removed in the cutover ([devlog](devlog/2026-12-15-entity-m5-cutover.md)).
- **RES-8** — closed 2026-12-15: legacy farms were removed in the cutover. Entity farms grow at the stated rate with the harvest maximum included ([devlog](devlog/2026-12-15-entity-m5-cutover.md)).
- **JOB-14** — closed 2026-12-15: legacy crafting (`CraftingObject`, `CreateResourceJob`) was removed in the cutover ([devlog](devlog/2026-12-15-entity-m5-cutover.md)).
- **JOB-16** — found and fixed 2026-12-15: *Terraform → Plant* threw on every tile, because `SelectionManager` creates jobs with a `(Tile)` constructor and `PlantJob` had none. It now takes `PlantJobParams` with a row of plantings, checks the biome and uses one seed ([devlog](devlog/2026-12-15-entity-m5-cutover.md)).
- **FLOW-7** — fixed 2026-12-15: `ResourceManager` loads its data in a synchronous `Start()`, so it is all there before Quick Start can create a planet ([devlog](devlog/2026-12-15-entity-m5-cutover.md)).
