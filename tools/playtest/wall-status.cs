// Reports each wall entity (built or blueprint, material, sprite) and whether the 3x3 inside a place-wall-ring ring is its own region.
var map = Snowship.GameManager.Get<Snowship.NMap.IMapQuery>().Map;
var registry = Snowship.GameManager.Get<Snowship.NEntity.EntityRegistry>();
var jobM = Snowship.GameManager.Get<Snowship.NJob.JobManager>();
var stats = Snowship.GameManager.Get<Snowship.NMaterial.StatService>();
var sb = new System.Text.StringBuilder();
int built = 0, minX = int.MaxValue, minY = int.MaxValue;
foreach (var e in registry.Entities) {
	if (e.DefinitionId != "wall") continue;
	var loc = e.Get<Snowship.NEntity.WorldLocationComponent>();
	bool isBp = e.TryGet(out Snowship.NEntity.BlueprintMarkerComponent _);
	if (!isBp) built++;
	minX = System.Math.Min(minX, loc.Tile.PositionGrid.x); minY = System.Math.Min(minY, loc.Tile.PositionGrid.y);
	stats.TryGet(e, Snowship.NMaterial.EStat.Integrity, out float integrity);
	var sr = UnityEngine.GameObject.Find("EntityView_" + e.Id)?.GetComponent<UnityEngine.SpriteRenderer>();
	sb.AppendLine(loc.Tile.PositionGrid + " " + e.Get<Snowship.NEntity.MaterialComponent>().Material.Id + (isBp ? " bp" : " BUILT") + " integrity=" + integrity + " walkable=" + loc.Tile.walkable + " blocksLight=" + loc.Tile.blocksLight + " region=" + (loc.Tile.region == null ? "null" : "set") + " sprite=" + (sr?.sprite?.name ?? "-"));
}
var inside = map.GetTileFromPosition(minX + 2, minY + 2);
var outside = map.GetTileFromPosition(minX - 1, minY + 2);
sb.AppendLine("built=" + built + " jobs=" + jobM.Jobs.Count + " regions=" + map.regions.Count + " inside " + inside.PositionGrid + " region tiles=" + (inside.region?.tiles.Count ?? -1) + " outside " + outside.PositionGrid + " region tiles=" + (outside.region?.tiles.Count ?? -1) + " sameRegion=" + (inside.region == outside.region) + " insideVisible=" + inside.visible);
return sb.ToString();
