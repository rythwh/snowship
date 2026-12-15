using System.Collections.Generic;
using Snowship.NMap;
using Snowship.NMap.NTile;
using UnityEngine;

namespace Snowship.NEntity
{
	// Picks which sprite of an entity's sheet to draw (ENT-13)
	public static class EntitySprites
	{
		public static Sprite GetSprite(Entity entity)
		{
			if (!entity.TryGet(out RenderingComponent rendering)) {
				return null;
			}
			string path = entity.TryGet(out DoorComponent door) && door.IsOpen && door.OpenSpritePath != null
				? door.OpenSpritePath
				: rendering.GetSpritePath(GetMaterialId(entity));
			IReadOnlyList<Sprite> sheet = EntitySpriteLoader.LoadSheet(path);
			if (sheet.Count == 0) {
				return null;
			}

			entity.TryGet(out WorldLocationComponent location);
			int index = rendering.Mode switch {
				ESpriteMode.Rotations => location?.Rotation ?? 0,
				ESpriteMode.Connected => location != null ? GetConnectedIndex(entity, location.Tile) : 0,
				ESpriteMode.Growth => entity.TryGet(out PlantComponent plant) ? plant.GetSpriteIndex(sheet.Count) : 0,
				_ => 0
			};
			return sheet[index < sheet.Count ? index : 0];
		}

		// For the placement preview, before an entity exists. A connected entity shows its unconnected sprite.
		public static Sprite GetPreviewSprite(RenderingComponent rendering, string materialId, int rotation)
		{
			IReadOnlyList<Sprite> sheet = EntitySpriteLoader.LoadSheet(rendering.GetSpritePath(materialId));
			if (sheet.Count == 0) {
				return null;
			}
			int index = rendering.Mode == ESpriteMode.Rotations ? rotation : 0;
			return sheet[index < sheet.Count ? index : 0];
		}

		public static int GetRotationCount(RenderingComponent rendering, string materialId)
		{
			return rendering.Mode == ESpriteMode.Rotations
				? Mathf.Max(1, EntitySpriteLoader.LoadSheet(rendering.GetSpritePath(materialId)).Count)
				: 1;
		}

		// Same rule as legacy object bitmasking (ResourceManager.BitSumObjects): each of the 8 neighbours holding an entity
		// of the same definition on the same layer adds its bit, and a diagonal only counts when both orthogonal
		// neighbours beside it also match. Blueprints count, so a planned wall already shows its final shape.
		private static int GetConnectedIndex(Entity entity, Tile tile)
		{
			int layer = entity.TryGet(out BuildingComponent building) ? building.Layer : BuildingComponent.ObjectLayer;
			List<Tile> surroundingTiles = tile.SurroundingTiles[EGridConnectivity.EightWay];

			int sum = 0;
			for (int i = 0; i < surroundingTiles.Count; i++) {
				if (!Matches(surroundingTiles[i], entity.DefinitionId, layer)) {
					continue;
				}
				if (Map.diagonalCheckMap.TryGetValue(i, out int[] orthogonalIndices)
					&& !(Matches(surroundingTiles[orthogonalIndices[0]], entity.DefinitionId, layer)
						&& Matches(surroundingTiles[orthogonalIndices[1]], entity.DefinitionId, layer))) {
					continue;
				}
				sum += 1 << i;
			}

			if (sum < 16) {
				return sum;
			}
			return Map.bitmaskMap.TryGetValue(sum, out int index) ? index : 0;
		}

		private static bool Matches(Tile tile, string definitionId, int layer)
		{
			return tile?.GetEntityAtLayer(layer)?.DefinitionId == definitionId;
		}

		private static string GetMaterialId(Entity entity)
		{
			return entity.TryGet(out MaterialComponent material) ? material.Material.Id : null;
		}
	}
}
