// Entity M4 crafting setup: a legacy chest with 10 Granite, 4 Iron Ore and 10 Coal, then a granite furnace blueprint near
// the first colonist through the real SelectionManager.OnSelectCanceled path. Needs *Use Entity System for Buildings*.
// Once the furnace is built, run m4-craft.cs.
var map = Snowship.GameManager.Get<Snowship.NMap.IMapQuery>().Map;
var sel = Snowship.GameManager.Get<Snowship.NSelection.SelectionManager>();
var jr = Snowship.GameManager.Get<Snowship.NJob.JobRegistry>();
var defs = Snowship.GameManager.Get<Snowship.NEntity.JsonEntityRegistry>();
var resources = Snowship.GameManager.Get<Snowship.NResource.IResourceQuery>();
var joni = System.Linq.Enumerable.First(Snowship.GameManager.Get<Snowship.NColonist.IColonistQuery>().Colonists);
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var areaField = typeof(Snowship.NSelection.SelectionManager).GetField("selectionArea", flags);
var release = typeof(Snowship.NSelection.SelectionManager).GetMethod("OnSelectCanceled", flags);
var ctx = new object[] { default(UnityEngine.InputSystem.InputAction.CallbackContext) };
var sb = new System.Text.StringBuilder();

Snowship.NMap.NTile.Tile chestTile = null; float bestD = 9999f;
foreach (var t in map.tiles) {
	if (!t.walkable || !t.buildable || t.plant != null || t.region != joni.Tile.region) continue;
	bool hasObj = false; foreach (var o in t.objectInstances.Values) if (o != null) hasObj = true;
	if (hasObj || t.Entities.Count > 0) continue;
	float d = UnityEngine.Vector2.Distance(t.PositionGrid, joni.Tile.PositionGrid);
	if (d > 4f && d < bestD) { bestD = d; chestTile = t; }
}
if (chestTile == null) return "No plant-free tile for the legacy chest. Restart Play mode for a new map.";
var prefab = Snowship.NResource.ObjectPrefab.GetObjectPrefabByEnum(Snowship.NResource.ObjectPrefab.ObjectEnum.WoodenChest);
var inst = Snowship.NResource.ObjectInstance.CreateObjectInstance(prefab, null, chestTile, 0, true);
chestTile.SetObject(inst);
inst.sr.color = UnityEngine.Color.white;
inst.FinishCreation();
var legacyChest = (Snowship.NResource.Container)inst;
legacyChest.Inventory.ChangeResourceAmount(resources.GetResourceByEnum(Snowship.NResource.EResource.Granite), 10, false);
legacyChest.Inventory.ChangeResourceAmount(resources.GetResourceByEnum(Snowship.NResource.EResource.IronOre), 4, false);
legacyChest.Inventory.ChangeResourceAmount(resources.GetResourceByEnum(Snowship.NResource.EResource.Coal), 10, false);
sb.AppendLine("legacy chest at " + chestTile.PositionGrid);

var def = jr.GetJobDefinition(typeof(Snowship.NJob.EntityBuildJobDefinition));
var p = new Snowship.NJob.EntityBuildJobParams(defs.Get("furnace"));
p.SetMaterial("granite");
sel.SetSelectedJob<Snowship.NJob.EntityBuildJob, Snowship.NJob.EntityBuildJobDefinition>(p);
Snowship.NMap.NTile.Tile best = null; float bd = 9999f;
foreach (var t in map.tiles) {
	if (t.region != joni.Tile.region) continue;
	float d = UnityEngine.Vector2.Distance(t.PositionGrid, joni.Tile.PositionGrid);
	if (d < 3f || d >= bd) continue;
	bool ok = true; foreach (var c in p.SelectionConditions) if (!c(t, def.Layer)) { ok = false; break; }
	if (ok) { best = t; bd = d; }
}
if (best == null) { sel.ClearSelectedJob(); return sb + "furnace: no tile"; }
areaField.SetValue(sel, new System.Collections.Generic.HashSet<Snowship.NMap.NTile.Tile> { best });
release.Invoke(sel, ctx);
sel.ClearSelectedJob();
sb.AppendLine("furnace (granite) at " + best.PositionGrid + " (entities on tile: " + best.Entities.Count + ")");
sb.AppendLine("entities=" + Snowship.GameManager.Get<Snowship.NEntity.EntityRegistry>().Entities.Count + " jobs=" + Snowship.GameManager.Get<Snowship.NJob.JobManager>().Jobs.Count);
return sb.ToString();
