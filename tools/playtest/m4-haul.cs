// Entity M4 container check, after m4-place has built the chest: moves the supply chest's Wood into the inventory of the
// colonist nearest the entity chest, then has that colonist empty its inventory through the real code
// (FindValidContainersToEmptyInventory picks the containers, EmptyInventory the nearest).
var world = Snowship.GameManager.Get<Snowship.NResource.IWorldObjectQuery>();
var entityQuery = Snowship.GameManager.Get<Snowship.NEntity.IEntityQuery>();
var wood = Snowship.GameManager.Get<Snowship.NResource.IResourceQuery>().GetResourceByEnum(Snowship.NResource.EResource.Wood);
Snowship.NEntity.ContainerComponent entityChest = null;
foreach (var c in entityQuery.GetBuiltComponents<Snowship.NEntity.ContainerComponent>()) entityChest = c;
if (entityChest == null) return "No built entity chest. Run m4-place and wait for it to be built.";
var supplyChest = System.Linq.Enumerable.First(Snowship.GameManager.Get<Snowship.NResource.IWorldObjectQuery>().GetContainers());
var held = supplyChest.Inventory.ContainsResource(wood);
int amount = held == null ? 0 : held.Amount;
if (amount <= 0) return "The supply chest has no Wood left.";

Snowship.NColonist.Colonist colonist = null; float best = 9999f;
foreach (var c in Snowship.GameManager.Get<Snowship.NColonist.IColonistQuery>().Colonists) {
	// A colonist shut inside walls can't reach it
	if (c.Tile.region != entityChest.Tile.region) continue;
	float d = UnityEngine.Vector2.Distance(c.Tile.PositionGrid, entityChest.Tile.PositionGrid);
	if (d < best) { best = d; colonist = c; }
}
if (colonist == null) return "No colonist can reach the entity chest.";
supplyChest.Inventory.ChangeResourceAmount(wood, -amount, false);
colonist.Inventory.ChangeResourceAmount(wood, amount, false);

var valid = colonist.FindValidContainersToEmptyInventory();
bool hasEntityChest = valid.Contains(entityChest);
colonist.EmptyInventory(valid);
var job = colonist.Jobs.ActiveJob;
return "moved " + amount + " Wood to " + colonist.Name + " @" + colonist.Tile.PositionGrid + "; valid containers=" + valid.Count + " includesEntityChest=" + hasEntityChest
	+ "; job=" + (job == null ? "-" : job.GetType().Name + " at " + job.Tile.PositionGrid) + " entityChest@" + entityChest.Tile.PositionGrid;
