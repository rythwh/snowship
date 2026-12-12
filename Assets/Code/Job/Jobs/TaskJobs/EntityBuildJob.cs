using System;
using System.Collections.Generic;
using System.Linq;
using Snowship.NEntity;
using Snowship.NMaterial;
using Snowship.NMap.NTile;
using Snowship.NResource;
using Snowship.NUtilities;
using UnityEngine;

namespace Snowship.NJob
{
	// Uses the legacy Build icon (FLOW-6)
	[RegisterJob("EntityBuild", "EntityBuild", "EntityBuild", IconName = "Build")]
	public class EntityBuildJobDefinition : JobDefinition<EntityBuildJob>
	{
		// Placement depends on the entity's layer and footprint, so the checks live in EntityBuildJobParams
		public override Func<Tile, int, bool>[] SelectionConditions { get; protected set; } = Array.Empty<Func<Tile, int, bool>>();

		public override int Layer { get; protected set; } = 100;

		public EntityBuildJobDefinition(IGroupItem group, IGroupItem subGroup, string name) : base(group, subGroup, name) {
		}
	}

	public class EntityBuildJobParams : IJobParams
	{
		public List<Func<Tile, int, bool>> SelectionConditions { get; }
		public Sprite JobPreviewSprite { get; private set; }

		public readonly JsonEntity JsonEntity;
		// Read from the definition so placement can be checked before an entity exists. Null if it has no Building data.
		private readonly BuildingComponent building;
		private readonly RenderingComponent rendering;
		private readonly MaterialOptions materialOptions;
		public int Layer => building?.Layer ?? BuildingComponent.ObjectLayer;
		public string DefaultMaterialId => materialOptions?.DefaultMaterialId;
		public int Rotation;
		// Null uses the entity's default material
		public string MaterialId { get; private set; }

		public EntityBuildJobParams(JsonEntity jsonEntity) {
			JsonEntity = jsonEntity;

			JsonEntityComponent buildingData = jsonEntity.Components.FirstOrDefault(c => c.Type == EEntityComponent.Building);
			if (buildingData?.Data != null) {
				building = (BuildingComponent)new BuildingFactory().Create(new JsonArgs(buildingData.Data));
			}
			JsonEntityComponent renderingData = jsonEntity.Components.FirstOrDefault(c => c.Type == EEntityComponent.Rendering);
			if (renderingData?.Data != null) {
				rendering = (RenderingComponent)new RenderingFactory().Create(new JsonArgs(renderingData.Data));
			}
			JsonEntityComponent materialOptionsData = jsonEntity.Components.FirstOrDefault(c => c.Type == EEntityComponent.MaterialOptions);
			if (materialOptionsData?.Data != null) {
				materialOptions = (MaterialOptions)new MaterialOptionsFactory().Create(new JsonArgs(materialOptionsData.Data));
			}

			SelectionConditions = new List<Func<Tile, int, bool>> { FootprintAllowed };
			UpdateJobPreviewSprite();
		}

		public int SetRotation(int rotation) {
			int rotationCount = rendering != null ? EntitySprites.GetRotationCount(rendering, MaterialId) : 1;
			Rotation = rotation >= rotationCount ? 0 : rotation;
			UpdateJobPreviewSprite();
			return Rotation;
		}

		// The materials the build menu offers: the listed materials in order, then the members of any allowed class. Empty without MaterialOptions.
		public List<string> GetMaterialIds(MaterialRegistry materialRegistry) {
			List<string> materialIds = new();
			if (materialOptions == null) {
				return materialIds;
			}
			foreach (string materialId in materialOptions.AllowedMaterials) {
				if (materialRegistry.TryGet(materialId, out _) && !materialIds.Contains(materialId)) {
					materialIds.Add(materialId);
				}
			}
			foreach (string classId in materialOptions.AllowedClasses) {
				foreach (NMaterial.Material material in materialRegistry.GetByClass(classId)) {
					if (!materialIds.Contains(material.Id)) {
						materialIds.Add(material.Id);
					}
				}
			}
			return materialIds;
		}

		public Sprite GetPreviewSprite(string materialId) {
			return (rendering != null ? EntitySprites.GetPreviewSprite(rendering, materialId, 0) : null) ?? JsonEntity.Icon;
		}

		public void SetMaterial(string materialId) {
			MaterialId = materialId;
			SetRotation(Rotation);
		}

		public void UpdateJobPreviewSprite() {
			JobPreviewSprite = (rendering != null ? EntitySprites.GetPreviewSprite(rendering, MaterialId, Rotation) : null) ?? JsonEntity.Icon;
		}

		// Every tile under the footprint (at the current rotation) must be free on this entity's layer
		private bool FootprintAllowed(Tile anchor, int _) {
			if (building == null) {
				return TileAllowed(anchor);
			}
			int mapSize = anchor.map.MapData.mapSize;
			foreach (Vector2Int offset in building.GetFootprint(Rotation)) {
				int x = anchor.PositionGrid.x + offset.x;
				int y = anchor.PositionGrid.y + offset.y;
				// GetTileFromPosition clamps to the map, so check the bounds here
				if (x < 0 || y < 0 || x >= mapSize || y >= mapSize) {
					return false;
				}
				if (!TileAllowed(anchor.map.GetTileFromPosition(x, y))) {
					return false;
				}
			}
			return true;
		}

		private bool TileAllowed(Tile tile) {
			return NSelection.SelectionConditions.WalkableIncludingFences(tile, Layer)
				&& NSelection.SelectionConditions.Buildable(tile, Layer)
				&& NSelection.SelectionConditions.NoPlant(tile, Layer)
				&& NSelection.SelectionConditions.NoSameLayerObject(tile, Layer)
				&& NSelection.SelectionConditions.NoSameLayerEntity(tile, Layer)
				&& NSelection.SelectionConditions.NoSameLayerJobs(tile, Layer);
		}
	}

	public class EntityBuildJob : Job<EntityBuildJobDefinition>
	{
		public JsonEntity JsonEntity { get; }
		public int Rotation { get; }
		public Entity Entity { get; private set; }

		public EntityBuildJob(Tile tile, EntityBuildJobParams args) : base(tile) {
			JsonEntity = args.JsonEntity;
			Rotation = args.Rotation;
			// Same numbering as legacy BuildJob (prefab layer), so NoSameLayerJobs sees both kinds of build job
			Layer = args.Layer;

			Description = $"Building a {JsonEntity.Name}.";
		}

		public void InitializeEntity(Entity entity) {
			Entity = entity;

			if (entity.TryGet(out RequiredResourcesComponent requiredResources)) {
				RequiredResources.AddRange(GameManager.Get<EntityCostBridge>().ToResourceAmounts(requiredResources.Needed));
			}

			if (GameManager.Get<StatService>().TryGet(entity, EStat.BuildTime, out float buildTime) && buildTime > 0) {
				int timeToWork = Mathf.CeilToInt(buildTime);
				SetTimeToWork(timeToWork);
				Experience = timeToWork;
			}

			// EntityView already draws the blueprint; the base preview would only draw the job icon over it (ENT-11)
			if (JobPreviewObject) {
				JobPreviewObject.SetActive(false);
			}
		}

		protected override void OnJobFinished() {
			base.OnJobFinished();

			if (Entity == null) {
				return;
			}
			GameManager.Get<BlueprintBuilder>().CompleteBuild(Entity);
		}

		protected override void OnJobCancelled() {
			if (Entity == null) {
				return;
			}
			GameManager.Get<BlueprintBuilder>().RemoveBlueprint(GameManager.Get<EntityRegistry>(), Entity);
			Entity = null;
		}
	}
}
