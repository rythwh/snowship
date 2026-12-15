# Resources, Objects, Plants, Inventory (legacy, still load-bearing)

This is the older data model that current gameplay runs on. Most of its registries are **static** lists
loaded from `Assets/Resources/Data/*.txt` (see [data.md](../data.md)).

## Key files
| File | Role |
|---|---|
| `Assets/Code/Resource/ResourceServiceInstaller.cs` | Registers `ResourceProvider`, `ResourceLoader`, `ResourceManager` (and a stray `MaterialRegistry`, ENT-2) |
| `Assets/Code/Resource/ResourceLoader.cs` | Parses `resources.txt` **in its constructor** → `Resource`/`Food`/`Clothing`, crafting recipes, `ResourceGroup`s |
| `Assets/Code/Resource/ResourceProvider.cs` | `IResourceQuery`: `GetResourceByEnum/ByString`, `GetResourcesInClass` |
| `Assets/Code/Resource/EResource.cs` | Enum of every resource (must match `resources.txt`) |
| `Assets/Code/Resource/ResourceManager.cs` | Boot: loads the Object prefab, parses plants and objects, then calls `TileType`/`Biome`/`ResourceVein` init. Also: `CalculateResourceTotals`, plant growth on time ticks, object bitmasking, location names |
| `Assets/Code/Resource/Models/BaseModels/Resource.cs` | Resource data plus world, colonist, container and available totals |
| `Assets/Code/Resource/Models/Objects/ObjectPrefab.cs` | Object definition: layer, size (`multiTilePositions`), rotation, sprites, variations, job type, costs, instance type |
| `Assets/Code/Resource/Models/Objects/ObjectInstance.cs` | Placed object with GameObject. `CreateObjectInstance` switches on `ObjectInstanceType` → `Container`, `TradingPost`, `Bed`, `LightSource`, `CraftingObject`, `Farm` (in `ObjectInstanceTypes/`), each with a static list |
| `Assets/Code/Resource/Models/Objects/ObjectInstanceTypes/CraftingObject.cs` | Per-frame crafting: queues `CreateResourceJob`s according to `CraftableResourceInstance.CreationMethod` (SingleRun / MaintainStock / ContinuousRun) and the fuel priorities |
| `Assets/Code/Resource/Models/Objects/ObjectInstanceTypes/Farm.cs` | Grows crops by brightness, precipitation and temperature; queues `HarvestFarmJob`. Takes twice its stated days (RES-8). Entity farms have their own `EntityFarmService` |
| `Assets/Code/Resource/Models/Plants/Plant.cs`, `Assets/Code/Resource/Models/Plants/PlantPrefab.cs` | Wild plants (trees, bushes, cacti); small plants grow on time ticks |
| `Assets/Code/Resource/WorldObjects/` | The bridge to entities: `IContainer`, `IBed`, `ILightSource` (legacy `Container`/`Bed`/`LightSource` and the entity components both implement them), `IWorldObjectQuery` (`WorldObjectQuery`) and the shared `LightCasting` |
| `Assets/Code/Resource/Systems/Inventory.cs` | Resource amounts + reservations (per `Human`), weight/volume limits, transfer helpers, change events |
| `Assets/Code/Resource/Models/*Amount*.cs` | `ResourceAmount`, `ReservedResources`, `TradeResourceAmount`, `ConfirmedTradeResourceAmount`, `ResourceRange`, `PriorityResourceInstance`, `CraftableResourceInstance` |

## Inventory model
- **`resources`:** what is physically present and unreserved.
- **`ReserveResources(list, human)`:** moves amounts from `resources` into a `ReservedResources` entry for that human.
- **`TakeReservedResources`:** transfers a human's reservations into their own inventory.
- **`ReleaseReservedResources`:** returns them to `resources`.
- **Totals:** every change triggers `ResourceManager.CalculateResourceTotals()`, which drives the job availability checks (`GetUnreservedContainerTotalAmount`).

## Bridge to entities (frozen side, decision D6)
The legacy object side gets bug fixes and these bridges only, no new features, until the cutover (plan M5) removes it.
- **`IWorldObjectQuery`** merges each legacy static list with the matching built entity components: `GetContainers()`/`GetContainersInRegion()` (`Container.containers` + `ContainerComponent`), `GetBeds()` (`Bed.Beds` + `BedComponent`), `GetLightSources()` (`LightSource.lightSources` + `LightComponent`), `GetTradingPostTilesInRegion()` (`TradingPost.tradingPosts` + `TradingPostComponent`, used by `CaravanManager.SpawnCaravan`). It is the only class that does this merge.
- Users: hauling and pickups (`Job.CalculateWorkerResourcePickups`, `EmptyInventoryJob`, `CollectResourcesJob`...), food and clothing (`CollectFoodJob`, `NeedUtilities`, `WearClothesJob`), `SleepJob`, `ResourceManager` totals, `Human.Die`, the debug console, and `LightCasting.RecastLightsNear`. Non-DI code reaches it through `GameManager.Get<IWorldObjectQuery>()`.
- `ResourceManager` also recounts the totals when an entity container is built or taken off the map (`IEntityEvents`).
- Not bridged: crafting objects (entity stations have their own `EntityCraftingService`; nothing live reaches legacy crafting, JOB-14) and farms (`EntityFarmService` runs entity fields; legacy `Farm.farms` runs its own). Trade still reads only legacy trading posts' inventories for the colony's side (CAR-1); the entity post is a marker with no storage.

## Open issues
RES-1 to RES-6, RES-8, MAT-2, CAR-1. Fixed 2026-09-29: JOB-5 (costs are consumed), RES-7 (`TakeReservedResources` double deduction). See [issues.md](../issues.md).
