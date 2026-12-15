// Entity M4 crafting setup: a supply chest with 10 Granite, 4 Iron Ore and 10 Coal, then a granite furnace blueprint near
// the first colonist through the real SelectionManager.OnSelectCanceled path.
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
	if (t.Entities.Count > 0) continue;
	float d = UnityEngine.Vector2.Distance(t.PositionGrid, joni.Tile.PositionGrid);
	if (d > 4f && d < bestD) { bestD = d; chestTile = t; }
}
if (chestTile == null) return "No plant-free tile for the supply chest. Restart Play mode for a new map.";
var builder = Snowship.GameManager.Get<Snowship.NEntity.BlueprintBuilder>();
var chestEntity = builder.CreateBlueprint(Snowship.GameManager.Get<Snowship.NEntity.EntityRegistry>(), "wooden_chest", null, chestTile, 0);
builder.CompleteBuild(chestEntity);
var supplyChest = chestEntity.Get<Snowship.NEntity.ContainerComponent>();
supplyChest.Inventory.ChangeResourceAmount(resources.GetResourceByEnum(Snowship.NResource.EResource.Granite), 10, false);
supplyChest.Inventory.ChangeResourceAmount(resources.GetResourceByEnum(Snowship.NResource.EResource.IronOre), 4, false);
supplyChest.Inventory.ChangeResourceAmount(resources.GetResourceByEnum(Snowship.NResource.EResource.Coal), 10, false);
sb.AppendLine("supply chest at " + chestTile.PositionGrid);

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
