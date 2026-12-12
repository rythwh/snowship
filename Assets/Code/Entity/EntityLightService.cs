using System;
using JetBrains.Annotations;
using VContainer.Unity;

namespace Snowship.NEntity
{
	// Lights an entity's surroundings while it is built, as a legacy LightSource does from its constructor
	[UsedImplicitly]
	public class EntityLightService : IInitializable, IDisposable
	{
		private readonly IEntityEvents entityEvents;

		public EntityLightService(IEntityEvents entityEvents)
		{
			this.entityEvents = entityEvents;
		}

		public void Initialize()
		{
			entityEvents.OnEntityBuilt += OnEntityBuilt;
			entityEvents.OnEntityUnbuilt += OnEntityUnbuilt;
		}

		public void Dispose()
		{
			entityEvents.OnEntityBuilt -= OnEntityBuilt;
			entityEvents.OnEntityUnbuilt -= OnEntityUnbuilt;
		}

		private static void OnEntityBuilt(Entity entity)
		{
			if (entity.TryGet(out LightComponent light)) {
				light.SetTileBrightnesses();
			}
		}

		private static void OnEntityUnbuilt(Entity entity)
		{
			if (entity.TryGet(out LightComponent light)) {
				light.RemoveTileBrightnesses();
			}
		}
	}
}
