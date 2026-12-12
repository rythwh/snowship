// Places the 4 torch blueprints nearest the first colonist, through the real SelectionManager.OnSelectCanceled path. Change the entity id or count below.
var map = Snowship.GameManager.Get<Snowship.NMap.IMapQuery>().Map;
var sel = Snowship.GameManager.Get<Snowship.NSelection.SelectionManager>();
var jr = Snowship.GameManager.Get<Snowship.NJob.JobRegistry>();
var jobM = Snowship.GameManager.Get<Snowship.NJob.JobManager>();
var registry = Snowship.GameManager.Get<Snowship.NEntity.EntityRegistry>();
var joni = System.Linq.Enumerable.First(Snowship.GameManager.Get<Snowship.NColonist.IColonistQuery>().Colonists);
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var areaField = typeof(Snowship.NSelection.SelectionManager).GetField("selectionArea", flags);
var release = typeof(Snowship.NSelection.SelectionManager).GetMethod("OnSelectCanceled", flags);
var ctx = new object[] { default(UnityEngine.InputSystem.InputAction.CallbackContext) };

var torch = Snowship.GameManager.Get<Snowship.NEntity.JsonEntityRegistry>().Get("torch");
var torchParams = new Snowship.NJob.EntityBuildJobParams(torch);
sel.SetSelectedJob<Snowship.NJob.EntityBuildJob, Snowship.NJob.EntityBuildJobDefinition>(torchParams);
var def = jr.GetJobDefinition(typeof(Snowship.NJob.EntityBuildJobDefinition));
var candidates = new System.Collections.Generic.List<Snowship.NMap.NTile.Tile>();
foreach (var t in map.tiles) {
	if (t.region != joni.Tile.region) continue;
	// Entity placement rules live in the params (layer and footprint), not the definition
	bool ok = true; foreach (var c in torchParams.SelectionConditions) if (!c(t, def.Layer)) { ok = false; break; }
	if (ok) candidates.Add(t);
}
candidates.Sort((a, b) => UnityEngine.Vector2.Distance(a.PositionGrid, joni.Tile.PositionGrid).CompareTo(UnityEngine.Vector2.Distance(b.PositionGrid, joni.Tile.PositionGrid)));
if (candidates.Count < 4) return "No plant-free tile in the colonists' region on this map (every build needs one). Restart Play mode for a new map.";
var tiles = candidates.GetRange(0, 4);
areaField.SetValue(sel, new System.Collections.Generic.HashSet<Snowship.NMap.NTile.Tile>(tiles));
release.Invoke(sel, ctx);
sel.ClearSelectedJob();

var sb = new System.Text.StringBuilder();
sb.AppendLine("placed at " + tiles[0].PositionGrid + " " + tiles[1].PositionGrid + " " + tiles[2].PositionGrid + " entities=" + registry.Entities.Count + " jobs=" + jobM.Jobs.Count);
foreach (var j in jobM.Jobs) {
	var parts = new System.Collections.Generic.List<string>();
	foreach (var ra in j.RequiredResources) parts.Add(ra.Resource.type + "x" + ra.Amount);
	var pf = j.GetType().GetProperty("Progress");
	sb.AppendLine("  job " + j.GetType().Name + " at " + j.Tile.PositionGrid + " needs=[" + string.Join(",", parts) + "] progress=" + pf.GetValue(j) + " previewActive=" + ((UnityEngine.GameObject)j.GetType().GetProperty("JobPreviewObject").GetValue(j)).activeSelf);
}

return sb.ToString();
