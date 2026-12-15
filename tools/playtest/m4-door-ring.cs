// Entity M4 door check: like place-wall-ring (5x5 ring near the first colonist, bottom side granite, the rest wood), but the
// middle of the top side is a wooden door blueprint. Needs spawn-wall-chest first. When built, the inside stays part of the
// colonists' region (a door is walkable). Then run m4-door.cs.
var map = Snowship.GameManager.Get<Snowship.NMap.IMapQuery>().Map;
var sel = Snowship.GameManager.Get<Snowship.NSelection.SelectionManager>();
var jobM = Snowship.GameManager.Get<Snowship.NJob.JobManager>();
var registry = Snowship.GameManager.Get<Snowship.NEntity.EntityRegistry>();
var colonists = Snowship.GameManager.Get<Snowship.NColonist.IColonistQuery>().Colonists;
var joni = System.Linq.Enumerable.First(colonists);
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var areaField = typeof(Snowship.NSelection.SelectionManager).GetField("selectionArea", flags);
var release = typeof(Snowship.NSelection.SelectionManager).GetMethod("OnSelectCanceled", flags);
var ctx = new object[] { default(UnityEngine.InputSystem.InputAction.CallbackContext) };
var wall = Snowship.GameManager.Get<Snowship.NEntity.JsonEntityRegistry>().Get("wall");
var probe = new Snowship.NJob.EntityBuildJobParams(wall);

// Find the nearest 5x5 square whose 25 tiles would all allow a wall once cleared of plants, and hold no colonist.
// Plants cover most maps, so the square's plants are removed the way chopping removes them.
Snowship.NMap.NTile.Tile origin = null; float bestD = 9999f;
foreach (var t in map.tiles) {
	float d = UnityEngine.Vector2.Distance(t.PositionGrid, joni.Tile.PositionGrid);
	if (d < 4f || d >= bestD) continue;
	bool ok = true;
	// The ring needs walkable ground all round it too, or a corner can be cut off before it's built
	for (int x = -1; x < 6 && ok; x++) for (int y = -1; y < 6 && ok; y++) {
		var s = map.GetTileFromPosition(t.PositionGrid.x + x, t.PositionGrid.y + y);
		if (s == null || s.region != joni.Tile.region || !s.walkable) { ok = false; break; }
		if (x < 0 || x > 4 || y < 0 || y > 4) continue;
		if (!s.buildable || s.Entities.Count > 0) { ok = false; break; }
		foreach (var o in s.objectInstances.Values) if (o != null) ok = false;
		foreach (var c in colonists) if (c.Tile == s) ok = false;
	}
	if (ok) { origin = t; bestD = d; }
}
if (origin == null) return "No free 5x5 square in the colonists' region. Restart Play mode for a new map.";
for (int x = 0; x < 5; x++) for (int y = 0; y < 5; y++) {
	var s = map.GetTileFromPosition(origin.PositionGrid.x + x, origin.PositionGrid.y + y);
	if (s.plant != null) s.SetPlant(true, null);
	if (!probe.SelectionConditions[0](s, 100)) return "Tile " + s.PositionGrid + " still refuses a wall after clearing plants";
}

var wood = new System.Collections.Generic.HashSet<Snowship.NMap.NTile.Tile>();
var granite = new System.Collections.Generic.HashSet<Snowship.NMap.NTile.Tile>();
for (int x = 0; x < 5; x++) for (int y = 0; y < 5; y++) {
	if (x != 0 && x != 4 && y != 0 && y != 4) continue;
	if (x == 2 && y == 4) continue;
	var s = map.GetTileFromPosition(origin.PositionGrid.x + x, origin.PositionGrid.y + y);
	(y == 0 ? granite : wood).Add(s);
}
foreach (var (materialId, tiles) in new[] { ("wood", wood), ("granite", granite) }) {
	var p = new Snowship.NJob.EntityBuildJobParams(wall);
	p.SetMaterial(materialId);
	sel.SetSelectedJob<Snowship.NJob.EntityBuildJob, Snowship.NJob.EntityBuildJobDefinition>(p);
	areaField.SetValue(sel, tiles);
	release.Invoke(sel, ctx);
	sel.ClearSelectedJob();
}
var doorTile = map.GetTileFromPosition(origin.PositionGrid.x + 2, origin.PositionGrid.y + 4);
var doorParams = new Snowship.NJob.EntityBuildJobParams(Snowship.GameManager.Get<Snowship.NEntity.JsonEntityRegistry>().Get("wooden_door"));
sel.SetSelectedJob<Snowship.NJob.EntityBuildJob, Snowship.NJob.EntityBuildJobDefinition>(doorParams);
areaField.SetValue(sel, new System.Collections.Generic.HashSet<Snowship.NMap.NTile.Tile> { doorTile });
release.Invoke(sel, ctx);
sel.ClearSelectedJob();
var inside = map.GetTileFromPosition(origin.PositionGrid.x + 2, origin.PositionGrid.y + 2);
return "ring origin " + origin.PositionGrid + " door " + doorTile.PositionGrid + " centre " + inside.PositionGrid + " wood=" + wood.Count + " granite=" + granite.Count + " entities=" + registry.Entities.Count + " jobs=" + jobM.Jobs.Count + " regions=" + map.regions.Count;
