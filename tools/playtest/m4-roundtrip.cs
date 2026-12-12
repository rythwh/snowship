// Entity M4 save round-trip (decision D5), in one frame: saves every entity to JSON, removes them all (blueprints by
// cancelling their jobs, built ones as a deconstruct would), loads them back from the JSON, saves again and compares.
// Also compares each entity's tiles (layer, walkable, light, walk speed), each light's lit tiles and the colony totals.
var save = Snowship.GameManager.Get<Snowship.NEntity.EntitySaveService>();
var registry = Snowship.GameManager.Get<Snowship.NEntity.EntityRegistry>();
var builder = Snowship.GameManager.Get<Snowship.NEntity.BlueprintBuilder>();
var jobM = Snowship.GameManager.Get<Snowship.NJob.JobManager>();
var map = Snowship.GameManager.Get<Snowship.NMap.IMapQuery>().Map;
var resources = Snowship.GameManager.Get<Snowship.NResource.IResourceQuery>();
var sb = new System.Text.StringBuilder();

// Everything that should come back the same, keyed by position, not by entity id
string Snapshot() {
	var lines = new System.Collections.Generic.List<string>();
	foreach (var e in registry.Entities) {
		var w = e.Get<Snowship.NEntity.WorldLocationComponent>();
		var b = e.Get<Snowship.NEntity.BuildingComponent>();
		var line = e.DefinitionId + "@" + w.Tile.PositionGrid + " r" + w.Rotation + " layer" + b.Layer + " onTile=" + (w.Tile.GetEntityAtLayer(b.Layer) == e)
			+ " walkable=" + w.Tile.walkable + " blocksLight=" + w.Tile.blocksLight + " speed=" + w.Tile.walkSpeed.ToString("0.00");
		Snowship.NEntity.LightComponent l;
		if (e.TryGet(out l)) line += " lit=" + l.LitTiles.Count;
		// The station's orders, fuels and on/off; its current craft isn't saved (the next minute starts a new one)
		Snowship.NEntity.CraftingComponent cc;
		if (e.TryGet(out cc)) line += " crafting=" + cc.Active + " [" + string.Join("; ", System.Linq.Enumerable.Select(cc.Orders, o => o.OutputId + " " + o.Mode + " " + o.Amount)) + "] fuels=" + string.Join(",", cc.FuelIds);
		Snowship.NEntity.RequiredResourcesComponent rr;
		if (e.TryGet(out rr)) { var parts = new System.Collections.Generic.List<string>(); foreach (var i in rr.Needed) parts.Add(i.ResourceId + "x" + i.Amount); line += " cost=" + string.Join(",", parts); }
		lines.Add(line);
	}
	foreach (var r in new[] { Snowship.NResource.EResource.Wood, Snowship.NResource.EResource.Granite })
		lines.Add(r + " containers=" + resources.GetResourceByEnum(r).GetContainerTotalAmount());
	int entityJobs = 0; foreach (var j in jobM.Jobs) if (j is Snowship.NJob.EntityBuildJob) entityJobs++;
	lines.Add("entityBuildJobs=" + entityJobs);
	lines.Sort();
	return string.Join("\n", lines);
}
// The save without ids (they are new after a load)
string Json(Snowship.NEntity.EntitiesSaveData d) {
	var copy = Snowship.NEntity.EntitiesSaveData.FromJson(d.ToJson());
	foreach (var e in copy.Entities) e.Id = 0;
	copy.Entities.Sort((a, b) => (a.X * 1000 + a.Y).CompareTo(b.X * 1000 + b.Y));
	return copy.ToJson();
}

var before = Snapshot();
var saved = save.Save();
string json = saved.ToJson(true);
int count = saved.Entities.Count;

// Remove everything
foreach (var e in new System.Collections.Generic.List<Snowship.NEntity.Entity>(registry.Entities)) {
	Snowship.NJob.EntityBuildJob job = null;
	foreach (var j in jobM.Jobs) { var ej = j as Snowship.NJob.EntityBuildJob; if (ej != null && ej.Entity == e) job = ej; }
	if (job != null) job.Cancel(); else builder.RemoveBlueprint(registry, e);
}
int left = registry.Entities.Count;
int builtLeft = Snowship.GameManager.Get<Snowship.NEntity.IEntityQuery>().BuiltEntities.Count;
int entityTiles = 0; foreach (var t in map.tiles) entityTiles += t.Entities.Count;
var empty = Snapshot();

// Load back from the JSON text, as a save file would
var loaded = save.Load(Snowship.NEntity.EntitiesSaveData.FromJson(json));
var after = Snapshot();
bool sameSave = Json(saved) == Json(save.Save());

sb.AppendLine("saved=" + count + " loaded=" + loaded.Count + " | after removal: entities=" + left + " built=" + builtLeft + " tileEntries=" + entityTiles);
sb.AppendLine("save identical after reload=" + sameSave + " | world identical=" + (before == after));
if (before != after) sb.AppendLine("BEFORE\n" + before + "\nAFTER\n" + after);
sb.AppendLine("removed state:\n" + empty);
sb.AppendLine("first entries of the save:\n" + (json.Length > 900 ? json.Substring(0, 900) + "..." : json));
return sb.ToString();
