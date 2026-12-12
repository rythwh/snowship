using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using Newtonsoft.Json.Linq;
using Snowship.NMap;
using Snowship.NMap.NTile;
using Snowship.NMaterial;
using Snowship.NResource;
using UnityEngine;

namespace Snowship.NEntity
{
	// Turns the entities in the world into EntitiesSaveData and back (decision D5). The rest of the game can't save yet
	// (PERS-1), so nothing calls this outside the round-trip check until entity-system M7 plugs it into the game save.
	[UsedImplicitly]
	public class EntitySaveService
	{
		private readonly EntityRegistry entityRegistry;
		private readonly BlueprintBuilder blueprintBuilder;
		private readonly IEntityQuery entityQuery;
		private readonly IBlueprintJobFactory blueprintJobFactory;
		private readonly IMapQuery mapQuery;
		private readonly IResourceQuery resourceQuery;
		private readonly IMaterialProvider materialProvider;

		public EntitySaveService(
			EntityRegistry entityRegistry,
			BlueprintBuilder blueprintBuilder,
			IEntityQuery entityQuery,
			IBlueprintJobFactory blueprintJobFactory,
			IMapQuery mapQuery,
			IResourceQuery resourceQuery,
			IMaterialProvider materialProvider
		) {
			this.entityRegistry = entityRegistry;
			this.blueprintBuilder = blueprintBuilder;
			this.entityQuery = entityQuery;
			this.blueprintJobFactory = blueprintJobFactory;
			this.mapQuery = mapQuery;
			this.resourceQuery = resourceQuery;
			this.materialProvider = materialProvider;
		}

		public EntitiesSaveData Save()
		{
			EntitiesSaveData data = new();
			foreach (Entity entity in entityRegistry.Entities) {
				EntitySaveData entityData = Save(entity);
				if (entityData != null) {
					data.Entities.Add(entityData);
				} else {
					Debug.LogWarning($"Entity {entity.Id} ({entity.DefinitionId}) isn't on the map, so it wasn't saved");
				}
			}
			return data;
		}

		// Null for an entity that isn't on the map; only world entities exist so far
		public EntitySaveData Save(Entity entity)
		{
			if (!entity.TryGet(out WorldLocationComponent worldLocation) || worldLocation.Tile == null) {
				return null;
			}

			EntitySaveData data = new() {
				Id = entity.Id,
				DefinitionId = entity.DefinitionId,
				MaterialId = entity.TryGet(out MaterialComponent material) ? material.Material.Id : null,
				X = worldLocation.Tile.PositionGrid.x,
				Y = worldLocation.Tile.PositionGrid.y,
				Rotation = worldLocation.Rotation,
				Built = entityQuery.IsBuilt(entity)
			};

			foreach (IComponent component in entity.Components) {
				if (component is not ISaveableComponent saveable) {
					continue;
				}
				JObject state = saveable.SaveState();
				if (state == null) {
					continue;
				}
				data.Components ??= new Dictionary<string, JObject>();
				data.Components.Add(saveable.SaveKey, state);
			}
			return data;
		}

		// Rebuilds each entity from its definition, then applies the saved state. An entity that fails is logged and
		// skipped, so one bad entry doesn't lose the rest. Returns saved id -> new entity.
		public Dictionary<int, Entity> Load(EntitiesSaveData data)
		{
			if (data.Version > EntitiesSaveData.CurrentVersion) {
				throw new InvalidOperationException($"Entity save version {data.Version} is newer than this game ({EntitiesSaveData.CurrentVersion})");
			}

			EntityLoadContext context = new(resourceQuery, materialProvider.Registry);
			Dictionary<int, Entity> entitiesBySavedId = new();
			foreach (EntitySaveData entityData in data.Entities) {
				try {
					entitiesBySavedId.Add(entityData.Id, Load(entityData, context));
				} catch (Exception e) {
					Debug.LogError($"Couldn't load entity {entityData.Id} ({entityData.DefinitionId}) at ({entityData.X}, {entityData.Y})");
					Debug.LogException(e);
				}
			}
			return entitiesBySavedId;
		}

		private Entity Load(EntitySaveData data, EntityLoadContext context)
		{
			Map map = mapQuery.Map;
			int mapSize = map.MapData.mapSize;
			// GetTileFromPosition clamps to the map, so check the bounds here
			if (data.X < 0 || data.Y < 0 || data.X >= mapSize || data.Y >= mapSize) {
				throw new ArgumentOutOfRangeException(nameof(data), $"({data.X}, {data.Y}) is outside the map");
			}
			Tile tile = map.GetTileFromPosition(data.X, data.Y);

			Entity entity = blueprintBuilder.CreateBlueprint(entityRegistry, data.DefinitionId, data.MaterialId, tile, data.Rotation);
			try {
				if (data.Built) {
					blueprintBuilder.CompleteBuild(entity);
				}
				LoadComponentStates(entity, data, context);
			} catch {
				// Don't leave a half-loaded entity on the map
				blueprintBuilder.RemoveBlueprint(entityRegistry, entity);
				throw;
			}
			// Last, so a failure above never leaves a job behind. The job removes its blueprint if it can't be made.
			if (!data.Built) {
				blueprintJobFactory.CreateBuildJob(entity, data.MaterialId, data.Rotation);
			}
			return entity;
		}

		private static void LoadComponentStates(Entity entity, EntitySaveData data, EntityLoadContext context)
		{
			if (data.Components == null) {
				return;
			}
			HashSet<string> used = new();
			foreach (IComponent component in entity.Components) {
				if (component is ISaveableComponent saveable && data.Components.TryGetValue(saveable.SaveKey, out JObject state)) {
					saveable.LoadState(state, context);
					used.Add(saveable.SaveKey);
				}
			}
			foreach (string key in data.Components.Keys) {
				if (!used.Contains(key)) {
					Debug.LogWarning($"Entity {data.Id} ({data.DefinitionId}) has saved state for '{key}', which it no longer has");
				}
			}
		}
	}
}
