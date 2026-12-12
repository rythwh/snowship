using System.Collections.Generic;
using Snowship.NMap.NTile;
using UnityEngine;

namespace Snowship.NResource
{
	public class LightSource : ObjectInstance, ILightSource
	{
		public static List<LightSource> lightSources = new();

		// Every tile this light brightens, its own included
		public List<Tile> litTiles = new();

		public Color LightColour => prefab.lightColour;
		public int LightRadius => prefab.maxLightDistance;
		public Tile LightTile => tile;

		public LightSource(ObjectPrefab prefab, Variation variation, Tile tile, int rotationIndex) : base(prefab, variation, tile, rotationIndex) {
			SetTileBrightnesses();
		}

		public void SetTileBrightnesses() {
			LightCasting.Cast(this, tile, obj.transform.position, prefab.maxLightDistance, litTiles);
		}

		public void RemoveTileBrightnesses() {
			LightCasting.Clear(this, litTiles);
		}
	}
}
