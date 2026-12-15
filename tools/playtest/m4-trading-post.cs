// Entity M4 trading post check. First run (no trading post entity yet): places a trading post blueprint near the first
// colonist through the real placement path (needs 4 Wood: run spawn-wall-chest first). Once it is built, a run calls a
// foot caravan (CaravanManager.SpawnCaravan, as its timer does) and reports where it is heading. Later runs report the
// caravans and how far their traders are from the post.
var map = Snowship.GameManager.Get<Snowship.NMap.IMapQuery>().Map;
var query = Snowship.GameManager.Get<Snowship.NEntity.IEntityQuery>();
var registry = Snowship.GameManager.Get<Snowship.NEntity.EntityRegistry>();
var caravans = Snowship.GameManager.Get<Snowship.NCaravan.CaravanManager>();
var joni = System.Linq.Enumerable.First(Snowship.GameManager.Get<Snowship.NColonist.IColonistQuery>().Colonists);
Snowship.NEntity.Entity post = null;
foreach (var e in registry.Entities) if (e.DefinitionId == "trading_post") { post = e; break; }
if (post == null) {
	var sel = Snowship.GameManager.Get<Snowship.NSelection.SelectionManager>();
	var jr = Snowship.GameManager.Get<Snowship.NJob.JobRegistry>();
	var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
	var areaField = typeof(Snowship.NSelection.SelectionManager).GetField("selectionArea", flags);
	var release = typeof(Snowship.NSelection.SelectionManager).GetMethod("OnSelectCanceled", flags);
	var def = jr.GetJobDefinition(typeof(Snowship.NJob.EntityBuildJobDefinition));
	var p = new Snowship.NJob.EntityBuildJobParams(Snowship.GameManager.Get<Snowship.NEntity.JsonEntityRegistry>().Get("trading_post"));
	sel.SetSelectedJob<Snowship.NJob.EntityBuildJob, Snowship.NJob.EntityBuildJobDefinition>(p);
	Snowship.NMap.NTile.Tile best = null; float bd = 9999f;
	foreach (var t in map.tiles) {
		if (t.region != joni.Tile.region) continue;
		float d = UnityEngine.Vector2.Distance(t.PositionGrid, joni.Tile.PositionGrid);
		if (d < 3f || d >= bd) continue;
		bool ok = true; foreach (var c in p.SelectionConditions) if (!c(t, def.Layer)) { ok = false; break; }
		if (ok) { best = t; bd = d; }
	}
	if (best == null) { sel.ClearSelectedJob(); return "no tile for the trading post"; }
	areaField.SetValue(sel, new System.Collections.Generic.HashSet<Snowship.NMap.NTile.Tile> { best });
	release.Invoke(sel, new object[] { default(UnityEngine.InputSystem.InputAction.CallbackContext) });
	sel.ClearSelectedJob();
	return "trading post blueprint at " + best.PositionGrid;
}
var tile = post.Get<Snowship.NEntity.WorldLocationComponent>().Tile;
if (!query.IsBuilt(post)) return "trading post at " + tile.PositionGrid + " not built yet";
var sb = new System.Text.StringBuilder();
var bridge = Snowship.GameManager.Get<Snowship.NResource.IWorldObjectQuery>();
sb.AppendLine("trading post at " + tile.PositionGrid + "; posts in its region: " + string.Join(",", System.Linq.Enumerable.Select(bridge.GetTradingPostTilesInRegion(tile.region), t => t.PositionGrid.ToString())));
if (caravans.caravans.Count == 0) {
	caravans.SpawnCaravan(Snowship.NCaravan.CaravanType.Foot, 2);
	sb.AppendLine("called a caravan: " + caravans.caravans.Count + " now");
}
foreach (var caravan in caravans.caravans) {
	sb.Append("caravan of " + caravan.traders.Count + " heading to " + (caravan.targetTile != null ? caravan.targetTile.PositionGrid.ToString() : "nowhere") + " (post: " + (caravan.targetTile == tile) + ");");
	foreach (var trader in caravan.traders) if (trader != null) sb.Append(" " + trader.Name + " " + UnityEngine.Vector2.Distance(trader.Position, tile.PositionWorld).ToString("0.0") + " away");
	sb.AppendLine();
}
return sb.ToString();
