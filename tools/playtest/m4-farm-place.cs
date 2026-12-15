// Entity M4 farm setup: two wheat field blueprints side by side near the first colonist, through the real
// SelectionManager.OnSelectCanceled path (planting is free, so no materials are needed). Needs *Use Entity System for
// Buildings*. Once they are built, run m4-farm.cs.
var map = Snowship.GameManager.Get<Snowship.NMap.IMapQuery>().Map;
var sel = Snowship.GameManager.Get<Snowship.NSelection.SelectionManager>();
var jr = Snowship.GameManager.Get<Snowship.NJob.JobRegistry>();
var defs = Snowship.GameManager.Get<Snowship.NEntity.JsonEntityRegistry>();
var joni = System.Linq.Enumerable.First(Snowship.GameManager.Get<Snowship.NColonist.IColonistQuery>().Colonists);
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var areaField = typeof(Snowship.NSelection.SelectionManager).GetField("selectionArea", flags);
var release = typeof(Snowship.NSelection.SelectionManager).GetMethod("OnSelectCanceled", flags);
var ctx = new object[] { default(UnityEngine.InputSystem.InputAction.CallbackContext) };

var def = jr.GetJobDefinition(typeof(Snowship.NJob.EntityBuildJobDefinition));
var p = new Snowship.NJob.EntityBuildJobParams(defs.Get("wheat_farm"));
sel.SetSelectedJob<Snowship.NJob.EntityBuildJob, Snowship.NJob.EntityBuildJobDefinition>(p);
System.Func<Snowship.NMap.NTile.Tile, bool> fits = t => {
	if (t == null || t.region != joni.Tile.region) return false;
	foreach (var c in p.SelectionConditions) if (!c(t, def.Layer)) return false;
	return true;
};
Snowship.NMap.NTile.Tile best = null; float bd = 9999f;
foreach (var t in map.tiles) {
	float d = UnityEngine.Vector2.Distance(t.PositionGrid, joni.Tile.PositionGrid);
	if (d < 3f || d >= bd) continue;
	if (fits(t) && fits(map.GetTileFromPosition(t.PositionGrid.x + 1, t.PositionGrid.y))) { best = t; bd = d; }
}
if (best == null) { sel.ClearSelectedJob(); return "no two free tiles side by side for wheat fields"; }
var second = map.GetTileFromPosition(best.PositionGrid.x + 1, best.PositionGrid.y);
areaField.SetValue(sel, new System.Collections.Generic.HashSet<Snowship.NMap.NTile.Tile> { best, second });
release.Invoke(sel, ctx);
sel.ClearSelectedJob();
return "wheat fields at " + best.PositionGrid + " and " + second.PositionGrid + " on " + best.tileType.type + "/" + second.tileType.type
	+ " entities=" + Snowship.GameManager.Get<Snowship.NEntity.EntityRegistry>().Entities.Count + " jobs=" + Snowship.GameManager.Get<Snowship.NJob.JobManager>().Jobs.Count;
