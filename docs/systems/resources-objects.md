# Resources, Plants, Inventory (legacy, still load-bearing)

The older data model for resources and wild plants. Most of its registries are **static** lists
loaded from `Assets/Resources/Data/*.txt` (see [data.md](../data.md)). Buildable objects used to live here too;
since 2026-12-15 they are all entities ([entity.md](entity.md)).

## Key files
| File | Role |
|---|---|
| `Assets/Code/Resource/ResourceServiceInstaller.cs` | Registers `ResourceProvider`, `ResourceLoader`, `ResourceManager` (and a stray `MaterialRegistry`, ENT-2) |
| `Assets/Code/Resource/ResourceLoader.cs` | Parses `resources.txt` **in its constructor** → `Resource`/`Food`/`Clothing`, `ResourceGroup`s. Crafting recipes are in `materials.json` ([materials.md](materials.md)) |
| `Assets/Code/Resource/ResourceProvider.cs` | `IResourceQuery`: `GetResourceByEnum/ByString`, `GetResourcesInClass` |
| `Assets/Code/Resource/EResource.cs` | Enum of every resource (must match `resources.txt`) |
| `Assets/Code/Resource/ResourceManager.cs` | `Start()` is synchronous, so everything is loaded before Quick Start runs: parses plants, then calls `TileType`/`Biome`/`ResourceVein` init. Also: `CalculateResourceTotals`, plant growth on time ticks, location names |
| `Assets/Code/Resource/Models/BaseModels/Resource.cs` | Resource data plus world, colonist, container and available totals |
| `Assets/Code/Resource/Models/Plants/Plant.cs`, `Assets/Code/Resource/Models/Plants/PlantPrefab.cs` | Wild plants (trees, bushes, cacti); small plants grow on time ticks |
| `Assets/Code/Resource/WorldObjects/` | How resources, jobs and lighting see built entities: `IContainer`, `IBed`, `ILightSource` (implemented by the components), `IWorldObjectQuery` (`WorldObjectQuery`) and `LightCasting` |
| `Assets/Code/Resource/Systems/Inventory.cs` | Resource amounts + reservations (per `Human`), weight/volume limits, transfer helpers, change events |
| `Assets/Code/Resource/Models/*Amount*.cs` | `ResourceAmount`, `ReservedResources`, `TradeResourceAmount`, `ConfirmedTradeResourceAmount`, `ResourceRange` |

## Inventory model
- **`resources`:** what is physically present and unreserved.
- **`ReserveResources(list, human)`:** moves amounts from `resources` into a `ReservedResources` entry for that human.
- **`TakeReservedResources`:** transfers a human's reservations into their own inventory.
- **`ReleaseReservedResources`:** returns them to `resources`.
- **Totals:** every change triggers `ResourceManager.CalculateResourceTotals()`, which drives the job availability checks (`GetUnreservedContainerTotalAmount`).

## World objects
- **`IWorldObjectQuery`** finds built entities by what they do: `GetContainers()`/`GetContainersInRegion()`, `GetBeds()`, `GetLightSources()`, `GetTradingPostTilesInRegion()`, and `HasObjectOfSubCategory(tile, name)` for chairs and tables. Blueprints never show up.
- Users: hauling and pickups (`Job.CalculateWorkerResourcePickups`, `EmptyInventoryJob`, `CollectResourcesJob`...), food and clothing (`CollectFoodJob`, `NeedUtilities`, `WearClothesJob`), `EatJob`, `SleepJob`, trade (`Caravan`), `ResourceManager` totals, `Human.Die`, the debug console, and `LightCasting.RecastLightsNear`. Non-DI code reaches it through `GameManager.Get<IWorldObjectQuery>()`.
- `ResourceManager` also recounts the totals when a container is built or taken off the map (`IEntityEvents`).
- Trap: a container can be deconstructed while a hauling job points at it. Its `Tile` is then null, so `EmptyInventoryJob` and `TransferResourcesJob` check it.

## Wild plants
- `Plant`/`PlantPrefab` are still legacy. Entity variations (ENT-5) are the planned replacement.
- *Terraform → Plant* (`PlantJob`) grows one from a seed. What can be planted is the `Planting` table in `Assets/Code/Job/Jobs/Terraform/PlantJob.cs`: Tree, Bush, Cactus, Apple Tree, Blueberry Bush. Right-click the menu item to choose; a tile is allowed if its biome has that plant.

## Open issues
RES-1 to RES-3, RES-5, RES-6, MAT-2, CAR-1. Closed with the cutover: RES-4, RES-8. Fixed 2026-09-29: JOB-5 (costs are consumed), RES-7 (`TakeReservedResources` double deduction). See [issues.md](../issues.md).
