using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using Snowship.NMap.NTile;

namespace Snowship.NEntity
{
	// Entities that are built and on the map, for the gameplay systems that use them (ENT-15).
	// Blueprints and entities that aren't in the world are left out.
	public interface IEntityQuery
	{
		IReadOnlyCollection<Entity> BuiltEntities { get; }
		bool IsBuilt(Entity entity);
		// The component T of every built entity that has one
		IEnumerable<T> GetBuiltComponents<T>() where T : class, IComponent;
		// The entity's anchor tile, if it is in the world
		bool TryGetTile(Entity entity, out Tile tile);
	}

	public interface IEntityEvents
	{
		// After the entity's tiles have been updated
		event Action<Entity> OnEntityBuilt;
		// After the entity's tiles have been updated, or as it leaves them
		event Action<Entity> OnEntityUnbuilt;
	}

	// EntityTileService is the only writer: it calls UpdateBuiltState whenever it places, removes or refreshes an entity
	[UsedImplicitly]
	public class EntityProvider : IEntityQuery, IEntityEvents
	{
		// Insertion order, so iteration is stable within a session
		private readonly List<Entity> builtEntities = new();
		private readonly HashSet<Entity> builtSet = new();

		public IReadOnlyCollection<Entity> BuiltEntities => builtEntities;

		public event Action<Entity> OnEntityBuilt;
		public event Action<Entity> OnEntityUnbuilt;

		public bool IsBuilt(Entity entity)
		{
			return builtSet.Contains(entity);
		}

		public IEnumerable<T> GetBuiltComponents<T>() where T : class, IComponent
		{
			foreach (Entity entity in builtEntities) {
				if (entity.TryGet(out T component)) {
					yield return component;
				}
			}
		}

		public bool TryGetTile(Entity entity, out Tile tile)
		{
			if (entity.TryGet(out WorldLocationComponent worldLocation)) {
				tile = worldLocation.Tile;
				return tile != null;
			}
			tile = null;
			return false;
		}

		// onMap: whether the entity is on its tiles now (false while EntityTileService.Remove takes it off)
		public void UpdateBuiltState(Entity entity, bool onMap)
		{
			bool built = onMap && !entity.TryGet(out BlueprintMarkerComponent _);

			if (built && builtSet.Add(entity)) {
				builtEntities.Add(entity);
				OnEntityBuilt?.Invoke(entity);
			} else if (!built && builtSet.Remove(entity)) {
				builtEntities.Remove(entity);
				OnEntityUnbuilt?.Invoke(entity);
			}
		}
	}
}
