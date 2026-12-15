using System;
using System.Collections.Generic;
using System.Linq;
using Snowship.NMap.NTile;
using Snowship.NMaterial;

namespace Snowship.NEntity
{
	public class BlueprintBuilder
	{
		private readonly JsonEntityLoader loader;
		private readonly IMaterialProvider materialProvider;
		private readonly CostService costService;
		private readonly LocationService locationService;
		private readonly JsonEntityRegistry objectRegistry;
		private readonly EntityTileService entityTileService;

		public BlueprintBuilder(
			JsonEntityLoader loader,
			IMaterialProvider materialProvider,
			CostService costService,
			LocationService locationService,
			JsonEntityRegistry objectRegistry,
			EntityTileService entityTileService
		) {
			this.loader = loader;
			this.materialProvider = materialProvider;
			this.costService = costService;
			this.locationService = locationService;
			this.objectRegistry = objectRegistry;
			this.entityTileService = entityTileService;
		}

		/// <param name="materialId">Only used by entities with <see cref="MaterialOptions"/>. Null picks the entity's default material.</param>
		public Entity CreateBlueprint(EntityRegistry entityRegistry, string objectId, string materialId, Tile tile, int rotation)
		{
			JsonEntity def = objectRegistry.Get(objectId);
			Entity entity = loader.BuildFromDef(def);

			if (entity.TryGet(out MaterialOptions options)) {
				Material material = ResolveMaterial(objectId, options, materialId);
				entity.AddComponent(new MaterialComponent(material));
			}

			List<Ingredient> needed = costService.ComputeFinalCost(entity);
			entity.AddComponent(new RequiredResourcesComponent(needed));
			entity.AddComponent(new BlueprintMarkerComponent());

			locationService.MoveToTile(entity, tile, rotation);

			entityRegistry.Add(entity);
			return entity;
		}

		// A blueprint becomes the built entity: by its build job when it finishes, or straight away when loaded as built
		public void CompleteBuild(Entity entity)
		{
			entity.Remove<BlueprintMarkerComponent>();
			entityTileService.Refresh(entity);
		}

		// For blueprints that are cancelled or fail to become a job, and built entities that are taken down. Despawn also
		// takes the entity off its tiles.
		public void RemoveEntity(EntityRegistry entityRegistry, Entity entity)
		{
			locationService.Despawn(entity);
			entityRegistry.Remove(entity);
		}

		private Material ResolveMaterial(string objectId, MaterialOptions options, string materialId)
		{
			// The registry is built asynchronously by MaterialProvider, so it can't be captured in the constructor
			MaterialRegistry materialRegistry = materialProvider.Registry
				?? throw new InvalidOperationException("Materials haven't finished loading");

			Material material = null;
			if (!string.IsNullOrEmpty(materialId)) {
				if (!materialRegistry.TryGet(materialId, out material)) {
					throw new KeyNotFoundException($"Unknown material '{materialId}' for object '{objectId}'");
				}
			} else if (!string.IsNullOrEmpty(options.DefaultMaterialId)) {
				materialRegistry.TryGet(options.DefaultMaterialId, out material);
			}

			if (material == null && !string.IsNullOrEmpty(options.DefaultClassId)) {
				material = materialRegistry.GetByClass(options.DefaultClassId).FirstOrDefault();
			}

			if (material == null) {
				throw new InvalidOperationException($"No usable default material for object '{objectId}'");
			}
			if (!options.IsAllowed(material)) {
				throw new InvalidOperationException($"Material '{material.Id}' not allowed for object '{objectId}'");
			}
			return material;
		}
	}
}
