// Entity M5 placement checks, all in one frame: each placement rule on real tiles, the outline drag, the 2x1 gin's view,
// and the chair/table query. Builds what it needs for free near the first colonist (BlueprintBuilder, as a finished build job does).
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var map = Snowship.GameManager.Get<Snowship.NMap.IMapQuery>().Map;
var sel = Snowship.GameManager.Get<Snowship.NSelection.SelectionManager>();
var jobDef = Snowship.GameManager.Get<Snowship.NJob.JobRegistry>().GetJobDefinition(typeof(Snowship.NJob.EntityBuildJobDefinition));
var defs = Snowship.GameManager.Get<Snowship.NEntity.JsonEntityRegistry>();
var registry = Snowship.GameManager.Get<Snowship.NEntity.EntityRegistry>();
var builder = Snowship.GameManager.Get<Snowship.NEntity.BlueprintBuilder>();
var world = Snowship.GameManager.Get<Snowship.NResource.IWorldObjectQuery>();
var joni = System.Linq.Enumerable.First(Snowship.GameManager.Get<Snowship.NColonist.IColonistQuery>().Colonists);
var sb = new System.Text.StringBuilder();

bool Can(string id, Snowship.NMap.NTile.Tile t, int rotation = 0) {
	var p = new Snowship.NJob.EntityBuildJobParams(defs.Get(id));
	((Snowship.NJob.IJobParams)p).SetRotation(rotation);
	foreach (var c in p.SelectionConditions) if (!c(t, jobDef.Layer)) return false;
	return true;
}
Snowship.NEntity.Entity Build(string id, Snowship.NMap.NTile.Tile t, int rotation = 0) {
	var e = builder.CreateBlueprint(registry, id, null, t, rotation);
	builder.CompleteBuild(e);
	return e;
}
int Count(string id) { int n = 0; foreach (var t in map.tiles) if (Can(id, t)) n++; return n; }

// A free 8x8 square with no support near it
Snowship.NMap.NTile.Tile o = null; float bestD = 9999f;
foreach (var t in map.tiles) {
	float d = UnityEngine.Vector2.Distance(t.PositionGrid, joni.Tile.PositionGrid);
	if (d < 3f || d >= bestD || t.PositionGrid.x > 40 || t.PositionGrid.y > 40) continue;
	bool ok = true;
	for (int x = 0; x < 8 && ok; x++) for (int y = 0; y < 8 && ok; y++) {
		var s = map.GetTileFromPosition(t.PositionGrid.x + x, t.PositionGrid.y + y);
		if (s.region != joni.Tile.region || !s.walkable || !s.buildable || s.Entities.Count > 0) ok = false;
	}
	if (ok) { o = t; bestD = d; }
}
if (o == null) return "No free 8x8 square. Restart Play mode for a new map.";
for (int x = 0; x < 8; x++) for (int y = 0; y < 8; y++) map.GetTileFromPosition(o.PositionGrid.x + x, o.PositionGrid.y + y).SetPlant(true, null);
Snowship.NMap.NTile.Tile At(int x, int y) { return map.GetTileFromPosition(o.PositionGrid.x + x, o.PositionGrid.y + y); }

int water = 0, dockOk = 0, dockOnGround = 0;
foreach (var t in map.tiles) {
	bool liquid = Snowship.NSelection.SelectionConditions.LiquidWater(t, 0);
	if (liquid) water++;
	if (Can("wooden_dock", t)) { if (liquid) dockOk++; else dockOnGround++; }
}
sb.AppendLine("dock: water tiles=" + water + " allowed on water=" + dockOk + " on ground=" + dockOnGround + " (want 0); wall on water allowed=" + (water > 0 && System.Linq.Enumerable.Any(System.Linq.Enumerable.Cast<Snowship.NMap.NTile.Tile>(map.tiles), t => Snowship.NSelection.SelectionConditions.LiquidWater(t, 0) && Can("wall", t))));

var near = At(0, 0);
sb.Append("roof at corner before wall=" + Can("roof", near));
Build("wall", At(1, 1));
sb.AppendLine(" beside a wall=" + Can("roof", near) + " (want True); 7 tiles away=" + Can("roof", At(7, 7)) + " (False unless rock is near)");
float speedBefore = near.walkSpeed;
var roofEntity = Build("roof", near);
sb.AppendLine("roof drawn=" + UnityEngine.GameObject.Find("EntityView_" + roofEntity.Id).GetComponent<UnityEngine.SpriteRenderer>().enabled + " (want False) walk speed " + speedBefore + " -> " + near.walkSpeed + " (want no change)");
sb.AppendLine("roof built: HasRoof=" + near.HasRoof() + " second roof=" + Can("roof", near) + " farm under it=" + Can("wheat_farm", near) + " torch under it=" + Can("torch", near));

Build("fence", At(3, 1));
sb.AppendLine("fence tile walkable=" + At(3, 1).walkable + "; floor under fence=" + Can("wooden_floor", At(3, 1)) + " (want True) under wall=" + Can("wooden_floor", At(1, 1)) + " (want False)");
Build("wheat_farm", At(5, 1));
sb.AppendLine("floor on farm=" + Can("wooden_floor", At(5, 1)) + " (want False)");
Build("wooden_floor", At(6, 1));
sb.AppendLine("farm on floor=" + Can("wheat_farm", At(6, 1)) + " (want False) torch on floor=" + Can("torch", At(6, 1)) + " (want True)");

// Outline drag over 4x4
typeof(Snowship.NSelection.SelectionManager).GetField("selecting", flags).SetValue(sel, true);
typeof(Snowship.NSelection.SelectionManager).GetField("firstTile", flags).SetValue(sel, At(0, 4));
typeof(Snowship.NSelection.SelectionManager).GetField("secondTile", flags).SetValue(sel, At(3, 7));
foreach (var id in new[] { "wall", "wooden_floor" }) {
	var area = (System.Collections.Generic.HashSet<Snowship.NMap.NTile.Tile>)typeof(Snowship.NSelection.SelectionManager).GetMethod("GetSelectionArea", flags).Invoke(sel, new object[] { jobDef, new Snowship.NJob.EntityBuildJobParams(defs.Get(id)) });
	sb.AppendLine(id + " dragged over 4x4: " + area.Count + " tiles");
}
typeof(Snowship.NSelection.SelectionManager).GetField("selecting", flags).SetValue(sel, false);
typeof(Snowship.NSelection.SelectionManager).GetField("firstTile", flags).SetValue(sel, null);
typeof(Snowship.NSelection.SelectionManager).GetField("secondTile", flags).SetValue(sel, null);

var chair = Build("wooden_chair", At(5, 5));
Build("wooden_table", At(6, 5));
sb.AppendLine("chair=" + world.HasObjectOfSubCategory(At(5, 5), "Chairs") + " table=" + world.HasObjectOfSubCategory(At(6, 5), "Tables") + " empty=" + world.HasObjectOfSubCategory(At(7, 5), "Chairs"));

for (int r = 0; r < 4; r++) {
	var gin = Build("gin", At(5, 6), r);
	var view = UnityEngine.GameObject.Find("EntityView_" + gin.Id);
	var tiles = gin.Get<Snowship.NEntity.OccupiedTilesComponent>().Tiles;
	sb.Append("gin r" + r + " tiles=" + tiles[0].PositionGrid + tiles[1].PositionGrid + " view=" + view.transform.position + " sprite=" + view.GetComponent<UnityEngine.SpriteRenderer>().sprite.rect.size + "; ");
	if (r < 3) builder.RemoveEntity(registry, gin);
}
sb.AppendLine();
sb.AppendLine("origin " + o.PositionGrid + " entities=" + registry.Entities.Count);
return sb.ToString();
