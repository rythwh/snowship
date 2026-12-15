using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using Snowship.NHuman;
using Snowship.NMap.NTile;
using UnityEngine;
using VContainer.Unity;

namespace Snowship.NEntity
{
	// Opens a built door while anyone (colonist or trader) is in or right next to it, and closes it shortly after they
	// leave. Opening and closing refresh the door's tile, so its light and shadows follow (Tile.PostChangeObject).
	[UsedImplicitly]
	public class EntityDoorService : IInitializable, ITickable, IDisposable
	{
		// From the door tile's centre, in tiles: someone a step away opens it before walking in
		private const float OpenDistance = 0.9f;
		// Real seconds the door stays open after the last person leaves, so it doesn't flap between steps
		private const float CloseDelay = 0.5f;

		private readonly IEntityQuery entityQuery;
		private readonly IEntityEvents entityEvents;
		private readonly IHumanQuery humanQuery;
		private readonly EntityTileService entityTileService;

		private readonly Dictionary<DoorComponent, Entity> doors = new();
		private readonly Dictionary<DoorComponent, float> lastOccupied = new();

		public EntityDoorService(IEntityQuery entityQuery, IEntityEvents entityEvents, IHumanQuery humanQuery, EntityTileService entityTileService)
		{
			this.entityQuery = entityQuery;
			this.entityEvents = entityEvents;
			this.humanQuery = humanQuery;
			this.entityTileService = entityTileService;
		}

		public void Initialize()
		{
			entityEvents.OnEntityBuilt += OnEntityBuilt;
			entityEvents.OnEntityUnbuilt += OnEntityUnbuilt;
			foreach (Entity entity in entityQuery.BuiltEntities) {
				OnEntityBuilt(entity);
			}
		}

		public void Dispose()
		{
			entityEvents.OnEntityBuilt -= OnEntityBuilt;
			entityEvents.OnEntityUnbuilt -= OnEntityUnbuilt;
		}

		private void OnEntityBuilt(Entity entity)
		{
			if (entity.TryGet(out DoorComponent door)) {
				doors[door] = entity;
			}
		}

		private void OnEntityUnbuilt(Entity entity)
		{
			if (entity.TryGet(out DoorComponent door)) {
				doors.Remove(door);
				lastOccupied.Remove(door);
				door.SetOpen(false);
			}
		}

		public void Tick()
		{
			if (doors.Count == 0) {
				return;
			}
			float now = Time.time;
			foreach ((DoorComponent door, Entity entity) in doors) {
				if (!entityQuery.TryGetTile(entity, out Tile tile)) {
					continue;
				}
				if (IsAnyoneNear(tile.PositionWorld)) {
					lastOccupied[door] = now;
				}
				bool open = lastOccupied.TryGetValue(door, out float last) && now - last < CloseDelay;
				if (door.SetOpen(open)) {
					entityTileService.Refresh(entity);
				}
			}
		}

		private bool IsAnyoneNear(Vector2 position)
		{
			foreach (Human human in humanQuery.Humans) {
				if (Vector2.Distance(human.Position, position) < OpenDistance) {
					return true;
				}
			}
			return false;
		}
	}
}
