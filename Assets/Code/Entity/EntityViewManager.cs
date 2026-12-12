using System.Collections.Generic;
using Snowship.NMap.NTile;
using UnityEngine;
using VContainer;

namespace Snowship.NEntity
{
	public class EntityViewManager : MonoBehaviour
	{
		private EntityRegistry entityRegistry;
		private EntityTileService entityTileService;
		private readonly Dictionary<Entity, EntityView> entityToView = new();

		[Inject]
		public void Construct(EntityRegistry entityRegistry, EntityTileService entityTileService)
		{
			this.entityRegistry = entityRegistry;
			this.entityRegistry.OnEntityCreated += CreateView;
			this.entityRegistry.OnEntityRemoved += DestroyView;

			this.entityTileService = entityTileService;
			this.entityTileService.OnTilesChanged += OnTilesChanged;

			foreach (Entity entity in entityRegistry.Entities) {
				CreateView(entity);
			}
		}

		private void CreateView(Entity entity)
		{
			GameObject go = new GameObject($"EntityView_{entity.Id}");
			go.transform.SetParent(transform);
			EntityView view = go.AddComponent<EntityView>();
			view.Initialize(entity);
			entityToView[entity] = view;
		}

		private void DestroyView(Entity entity)
		{
			if (entityToView.TryGetValue(entity, out EntityView view)) {
				Destroy(view.gameObject);
				entityToView.Remove(entity);
			}
		}

		// A neighbour appearing or going away can change a connected sprite, so redraw the surrounding tiles too
		private void OnTilesChanged(IReadOnlyList<Tile> tiles)
		{
			HashSet<Entity> entitiesToRedraw = new();
			foreach (Tile tile in tiles) {
				AddEntitiesOn(tile, entitiesToRedraw);
				foreach (Tile surroundingTile in tile.SurroundingTiles[EGridConnectivity.EightWay]) {
					AddEntitiesOn(surroundingTile, entitiesToRedraw);
				}
			}
			foreach (Entity entity in entitiesToRedraw) {
				if (entityToView.TryGetValue(entity, out EntityView view)) {
					view.UpdateView();
				}
			}
		}

		private static void AddEntitiesOn(Tile tile, HashSet<Entity> entities)
		{
			if (tile == null) {
				return;
			}
			foreach (Entity entity in tile.Entities) {
				entities.Add(entity);
			}
		}

		private void OnDestroy()
		{
			if (entityRegistry != null) {
				entityRegistry.OnEntityCreated -= CreateView;
				entityRegistry.OnEntityRemoved -= DestroyView;
			}
			if (entityTileService != null) {
				entityTileService.OnTilesChanged -= OnTilesChanged;
			}
		}
	}
}
