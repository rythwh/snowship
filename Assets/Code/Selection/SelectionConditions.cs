using System.Linq;
using Snowship.NEntity;
using Snowship.NMap.NTile;
using Snowship.NJob;
using UnityEngine;

namespace Snowship.NSelection
{
	public static class SelectionConditions
	{
		// How far a roof reaches from what holds it up, in tiles (diagonals count as one)
		public const int SupportDistance = 5;

		public static bool Walkable(Tile tile, int _) {
			return tile.walkable;
		}

		public static bool NotWalkable(Tile tile, int _) {
			return !Walkable(tile, _);
		}

		// Walkable, or blocked only by something that can have a floor under it (a fence)
		public static bool WalkableForFloor(Tile tile, int _) {
			return tile.walkable
				|| (tile.tileType.walkable
					&& tile.GetBuiltEntityAtLayer(BuildingComponent.ObjectLayer) is { } entity
					&& entity.Get<BuildingComponent>().FloorUnder);
		}

		public static bool Buildable(Tile tile, int _) {
			return tile.buildable;
		}

		public static bool NotBuildable(Tile tile, int _) {
			return !Buildable(tile, _);
		}

		public static bool Stone(Tile tile, int _) {
			return tile.tileType.groupType == TileTypeGroup.TypeEnum.Stone;
		}

		public static bool NotStone(Tile tile, int _) {
			return !Stone(tile, _);
		}

		public static bool WaterOrIce(Tile tile, int _) {
			return tile.tileType.groupType == TileTypeGroup.TypeEnum.Water;
		}

		public static bool NeitherWaterNorIce(Tile tile, int _) {
			return !WaterOrIce(tile, _);
		}

		public static bool LiquidWater(Tile tile, int _) {
			return tile.tileType.classes[TileType.ClassEnum.LiquidWater];
		}

		public static bool NotLiquidWater(Tile tile, int _) {
			return !LiquidWater(tile, _);
		}

		public static bool NeitherStoneNorWater(Tile tile, int _) {
			return tile.tileType is not { groupType: TileTypeGroup.TypeEnum.Water or TileTypeGroup.TypeEnum.Stone };
		}

		public static bool Plant(Tile tile, int _) {
			return tile.plant != null;
		}

		public static bool NoPlant(Tile tile, int _) {
			return !Plant(tile, _);
		}

		// Farm fields, planned ones included
		public static bool Farm(Tile tile, int _) {
			return tile.GetEntityAtLayer(BuildingComponent.ObjectLayer)?.TryGet(out PlantComponent _) ?? false;
		}

		public static bool NoFarm(Tile tile, int _) {
			return !Farm(tile, _);
		}

		public static bool Roof(Tile tile, int _) {
			return tile.HasRoof();
		}

		public static bool NoRoof(Tile tile, int _) {
			return !Roof(tile, _);
		}

		// Anything built or planned on the tile, apart from a roof
		public static bool Objects(Tile tile, int _) {
			return tile.GetEntityAtLayer(BuildingComponent.FloorLayer) != null
				|| tile.GetEntityAtLayer(BuildingComponent.ObjectLayer) != null;
		}

		public static bool NoObjects(Tile tile, int _) {
			return !Objects(tile, _);
		}

		public static bool CoastalWater(Tile tile, int _) {
			return tile.CoastalWater;
		}

		public static bool Hole(Tile tile, int _) {
			return tile.tileType.groupType == TileTypeGroup.TypeEnum.Hole;
		}

		public static bool NoHole(Tile tile, int _) {
			return !Hole(tile, _);
		}

		public static bool DugPreviously(Tile tile, int _) {
			return tile.dugPreviously;
		}

		public static bool NotDugPreviously(Tile tile, int _) {
			return !DugPreviously(tile, _);
		}

		public static bool Fillable(Tile tile, int _) {
			return DugPreviously(tile, _) || Hole(tile, _) || CoastalWater(tile, _);
		}

		public static bool NoSameLayerJobs(Tile tile, int layer) {
			return GameManager.Get<JobManager>().JobAtLayerExistsAtTile(tile, layer) == null; // TODO multiTilePositions need to be accounted for?
		}

		// Built entities and blueprints both count
		public static bool NoSameLayerEntity(Tile tile, int layer) {
			return tile.GetEntityAtLayer(layer) == null;
		}

		public static bool HasJob(Tile tile, int _) {
			return GameManager.Get<JobManager>().JobsAtTile(tile) is { Count: > 0 };
		}

		// Something Remove can take down. Roofs have their own tool (RemoveRoofJob).
		public static bool RemovableEntity(Tile tile, int _) {
			return RemoveJob.GetTarget(tile) != null;
		}

		// No remove job on any tile of the entity that Remove would take down here (an entity can cover several tiles)
		public static bool NotBeingRemoved(Tile tile, int _) {
			Entity target = RemoveJob.GetTarget(tile);
			if (target == null || !target.TryGet(out OccupiedTilesComponent occupiedTiles)) {
				return true;
			}
			JobManager jobM = GameManager.Get<JobManager>();
			return occupiedTiles.Tiles.All(t => jobM.JobOfTypeExistsAtTile<RemoveJob>(t) == null);
		}

		// Rock or a wall close enough to hold a roof up
		public static bool NearSupport(Tile tile, int _) {
			int mapSize = tile.map.MapData.mapSize;
			Vector2Int position = tile.PositionGrid;
			// GetTileFromPosition clamps to the map, so stay inside it
			for (int y = Mathf.Max(0, position.y - SupportDistance); y <= Mathf.Min(mapSize - 1, position.y + SupportDistance); y++) {
				for (int x = Mathf.Max(0, position.x - SupportDistance); x <= Mathf.Min(mapSize - 1, position.x + SupportDistance); x++) {
					Tile support = tile.map.GetTileFromPosition(x, y);
					if (!support.walkable && support.blocksLight) {
						return true;
					}
				}
			}
			return false;
		}
	}
}
