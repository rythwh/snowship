// Spawns a wooden chest holding 60 Wood and 30 Granite (enough for place-wall-ring), a few tiles from the first colonist.
var map = Snowship.GameManager.Get<Snowship.NMap.IMapQuery>().Map;
var joni = System.Linq.Enumerable.First(Snowship.GameManager.Get<Snowship.NColonist.IColonistQuery>().Colonists);
Snowship.NMap.NTile.Tile best = null; float bestD = 9999f;
foreach (var t in map.tiles) {
	if (!t.walkable || !t.buildable || t.plant != null || t.region != joni.Tile.region || t.Entities.Count > 0) continue;
	if (t.Entities.Count > 0) continue;
	float d = UnityEngine.Vector2.Distance(t.PositionGrid, joni.Tile.PositionGrid);
	if (d > 2f && d < bestD) { bestD = d; best = t; }
}
if (best == null) return "No free tile in the colonists' region. Restart Play mode for a new map.";
var builder = Snowship.GameManager.Get<Snowship.NEntity.BlueprintBuilder>();
var chestEntity = builder.CreateBlueprint(Snowship.GameManager.Get<Snowship.NEntity.EntityRegistry>(), "wooden_chest", null, best, 0);
builder.CompleteBuild(chestEntity);
var chest = chestEntity.Get<Snowship.NEntity.ContainerComponent>();
var resources = Snowship.GameManager.Get<Snowship.NResource.IResourceQuery>();
var wood = resources.GetResourceByEnum(Snowship.NResource.EResource.Wood);
var granite = resources.GetResourceByEnum(Snowship.NResource.EResource.Granite);
chest.Inventory.ChangeResourceAmount(wood, 60, false);
chest.Inventory.ChangeResourceAmount(granite, 30, false);
return "chest at " + best.PositionGrid + " wood=" + chest.Inventory.ContainsResource(wood).Amount + " granite=" + chest.Inventory.ContainsResource(granite).Amount;
