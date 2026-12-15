// Entity M5 planting. First run: gives the first colonist 2 Tree Seed and 1 Apple Seed and drags Terraform > Plant over one
// tile for a Tree and one for an Apple Tree, where the biome allows them. Later runs: what grew, and the seeds left
// (1 Tree Seed, 0 Apple Seed: each planting uses one).
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var map = Snowship.GameManager.Get<Snowship.NMap.IMapQuery>().Map;
var sel = Snowship.GameManager.Get<Snowship.NSelection.SelectionManager>();
var jobM = Snowship.GameManager.Get<Snowship.NJob.JobManager>();
var resources = Snowship.GameManager.Get<Snowship.NResource.IResourceQuery>();
var colonists = System.Linq.Enumerable.ToList(Snowship.GameManager.Get<Snowship.NColonist.IColonistQuery>().Colonists);
var treeSeed = resources.GetResourceByEnum(Snowship.NResource.EResource.TreeSeed);
var appleSeed = resources.GetResourceByEnum(Snowship.NResource.EResource.AppleSeed);
var sb = new System.Text.StringBuilder();
var marker = UnityEngine.GameObject.Find("m5-plant");
if (marker == null) {
	marker = new UnityEngine.GameObject("m5-plant");
	colonists[0].Inventory.ChangeResourceAmount(treeSeed, 2, false);
	colonists[0].Inventory.ChangeResourceAmount(appleSeed, 1, false);
	var def = (Snowship.NJob.PlantJobDefinition)Snowship.GameManager.Get<Snowship.NJob.JobRegistry>().GetJobDefinition(typeof(Snowship.NJob.PlantJobDefinition));
	foreach (var planting in Snowship.NJob.Planting.All) {
		int allowed = 0; Snowship.NMap.NTile.Tile best = null; float bd = 9999f;
		var p = new Snowship.NJob.PlantJobParams { Planting = planting };
		foreach (var t in map.tiles) {
			bool ok = true;
			foreach (var c in def.SelectionConditions) if (!c(t, def.Layer)) { ok = false; break; }
			if (ok) foreach (var c in p.SelectionConditions) if (!c(t, def.Layer)) ok = false;
			if (!ok) continue;
			allowed++;
			float d = UnityEngine.Vector2.Distance(t.PositionGrid, colonists[0].Tile.PositionGrid);
			if (t.region == colonists[0].Tile.region && d > 2f && d < bd) { best = t; bd = d; }
		}
		sb.Append(planting.Name + ": sprite=" + planting.GetSprite().name + " allowed tiles=" + allowed);
		if (best != null && (planting.Name == "Tree" || planting.Name == "Apple Tree")) {
			sel.SetSelectedJob(def, p);
			typeof(Snowship.NSelection.SelectionManager).GetField("selectionArea", flags).SetValue(sel, new System.Collections.Generic.HashSet<Snowship.NMap.NTile.Tile> { best });
			typeof(Snowship.NSelection.SelectionManager).GetMethod("OnSelectCanceled", flags).Invoke(sel, new object[] { default(UnityEngine.InputSystem.InputAction.CallbackContext) });
			sel.ClearSelectedJob();
			marker.name = "m5-plant";
			new UnityEngine.GameObject("planted-" + best.PositionGrid.x + "-" + best.PositionGrid.y).transform.SetParent(marker.transform);
			sb.Append(" placed at " + best.PositionGrid);
		}
		sb.AppendLine();
	}
}
foreach (UnityEngine.Transform child in marker.transform) {
	var parts = child.name.Split('-');
	var t = map.GetTileFromPosition(int.Parse(parts[1]), int.Parse(parts[2]));
	sb.AppendLine(t.PositionGrid + " plant=" + (t.plant == null ? "-" : t.plant.name + " small=" + t.plant.small));
}
int seeds = 0, apples = 0;
foreach (var c in colonists) {
	seeds += c.Inventory.ContainsResource(treeSeed)?.Amount ?? 0; apples += c.Inventory.ContainsResource(appleSeed)?.Amount ?? 0;
	foreach (var rr in c.Inventory.reservedResources) foreach (var ra in rr.resources) { if (ra.Resource == treeSeed) seeds += ra.Amount; if (ra.Resource == appleSeed) apples += ra.Amount; }
}
sb.Append("Tree Seed=" + seeds + " Apple Seed=" + apples + " plant jobs=" + System.Linq.Enumerable.Count(jobM.Jobs, j => j is Snowship.NJob.PlantJob));
return sb.ToString();
