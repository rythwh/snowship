// In one frame (so no ticks run): adds 2 Wood to the first container, runs one JobManager.AssignJobs pass, then cancels the assigned job through the Cancel tool. Needs a built entity and a pending blueprint (run place-torches first).
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var tm = Snowship.GameManager.Get<Snowship.NTime.TimeManager>();
typeof(Snowship.NTime.TimeManager).GetMethod("ChangeTimeModifier", flags).Invoke(tm, new object[] { -1 });
var sb = new System.Text.StringBuilder();
sb.AppendLine("paused=" + tm.Time.Paused + " mod=" + tm.Time.TimeModifier);
var jobM = Snowship.GameManager.Get<Snowship.NJob.JobManager>();
var registry = Snowship.GameManager.Get<Snowship.NEntity.EntityRegistry>();
var wood = Snowship.GameManager.Get<Snowship.NResource.IResourceQuery>().GetResourceByEnum(Snowship.NResource.EResource.Wood);
var chest = System.Linq.Enumerable.First(Snowship.GameManager.Get<Snowship.NResource.IWorldObjectQuery>().GetContainers());
chest.Inventory.ChangeResourceAmount(wood, 2, false);

// No stacking on a built torch
Snowship.NMap.NTile.Tile builtTile = null;
foreach (Snowship.NEntity.Entity e in registry.Entities) if (!e.TryGet(out Snowship.NEntity.BlueprintMarkerComponent _)) { builtTile = e.Get<Snowship.NEntity.WorldLocationComponent>().Tile; break; }
sb.AppendLine("NoSameLayerEntity on built tile " + builtTile.PositionGrid + " = " + Snowship.NSelection.SelectionConditions.NoSameLayerEntity(builtTile, 2));

typeof(Snowship.NJob.JobManager).GetMethod("AssignJobs", flags).Invoke(jobM, null);
Snowship.NJob.IJob parent = null; Snowship.NColonist.Colonist worker = null;
foreach (var c in Snowship.GameManager.Get<Snowship.NColonist.IColonistQuery>().Colonists) {
	if (c.Jobs.ActiveJob != null) { worker = c; parent = c.Jobs.ActiveJob.ParentJob ?? c.Jobs.ActiveJob; sb.AppendLine("assigned " + c.Name + " active=" + c.Jobs.ActiveJob.GetType().Name + ":" + c.Jobs.ActiveJob.JobState + " parentQueuedBy=" + (parent.QueuedWorker?.Name ?? "-") + " parentCanBeAssigned=" + parent.CanBeAssigned()); }
}
int reservedBefore = 0; foreach (var rr in chest.Inventory.reservedResources) foreach (var ra in rr.resources) reservedBefore += ra.Amount;
sb.AppendLine("before cancel: chest wood=" + (chest.Inventory.ContainsResource(wood)?.Amount ?? 0) + " reserved=" + reservedBefore + " entities=" + registry.Entities.Count + " jobs=" + jobM.Jobs.Count);

var sel = Snowship.GameManager.Get<Snowship.NSelection.SelectionManager>();
var cancelDef = (Snowship.NJob.CancelJobDefinition)Snowship.GameManager.Get<Snowship.NJob.JobRegistry>().GetJobDefinition(typeof(Snowship.NJob.CancelJobDefinition));
sel.SetSelectedJob(cancelDef);
typeof(Snowship.NSelection.SelectionManager).GetField("selectionArea", flags).SetValue(sel, new System.Collections.Generic.HashSet<Snowship.NMap.NTile.Tile> { parent.Tile });
typeof(Snowship.NSelection.SelectionManager).GetMethod("OnSelectCanceled", flags).Invoke(sel, new object[] { default(UnityEngine.InputSystem.InputAction.CallbackContext) });
sel.ClearSelectedJob();

int reservedAfter = 0; foreach (var rr in chest.Inventory.reservedResources) foreach (var ra in rr.resources) reservedAfter += ra.Amount;
sb.AppendLine("after cancel: chest wood=" + (chest.Inventory.ContainsResource(wood)?.Amount ?? 0) + " reserved=" + reservedAfter + " entities=" + registry.Entities.Count + " jobs=" + jobM.Jobs.Count + " worker active=" + (worker?.Jobs.ActiveJob == null ? "-" : worker.Jobs.ActiveJob.GetType().Name) + " canTakeNew=" + worker?.Jobs.CanTakeNewJob());
return sb.ToString();
