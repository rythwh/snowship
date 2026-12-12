// Run after place-wall-ring has been fully built. Exercises the region merge path twice:
// 1. Removes the middle wall of the ring's top side, the way a deconstruct job would (LocationService.Despawn + EntityRegistry.Remove).
// 2. Turns one stone tile on the edge of the colonists' region into ground, the way MineJob does (SetTileType with redetermineRegion).
var map = Snowship.GameManager.Get<Snowship.NMap.IMapQuery>().Map;
var registry = Snowship.GameManager.Get<Snowship.NEntity.EntityRegistry>();
var locations = Snowship.GameManager.Get<Snowship.NEntity.LocationService>();
var joni = System.Linq.Enumerable.First(Snowship.GameManager.Get<Snowship.NColonist.IColonistQuery>().Colonists);
var sb = new System.Text.StringBuilder();

int minX = int.MaxValue, minY = int.MaxValue;
foreach (var e in registry.Entities) {
	if (e.DefinitionId != "wall") continue;
	var p = e.Get<Snowship.NEntity.WorldLocationComponent>().Tile.PositionGrid;
	minX = System.Math.Min(minX, p.x); minY = System.Math.Min(minY, p.y);
}
if (minX == int.MaxValue) return "No walls; run place-wall-ring and let them be built first";
var inside = map.GetTileFromPosition(minX + 2, minY + 2);
var outside = map.GetTileFromPosition(minX - 1, minY + 2);
var gapTile = map.GetTileFromPosition(minX + 2, minY + 4);
Snowship.NEntity.Entity gapWall = null;
foreach (var e in registry.Entities) if (e.Get<Snowship.NEntity.WorldLocationComponent>().Tile == gapTile) gapWall = e;

int regionsBefore = map.regions.Count;
sb.AppendLine("before: regions=" + regionsBefore + " sameRegion=" + (inside.region == outside.region) + " pathOut=" + Snowship.NPath.Path.FindPathToTile(inside, outside, false).Count);
locations.Despawn(gapWall);
registry.Remove(gapWall);
int hiddenInside = 0;
for (int x = 1; x <= 3; x++) for (int y = 1; y <= 3; y++) if (!map.GetTileFromPosition(minX + x, minY + y).visible) hiddenInside++;
sb.AppendLine("wall removed at " + gapTile.PositionGrid + ": regions=" + map.regions.Count + " gapWalkable=" + gapTile.walkable + " gapBlocksLight=" + gapTile.blocksLight + " sameRegion=" + (inside.region == outside.region) + " gapInRegion=" + (gapTile.region == outside.region) + " hiddenInside=" + hiddenInside + " pathOut=" + Snowship.NPath.Path.FindPathToTile(inside, outside, false).Count);

// Mining: a stone tile with a walkable neighbour in the colonists' region
Snowship.NMap.NTile.Tile stone = null;
foreach (var t in map.tiles) {
	if (t.walkable || t.tileType.groupType != Snowship.NMap.NTile.TileTypeGroup.TypeEnum.Stone) continue;
	foreach (var n in t.SurroundingTiles[Snowship.NMap.NTile.EGridConnectivity.FourWay]) if (n != null && n.region == joni.Tile.region) { stone = t; break; }
	if (stone != null) break;
}
if (stone == null) return sb.Append("no stone tile beside the colonists' region").ToString();
int regionsBeforeMine = map.regions.Count;
int regionTilesBefore = joni.Tile.region.tiles.Count;
stone.SetTileType(stone.biome.tileTypes[Snowship.NMap.NTile.TileTypeGroup.TypeEnum.Ground], false, true, true);
sb.AppendLine("mined " + stone.PositionGrid + ": walkable=" + stone.walkable + " regions " + regionsBeforeMine + "->" + map.regions.Count + " joinedColonyRegion=" + (stone.region == joni.Tile.region) + " colonyRegionTiles " + regionTilesBefore + "->" + joni.Tile.region.tiles.Count + " visible=" + stone.visible);
return sb.ToString();
