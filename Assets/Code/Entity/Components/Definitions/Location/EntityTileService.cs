using JetBrains.Annotations;
using Snowship.NMap.NTile;

namespace Snowship.NEntity
{
	// The single entry point for how built entities affect the tiles they occupy (ENT-12).
	// Blueprints don't affect tiles; an entity is placed here once its build job finishes.
	[UsedImplicitly]
	public class EntityTileService
	{
		public void PlaceBuilt(Entity entity)
		{
			if (!entity.TryGet(out OccupiedTilesComponent occupiedTiles)) {
				return;
			}
			foreach (Tile tile in occupiedTiles.Tiles) {
				tile.AddEntity(entity);
			}
		}

		public void RemoveBuilt(Entity entity)
		{
			if (!entity.TryGet(out OccupiedTilesComponent occupiedTiles)) {
				return;
			}
			foreach (Tile tile in occupiedTiles.Tiles) {
				tile.RemoveEntity(entity);
			}
		}
	}
}
