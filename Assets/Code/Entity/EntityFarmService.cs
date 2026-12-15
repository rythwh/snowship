using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using Snowship.NJob;
using Snowship.NMap.NTile;
using Snowship.NMaterial;
using Snowship.NTime;
using UnityEngine;
using VContainer.Unity;

namespace Snowship.NEntity
{
	// Runs entity farm fields (a built entity with a Building and a Plant): building a field sows it, then every game
	// minute the crop grows by its tile's light, rain and temperature (CalculateGrowthRate). A grown crop gets a
	// harvest job; a harvested field gets a sow job, but only once no field in its region is waiting to be harvested,
	// so colonists harvest first and sow after (the user's choice). Jobs aren't saved: they are queued again from the
	// plant's state after a load.
	[UsedImplicitly]
	public class EntityFarmService : IInitializable, IDisposable
	{
		private readonly IEntityQuery entityQuery;
		private readonly IEntityEvents entityEvents;
		private readonly TimeManager timeM;
		private readonly JobManager jobM;
		private readonly EntityTileService entityTileService;
		private readonly StatService statService;

		private readonly List<(Entity entity, PlantComponent plant, Tile tile)> fields = new();
		private readonly HashSet<object> regionsWaitingForHarvest = new();

		public EntityFarmService(
			IEntityQuery entityQuery,
			IEntityEvents entityEvents,
			TimeManager timeM,
			JobManager jobM,
			EntityTileService entityTileService,
			StatService statService
		)
		{
			this.entityQuery = entityQuery;
			this.entityEvents = entityEvents;
			this.timeM = timeM;
			this.jobM = jobM;
			this.entityTileService = entityTileService;
			this.statService = statService;
		}

		public void Initialize()
		{
			timeM.OnTimeChanged += OnTimeChanged;
			entityEvents.OnEntityBuilt += OnEntityBuilt;
			entityEvents.OnEntityUnbuilt += OnEntityUnbuilt;
		}

		public void Dispose()
		{
			timeM.OnTimeChanged -= OnTimeChanged;
			entityEvents.OnEntityBuilt -= OnEntityBuilt;
			entityEvents.OnEntityUnbuilt -= OnEntityUnbuilt;
		}

		// For the debug console: every growing crop is grown at once, and harvests are queued on the next minute
		public int GrowAll()
		{
			int grown = 0;
			foreach (Entity entity in entityQuery.BuiltEntities) {
				if (IsField(entity, out PlantComponent plant) && plant.Grow(plant.GrowthTarget)) {
					Redraw(entity);
					grown += 1;
				}
			}
			return grown;
		}

		private static bool IsField(Entity entity, out PlantComponent plant)
		{
			plant = null;
			return entity.TryGet(out BuildingComponent _) && entity.TryGet(out plant);
		}

		// Building the field is the first sowing. Also runs on load, where the plant's saved state
		// is applied afterwards, so only the ground changes here.
		private void OnEntityBuilt(Entity entity)
		{
			if (IsField(entity, out _) && entityQuery.TryGetTile(entity, out Tile tile)) {
				TurnDirtToMud(tile);
			}
		}

		private static void OnEntityUnbuilt(Entity entity)
		{
			if (IsField(entity, out PlantComponent plant)) {
				CancelJob(plant);
			}
		}

		private static void CancelJob(PlantComponent plant)
		{
			IJob job = plant.CurrentJob;
			plant.CurrentJob = null;
			job?.Cancel();
		}

		private void OnTimeChanged(SimulationDateTime _)
		{
			fields.Clear();
			foreach (Entity entity in entityQuery.BuiltEntities) {
				if (IsField(entity, out PlantComponent plant) && entityQuery.TryGetTile(entity, out Tile tile)) {
					fields.Add((entity, plant, tile));
				}
			}
			if (fields.Count == 0) {
				return;
			}

			// One game minute of growth each
			foreach ((Entity entity, PlantComponent plant, Tile tile) in fields) {
				if (plant.State != EPlantState.Growing) {
					continue;
				}
				Sprite before = EntitySprites.GetSprite(entity);
				plant.Grow(CalculateGrowthRate(tile));
				if (EntitySprites.GetSprite(entity) != before) {
					entityTileService.Refresh(entity);
				}
			}

			regionsWaitingForHarvest.Clear();
			foreach ((Entity _, PlantComponent plant, Tile tile) in fields) {
				if (plant.State == EPlantState.Grown && tile.region != null) {
					regionsWaitingForHarvest.Add(tile.region);
				}
			}

			foreach ((Entity entity, PlantComponent plant, Tile tile) in fields) {
				if (plant.CurrentJob != null) {
					continue;
				}
				if (plant.State == EPlantState.Grown) {
					QueueHarvest(entity, plant, tile);
				} else if (plant.State == EPlantState.Empty && (tile.region == null || !regionsWaitingForHarvest.Contains(tile.region))) {
					QueueSow(entity, plant, tile);
				}
			}
		}

		private void QueueHarvest(Entity entity, PlantComponent plant, Tile tile)
		{
			EntityHarvestJob job = new(plant, tile, GetCropName(entity, plant), 0, (j, done) => OnHarvestEnded(entity, plant, j, done));
			plant.CurrentJob = job;
			jobM.AddJob(job);
		}

		private void QueueSow(Entity entity, PlantComponent plant, Tile tile)
		{
			int workTime = statService.TryGet(entity, EStat.BuildTime, out float buildTime) ? Mathf.CeilToInt(buildTime) : 0;
			EntitySowJob job = new(plant, tile, GetCropName(entity, plant), workTime, plant.SowCost, (j, done) => OnSowEnded(entity, plant, j, done));
			plant.CurrentJob = job;
			jobM.AddJob(job);
		}

		private void OnHarvestEnded(Entity entity, PlantComponent plant, IJob job, bool harvested)
		{
			if (plant.CurrentJob != job) {
				return;
			}
			plant.CurrentJob = null;
			if (harvested) {
				plant.Harvested();
				Redraw(entity);
			}
		}

		private void OnSowEnded(Entity entity, PlantComponent plant, IJob job, bool sown)
		{
			if (plant.CurrentJob != job) {
				return;
			}
			plant.CurrentJob = null;
			if (sown) {
				plant.Sow();
				if (entityQuery.TryGetTile(entity, out Tile tile)) {
					TurnDirtToMud(tile);
				}
				Redraw(entity);
			}
		}

		private void Redraw(Entity entity)
		{
			if (entityQuery.IsBuilt(entity)) {
				entityTileService.Refresh(entity);
			}
		}

		// "Wheat" for a wheat field: its first harvest
		private static string GetCropName(Entity entity, PlantComponent plant)
		{
			return plant.Harvest.Count > 0 ? plant.Harvest[0].Resource.name : entity.DefinitionId;
		}

		// Sowing turns dirt into mud
		private static void TurnDirtToMud(Tile tile)
		{
			if (tile.tileType.classes[TileType.ClassEnum.Dirt]) {
				tile.SetTileType(TileType.GetTileTypeByEnum(TileType.TypeEnum.Mud), false, true, false);
			}
		}

		// Game minutes of growth per game minute, 0 to 1: the tile's light (none at night) times the rain and
		// temperature multipliers
		public static float CalculateGrowthRate(Tile tile)
		{
			return Mathf.Clamp01(tile.brightness * CalculatePrecipitationMultiplier(tile.GetPrecipitation()) * CalculateTemperatureMultiplier(tile.temperature));
		}

		// Best at 0.7 precipitation
		public static float CalculatePrecipitationMultiplier(float precipitation)
		{
			return Mathf.Clamp01(Mathf.Min(-2 * Mathf.Pow(precipitation - 0.7f, 2) + 1, -30 * Mathf.Pow(precipitation - 0.7f, 3) + 1));
		}

		// Full from 10 to 30 degrees, none below -5 or above 50
		public static float CalculateTemperatureMultiplier(float temperature)
		{
			return Mathf.Clamp01(Mathf.Min((temperature - 10) / 15f + 1, -((temperature - 50) / 20f)));
		}
	}
}
