using System.Collections.Generic;
using Snowship.NMap;
using Snowship.NMap.NTile;
using Snowship.NTime;
using UnityEngine;

namespace Snowship.NResource
{
	// The legacy LightSource algorithm, shared by legacy lights and entity lights
	public static class LightCasting
	{
		// Lights every tile within radius that has a clear line to the origin. litTiles is cleared first and then holds
		// every tile given brightness, the origin included, so Clear can undo it.
		public static void Cast(ILightSource source, Tile origin, Vector3 originPosition, int radius, List<Tile> litTiles)
		{
			Clear(source, litTiles, false);
			Map map = GameManager.Get<IMapQuery>().Map;
			foreach (Tile tile in map.tiles) {
				float distance = Vector2.Distance(tile.PositionGrid, origin.PositionGrid);
				if (distance > radius) {
					continue;
				}
				float intensityAtTile = Mathf.Clamp(radius * (1f / Mathf.Pow(distance, 2f)), 0f, 1f);
				if (tile == origin) {
					tile.AddLightSourceBrightness(source, intensityAtTile);
					litTiles.Add(tile);
					continue;
				}
				// Step from the origin towards the tile; anything that blocks light on the way leaves it dark
				bool lightTile = true;
				Vector3 lightVector = originPosition;
				Vector3 step = (tile.obj.transform.position - originPosition).normalized * 0.1f;
				while ((originPosition - lightVector).magnitude <= distance) {
					Tile lightVectorTile = map.GetTileFromPosition(lightVector);
					if (lightVectorTile != origin && lightVectorTile.blocksLight) {
						lightTile = false;
						break;
					}
					lightVector += step;
				}
				if (lightTile) {
					tile.AddLightSourceBrightness(source, intensityAtTile);
					litTiles.Add(tile);
				}
			}
			UpdateMapLighting(map);
		}

		public static void Clear(ILightSource source, List<Tile> litTiles)
		{
			Clear(source, litTiles, true);
		}

		// Recast every light whose radius reaches this tile, after the tile started or stopped blocking light
		public static void RecastLightsNear(Tile tile)
		{
			IWorldObjectQuery worldObjectQuery = GameManager.Get<IWorldObjectQuery>();
			if (worldObjectQuery == null) {
				return;
			}
			foreach (ILightSource lightSource in worldObjectQuery.GetLightSources()) {
				Tile lightTile = lightSource.LightTile;
				if (lightTile != null && Vector2.Distance(tile.PositionGrid, lightTile.PositionGrid) <= lightSource.LightRadius) {
					lightSource.SetTileBrightnesses();
				}
			}
		}

		private static void Clear(ILightSource source, List<Tile> litTiles, bool updateMapLighting)
		{
			if (litTiles.Count == 0) {
				return;
			}
			foreach (Tile tile in litTiles) {
				tile.RemoveLightSourceBrightness(source);
			}
			litTiles.Clear();
			if (updateMapLighting) {
				UpdateMapLighting(GameManager.Get<IMapQuery>().Map);
			}
		}

		private static void UpdateMapLighting(Map map)
		{
			map.UpdateGlobalLighting(GameManager.Get<TimeManager>().Time.DecimalHour, true);
		}
	}
}
