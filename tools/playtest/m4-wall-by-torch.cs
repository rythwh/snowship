// Entity M4 light check, after m4-haul (all Wood is in the entity chest): a wood wall blueprint 2 tiles east of the built
// torch, and a second torch near the colonists, both through the real placement code. Once the wall is built, the tile
// 3 east of the torch should lose that torch's light (LightCasting.RecastLightsNear), and both costs come from the entity chest.
var map = Snowship.GameManager.Get<Snowship.NMap.IMapQuery>().Map;
var sel = Snowship.GameManager.Get<Snowship.NSelection.SelectionManager>();
var jr = Snowship.GameManager.Get<Snowship.NJob.JobRegistry>();
var defs = Snowship.GameManager.Get<Snowship.NEntity.JsonEntityRegistry>();
var entityQuery = Snowship.GameManager.Get<Snowship.NEntity.IEntityQuery>();
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var areaField = typeof(Snowship.NSelection.SelectionManager).GetField("selectionArea", flags);
var release = typeof(Snowship.NSelection.SelectionManager).GetMethod("OnSelectCanceled", flags);
var ctx = new object[] { default(UnityEngine.InputSystem.InputAction.CallbackContext) };
var def = jr.GetJobDefinition(typeof(Snowship.NJob.EntityBuildJobDefinition));

Snowship.NEntity.LightComponent torch = null;
foreach (var l in entityQuery.GetBuiltComponents<Snowship.NEntity.LightComponent>()) { torch = l; break; }
if (torch == null) return "No built torch. Run m4-place first.";
var t = torch.LightTile;
var wallTile = map.GetTileFromPosition(t.PositionGrid.x + 2, t.PositionGrid.y);
var behind = map.GetTileFromPosition(t.PositionGrid.x + 3, t.PositionGrid.y);

bool PlaceAt(string id, Snowship.NMap.NTile.Tile tile) {
	var p = new Snowship.NJob.EntityBuildJobParams(defs.Get(id));
	sel.SetSelectedJob<Snowship.NJob.EntityBuildJob, Snowship.NJob.EntityBuildJobDefinition>(p);
	foreach (var c in p.SelectionConditions) if (!c(tile, def.Layer)) { sel.ClearSelectedJob(); return false; }
	areaField.SetValue(sel, new System.Collections.Generic.HashSet<Snowship.NMap.NTile.Tile> { tile });
	release.Invoke(sel, ctx);
	sel.ClearSelectedJob();
	return true;
}
bool wallPlaced = PlaceAt("wall", wallTile);

var joni = System.Linq.Enumerable.First(Snowship.GameManager.Get<Snowship.NColonist.IColonistQuery>().Colonists);
Snowship.NMap.NTile.Tile torchTile = null; float bd = 9999f;
var torchParams = new Snowship.NJob.EntityBuildJobParams(defs.Get("torch"));
foreach (var x in map.tiles) {
	if (x.region != joni.Tile.region) continue;
	float d = UnityEngine.Vector2.Distance(x.PositionGrid, joni.Tile.PositionGrid);
	if (d < 2f || d >= bd) continue;
	bool ok = true; foreach (var c in torchParams.SelectionConditions) if (!c(x, def.Layer)) { ok = false; break; }
	if (ok) { torchTile = x; bd = d; }
}
bool torchPlaced = torchTile != null && PlaceAt("torch", torchTile);

return "torch@" + t.PositionGrid + " wall@" + wallTile.PositionGrid + " placed=" + wallPlaced + " behind@" + behind.PositionGrid
	+ " behindLitByTorch=" + behind.lightSourceBrightnesses.ContainsKey(torch) + " behindBrightness=" + behind.lightSourceBrightness.ToString("0.00")
	+ "; second torch placed=" + torchPlaced + (torchTile == null ? "" : " @" + torchTile.PositionGrid);
