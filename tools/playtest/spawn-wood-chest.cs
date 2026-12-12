// Spawns a legacy wooden chest holding Wood, a few tiles from the first colonist. Change the amount below.
var map = Snowship.GameManager.Get<Snowship.NMap.IMapQuery>().Map;
var joni = System.Linq.Enumerable.First(Snowship.GameManager.Get<Snowship.NColonist.IColonistQuery>().Colonists);
Snowship.NMap.NTile.Tile best = null; float bestD = 9999f;
foreach (var t in map.tiles) {
	if (!t.walkable || !t.buildable || t.plant != null || t.region != joni.Tile.region) continue;
	bool hasObj = false; foreach (var o in t.objectInstances.Values) if (o != null) hasObj = true;
	if (hasObj) continue;
	float d = UnityEngine.Vector2.Distance(t.PositionGrid, joni.Tile.PositionGrid);
	if (d > 3f && d < bestD) { bestD = d; best = t; }
}
if (best == null) return "No plant-free tile in the colonists' region on this map (every build needs one). Restart Play mode for a new map.";
var prefab = Snowship.NResource.ObjectPrefab.GetObjectPrefabByEnum(Snowship.NResource.ObjectPrefab.ObjectEnum.WoodenChest);
var inst = Snowship.NResource.ObjectInstance.CreateObjectInstance(prefab, null, best, 0, true);
best.SetObject(inst);
inst.sr.color = UnityEngine.Color.white;
inst.FinishCreation();
var chest = (Snowship.NResource.Container)inst;
var wood = Snowship.GameManager.Get<Snowship.NResource.IResourceQuery>().GetResourceByEnum(Snowship.NResource.EResource.Wood);
chest.Inventory.ChangeResourceAmount(wood, 10, false);
return "chest at " + best.PositionGrid + " containers=" + Snowship.NResource.Container.containers.Count + " wood=" + chest.Inventory.ContainsResource(wood).Amount + " woodTotal=" + wood.GetUnreservedContainerTotalAmount();
