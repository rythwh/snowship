// Spawns a wooden chest holding Wood, a few tiles from the first colonist. Change the amount below.
var map = Snowship.GameManager.Get<Snowship.NMap.IMapQuery>().Map;
var joni = System.Linq.Enumerable.First(Snowship.GameManager.Get<Snowship.NColonist.IColonistQuery>().Colonists);
Snowship.NMap.NTile.Tile best = null; float bestD = 9999f;
foreach (var t in map.tiles) {
	if (!t.walkable || !t.buildable || t.plant != null || t.region != joni.Tile.region) continue;
	if (t.Entities.Count > 0) continue;
	float d = UnityEngine.Vector2.Distance(t.PositionGrid, joni.Tile.PositionGrid);
	if (d > 3f && d < bestD) { bestD = d; best = t; }
}
if (best == null) return "No plant-free tile in the colonists' region on this map (every build needs one). Restart Play mode for a new map.";
var builder = Snowship.GameManager.Get<Snowship.NEntity.BlueprintBuilder>();
var chestEntity = builder.CreateBlueprint(Snowship.GameManager.Get<Snowship.NEntity.EntityRegistry>(), "wooden_chest", null, best, 0);
builder.CompleteBuild(chestEntity);
var chest = chestEntity.Get<Snowship.NEntity.ContainerComponent>();
var wood = Snowship.GameManager.Get<Snowship.NResource.IResourceQuery>().GetResourceByEnum(Snowship.NResource.EResource.Wood);
chest.Inventory.ChangeResourceAmount(wood, 10, false);
return "chest at " + best.PositionGrid + " containers=" + System.Linq.Enumerable.Count(Snowship.GameManager.Get<Snowship.NResource.IWorldObjectQuery>().GetContainers()) + " wood=" + chest.Inventory.ContainsResource(wood).Amount + " woodTotal=" + wood.GetUnreservedContainerTotalAmount();
