using System;
using System.Collections.Generic;
using JetBrains.Annotations;

namespace Snowship.NEntity
{
	[UsedImplicitly]
	public class EntityRegistry
	{
		private readonly List<Entity> entities = new();
		public IReadOnlyList<Entity> Entities => entities;

		public event Action<Entity> OnEntityCreated;
		public event Action<Entity> OnEntityRemoved;

		// Only add fully-built entities, so OnEntityCreated listeners see all of their components
		public void Add(Entity entity)
		{
			if (entities.Contains(entity)) {
				throw new InvalidOperationException($"Entity {entity.Id} is already registered");
			}
			entities.Add(entity);
			OnEntityCreated?.Invoke(entity);
		}

		public void Remove(Entity entity)
		{
			if (entities.Remove(entity)) {
				OnEntityRemoved?.Invoke(entity);
			}
		}
	}
}
