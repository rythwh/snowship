# Materials (new JSON resource model)

Meant to replace the legacy `Resource`/`EResource` model ([resources-objects.md](resources-objects.md)).
It loads on boot. **Entity crafting reads its recipes and fuels** (2026-12-12); everything else in gameplay, inventories
included, still uses legacy Resources (MAT-2).

## Key files
| File | Role |
|---|---|
| `Assets/Code/Materials/Json/MaterialProvider.cs` | `IAsyncStartable`; reads `Assets/StreamingAssets/BaseGame/Data/materials.json` and builds `Registry`; `IMaterialProvider.WhenReadyAsync()` |
| `Assets/Code/Materials/Json/JsonMaterialLoader.cs` | `JsonMaterial` → `Material` (stat modifiers + trait blueprints through `ItemTraitFactoryRegistry`) |
| `Assets/Code/Materials/Material.cs` | Id, ClassId, Weight, Volume, Value, `Modifiers` (`StatModifier`), `Traits` (`IItemTraitBlueprint`) |
| `Assets/Code/Materials/MaterialRegistry.cs` | Lookup by id and by class (case-insensitive); `All` in file order |
| `Assets/Code/Materials/MaterialResourceBridge.cs` | Material id → legacy `Resource` (`baked_potato` → `BakedPotato`, plus exceptions such as `leaves` → `Leaf`). The only such mapping, used by crafting (D1) |
| `Assets/Code/Materials/Stats/` | `EStat`, `EStatOperation`, `StatModifier`, `IStatProvider`, `StatService`, `BaseStatsC`/`BaseStatsFactory` |
| `Assets/Code/Materials/Traits/` | `ETrait` (Fuel, Craftable, Food, Clothing); `Definitions/FuelComponent.cs`, `Definitions/CraftableComponent.cs` (factory → blueprint → component) |
| `Assets/Code/Entity/Items/` | `IItemTraitFactory`, `IItemTraitBlueprint`, `ItemTraitFactoryRegistry` |
| `Assets/Code/Materials/MaterialServiceInstaller.cs` | Registers the trait factories, the registry of factories, and `MaterialProvider` |

## Trait pipeline
The JSON `traits[{type: <ETrait name>, data}]` goes through:
1. `IItemTraitFactory.Parse(JsonArgs)`, which returns an `IItemTraitBlueprint` stored on the `Material`
2. later, `blueprint.Create(IObjectResolver)`, which returns an `IComponent` for an entity. Nothing calls this yet (ENT-8).

Only Fuel and Craftable have factories. Food and Clothing traits in JSON would throw `NotImplementedException`.

Trait data:
- **Fuel:** `energyPerUnit`.
- **Craftable:** `materialsToCraft[{id, amount}]`, `craftWithEntities` (comma-separated entity definition ids, e.g. `"brick_former,furnace"`), `energyRequired` (burnt as fuel), `time` (game minutes of work), `output` (units per craft; 0 means 1), `activeCrafting` (false: the station would work unattended; not implemented, ENT-20). `CraftingRecipeBook` reads these for entity stations (see [entity.md](entity.md)).

The 22 recipes and the fuels follow the legacy `resources.txt` (moved 2026-12-12). A fractional legacy input of 1/n became 1 in, n out (`Log:0.25` → 1 log makes 4 wood). Two values differ from legacy on purpose: metals make 2 per ore (materials.json already said so; legacy made 1), and `wood` was corrected to the legacy fuel energy 12 and weight (it had 5 and 0).
Every material a recipe uses must map to an `EResource` until MAT-2; `EntityDataTests` checks it.

## Adding a trait
1. Append to `ETrait`.
2. Write a factory, a blueprint and a component in `Traits/Definitions/`.
3. Register the factory in `MaterialServiceInstaller` with `.AsImplementedInterfaces()`.
4. Update `Assets/Editor/JsonEditors/Editors/MaterialsEditor/JsonMaterialsEditor.cs`.

## Open issues
MAT-1, MAT-2, MAT-3, MAT-4, ENT-2, ENT-8. See [issues.md](../issues.md).
