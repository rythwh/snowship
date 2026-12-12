using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using Snowship.NMap.NTile;

namespace Snowship.NEntity
{
	// The only code that puts entities on tiles or takes them off (ENT-12). LocationService calls Place/Remove whenever
	// an entity's world location changes, so each tile's layers always match the entities' OccupiedTilesComponent.
	// Blueprints are placed too (so nothing else can be planned on their layer); Tile only applies built ones.
	[UsedImplicitly]
	public class EntityTileService
	{
		private readonly EntityProvider entityProvider;

		// Tiles whose entities changed. Entity views on these and the surrounding tiles may need a new connected sprite.
		public event Action<IReadOnlyList<Tile>> OnTilesChanged;

		public EntityTileService(EntityProvider entityProvider)
		{
			this.entityProvider = entityProvider;
		}

		public void Place(Entity entity)
		{
			if (!entity.TryGet(out BuildingComponent building) || !entity.TryGet(out OccupiedTilesComponent occupiedTiles)) {
				return;
			}
			foreach (Tile tile in occupiedTiles.Tiles) {
				tile.AddEntity(entity, building.Layer);
			}
			OnTilesChanged?.Invoke(occupiedTiles.Tiles);
			entityProvider.UpdateBuiltState(entity, true);
		}

		public void Remove(Entity entity)
		{
			if (!entity.TryGet(out OccupiedTilesComponent occupiedTiles)) {
				return;
			}
			foreach (Tile tile in occupiedTiles.Tiles) {
				tile.RemoveEntity(entity);
			}
			OnTilesChanged?.Invoke(occupiedTiles.Tiles);
			entityProvider.UpdateBuiltState(entity, false);
		}

		// Call after a placed entity changes in a way its tiles care about, e.g. a blueprint was built
		public void Refresh(Entity entity)
		{
			if (!entity.TryGet(out OccupiedTilesComponent occupiedTiles)) {
				return;
			}
			foreach (Tile tile in occupiedTiles.Tiles) {
				tile.PostChangeObject();
			}
			OnTilesChanged?.Invoke(occupiedTiles.Tiles);
			entityProvider.UpdateBuiltState(entity, true);
		}
	}
}
