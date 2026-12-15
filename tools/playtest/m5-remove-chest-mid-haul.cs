// In one frame (after m4-place is built): puts 5 Granite in the supply chest, plans a granite wall, runs one AssignJobs pass
// so a colonist reserves the Granite, then deconstructs the chest for another colonist. Expect the wall job back to Ready,
// nobody stuck, and all the chest's contents with the colonist who took it down.
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var map = Snowship.GameManager.Get<Snowship.NMap.IMapQuery>().Map;
var sel = Snowship.GameManager.Get<Snowship.NSelection.SelectionManager>();
var jobM = Snowship.GameManager.Get<Snowship.NJob.JobManager>();
var jobDef = Snowship.GameManager.Get<Snowship.NJob.JobRegistry>().GetJobDefinition(typeof(Snowship.NJob.EntityBuildJobDefinition));
var registry = Snowship.GameManager.Get<Snowship.NEntity.EntityRegistry>();
var granite = Snowship.GameManager.Get<Snowship.NResource.IResourceQuery>().GetResourceByEnum(Snowship.NResource.EResource.Granite);
var colonists = System.Linq.Enumerable.ToList(Snowship.GameManager.Get<Snowship.NColonist.IColonistQuery>().Colonists);
var sb = new System.Text.StringBuilder();
var chest = System.Linq.Enumerable.First(registry.Entities, e => e.TryGet(out Snowship.NEntity.ContainerComponent _));
var inventory = chest.Get<Snowship.NEntity.ContainerComponent>().Inventory;
inventory.ChangeResourceAmount(granite, 5, false);

var p = new Snowship.NJob.EntityBuildJobParams(Snowship.GameManager.Get<Snowship.NEntity.JsonEntityRegistry>().Get("wall"));
p.SetMaterial("granite");
Snowship.NMap.NTile.Tile best = null; float bd = 9999f;
foreach (var t in map.tiles) {
	if (t.region != colonists[0].Tile.region || !p.SelectionConditions[0](t, jobDef.Layer)) continue;
	float d = UnityEngine.Vector2.Distance(t.PositionGrid, colonists[0].Tile.PositionGrid);
	if (d > 3f && d < bd) { best = t; bd = d; }
}
sel.SetSelectedJob<Snowship.NJob.EntityBuildJob, Snowship.NJob.EntityBuildJobDefinition>(p);
typeof(Snowship.NSelection.SelectionManager).GetField("selectionArea", flags).SetValue(sel, new System.Collections.Generic.HashSet<Snowship.NMap.NTile.Tile> { best });
typeof(Snowship.NSelection.SelectionManager).GetMethod("OnSelectCanceled", flags).Invoke(sel, new object[] { default(UnityEngine.InputSystem.InputAction.CallbackContext) });
sel.ClearSelectedJob();
typeof(Snowship.NJob.JobManager).GetMethod("AssignJobs", flags).Invoke(jobM, null);

var wallJob = System.Linq.Enumerable.First(jobM.Jobs, j => j is Snowship.NJob.EntityBuildJob && j.Tile == best);
string Report() {
	string s = "wall job " + wallJob.JobState + " queued by " + (wallJob.QueuedWorker?.Name ?? "-") + " | chest reservations=" + inventory.reservedResources.Count + " granite=" + (inventory.ContainsResource(granite)?.Amount ?? 0);
	foreach (var c in colonists) s += " | " + c.Name + " job=" + (c.Jobs.ActiveJob == null ? "-" : c.Jobs.ActiveJob.GetType().Name) + " canTakeNew=" + c.Jobs.CanTakeNewJob() + " granite=" + (c.Inventory.ContainsResource(granite)?.Amount ?? 0);
	return s;
}
sb.AppendLine("before: " + Report());
var hauler = wallJob.QueuedWorker;
var remover = System.Linq.Enumerable.First(colonists, c => c != hauler);
Snowship.NJob.RemoveJob.Deconstruct(chest, remover);
sb.AppendLine(remover.Name + " takes the chest down");
sb.AppendLine("after: " + Report());
return sb.ToString();
