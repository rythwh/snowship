// Entity M4 door check, after m4-door-ring.cs is built. Reports the door (built, open, whether its tile blocks light and
// the sprite drawn), whether inside and outside share a region, and how far the nearest colonist is. Set walk to true
// to send the first colonist into the ring through the door (the player's move command) before reporting.
bool walk = false;
var map = Snowship.GameManager.Get<Snowship.NMap.IMapQuery>().Map;
var registry = Snowship.GameManager.Get<Snowship.NEntity.EntityRegistry>();
var query = Snowship.GameManager.Get<Snowship.NEntity.IEntityQuery>();
var colonists = Snowship.GameManager.Get<Snowship.NColonist.IColonistQuery>().Colonists;
Snowship.NEntity.Entity door = null;
foreach (var e in registry.Entities) if (e.DefinitionId == "wooden_door") { door = e; break; }
if (door == null) return "no door; run m4-door-ring first";
var location = door.Get<Snowship.NEntity.WorldLocationComponent>();
var tile = location.Tile;
var inside = map.GetTileFromPosition(tile.PositionGrid.x, tile.PositionGrid.y - 2);
var outside = map.GetTileFromPosition(tile.PositionGrid.x, tile.PositionGrid.y + 1);
if (walk) {
	var c = System.Linq.Enumerable.First(colonists);
	c.PlayerMoveToTile(inside);
}
var component = door.Get<Snowship.NEntity.DoorComponent>();
var sprite = Snowship.NEntity.EntitySprites.GetSprite(door);
float nearest = 999f; string who = "-";
foreach (var c in colonists) {
	float d = UnityEngine.Vector2.Distance(c.Position, tile.PositionWorld);
	if (d < nearest) { nearest = d; who = c.Name; }
}
return "door at " + tile.PositionGrid + " built=" + query.IsBuilt(door) + " open=" + component.IsOpen + " blocksLight=" + tile.blocksLight
	+ " walkable=" + tile.walkable + " sprite=" + (sprite != null ? sprite.name : "none") + " rotation=" + location.Rotation
	+ " sameRegion=" + (inside.region == outside.region) + " nearest=" + who + " " + nearest.ToString("0.00");
