// Entity M5 deconstruction. First run (after m5-rules): puts 7 Wood in a free wooden chest, reserves 2 of it for a second
// colonist, then drags Remove over everything m5-rules and this built, and Remove Roof over the roof. Later runs: what is
// left of the entities and jobs, and what each colonist carries. Expect no entities but Wood etc. carried, and 1 remove job per entity.
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var map = Snowship.GameManager.Get<Snowship.NMap.IMapQuery>().Map;
var sel = Snowship.GameManager.Get<Snowship.NSelection.SelectionManager>();
var jobM = Snowship.GameManager.Get<Snowship.NJob.JobManager>();
var registry = Snowship.GameManager.Get<Snowship.NEntity.EntityRegistry>();
var builder = Snowship.GameManager.Get<Snowship.NEntity.BlueprintBuilder>();
var colonists = System.Linq.Enumerable.ToList(Snowship.GameManager.Get<Snowship.NColonist.IColonistQuery>().Colonists);
var sb = new System.Text.StringBuilder();

int removeJobs = 0;
foreach (var j in jobM.Jobs) if (j is Snowship.NJob.RemoveJob || j is Snowship.NJob.RemoveRoofJob) removeJobs++;

if (removeJobs == 0 && registry.Entities.Count > 2) {
	var gin = System.Linq.Enumerable.First(registry.Entities, e => e.DefinitionId == "gin");
	var ginTile = gin.Get<Snowship.NEntity.WorldLocationComponent>().Tile;
	Snowship.NMap.NTile.Tile chestTile = null; float best = 9999f;
	foreach (var t in map.tiles) {
		float d = UnityEngine.Vector2.Distance(t.PositionGrid, ginTile.PositionGrid);
		if (d < 2f || d >= best || !t.walkable || !t.buildable || t.Entities.Count > 0 || t.region != ginTile.region || t.plant != null) continue;
		chestTile = t; best = d;
	}
	var chestEntity = builder.CreateBlueprint(registry, "wooden_chest", null, chestTile, 0);
	builder.CompleteBuild(chestEntity);
	var inventory = chestEntity.Get<Snowship.NEntity.ContainerComponent>().Inventory;
	var wood = Snowship.GameManager.Get<Snowship.NResource.IResourceQuery>().GetResourceByEnum(Snowship.NResource.EResource.Wood);
	inventory.ChangeResourceAmount(wood, 7, false);
	inventory.ReserveResources(new System.Collections.Generic.List<Snowship.NResource.ResourceAmount> { new(wood, 2) }, colonists[colonists.Count - 1]);

	var all = new System.Collections.Generic.HashSet<Snowship.NMap.NTile.Tile>();
	foreach (var type in new[] { typeof(Snowship.NJob.RemoveJobDefinition), typeof(Snowship.NJob.RemoveRoofJobDefinition) }) {
		var def = Snowship.GameManager.Get<Snowship.NJob.JobRegistry>().GetJobDefinition(type);
		all = new System.Collections.Generic.HashSet<Snowship.NMap.NTile.Tile>();
		foreach (var t in map.tiles) { bool ok = true; foreach (var c in def.SelectionConditions) if (!c(t, def.Layer)) ok = false; if (ok && t.Entities.Count > 0) all.Add(t); }
		sel.SetSelectedJob(def);
		typeof(Snowship.NSelection.SelectionManager).GetField("selectionArea", flags).SetValue(sel, all);
		int n = all.Count;
		typeof(Snowship.NSelection.SelectionManager).GetMethod("OnSelectCanceled", flags).Invoke(sel, new object[] { default(UnityEngine.InputSystem.InputAction.CallbackContext) });
		sel.ClearSelectedJob();
		sb.AppendLine(type.Name + ": " + n + " tiles selected");
	}
}
foreach (var e in registry.Entities) sb.Append(e.DefinitionId + (e.TryGet(out Snowship.NEntity.BlueprintMarkerComponent _) ? "(bp) " : " "));
sb.AppendLine("| entities=" + registry.Entities.Count);
foreach (var j in jobM.Jobs) sb.Append(j.GetType().Name + "[" + "L" + j.Layer + " " + j.Tile.PositionGrid + " " + j.JobState + "] ");
sb.AppendLine();
foreach (var c in colonists) {
	sb.Append(c.Name + " @" + c.Tile.PositionGrid + " job=" + (c.Jobs.ActiveJob == null ? "-" : c.Jobs.ActiveJob.GetType().Name) + " carries ");
	foreach (var ra in c.Inventory.resources) sb.Append(ra.Amount + " " + ra.Resource.name + ", ");
	foreach (var rr in c.Inventory.reservedResources) foreach (var ra in rr.resources) sb.Append("(reserved " + ra.Amount + " " + ra.Resource.name + ") ");
	sb.AppendLine();
}
return sb.ToString();
