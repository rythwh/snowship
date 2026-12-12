using System.Collections.Generic;
using Snowship.NMap.NTile;
using Snowship.NResource;
using UnityEngine;

namespace Snowship.NEntity
{
	// Lights the tiles around the entity once it is built (EntityLightService casts and clears it)
	public class LightComponent : IComponent, ILightSource
	{
		public int LightRadius { get; }
		public Color LightColour { get; }

		private Entity entity;
		private readonly List<Tile> litTiles = new();

		public IReadOnlyList<Tile> LitTiles => litTiles;

		// The entity's anchor tile; null while it isn't in the world
		public Tile LightTile => entity != null && entity.TryGet(out WorldLocationComponent worldLocation) ? worldLocation.Tile : null;

		public LightComponent(int radius, Color colour)
		{
			LightRadius = radius;
			LightColour = colour;
		}

		public void SetTileBrightnesses()
		{
			Tile tile = LightTile;
			if (tile == null) {
				RemoveTileBrightnesses();
				return;
			}
			LightCasting.Cast(this, tile, tile.obj.transform.position, LightRadius, litTiles);
		}

		public void RemoveTileBrightnesses()
		{
			LightCasting.Clear(this, litTiles);
		}

		public void OnAttach(Entity entity)
		{
			this.entity = entity;
		}

		public void OnDetach()
		{
			RemoveTileBrightnesses();
			entity = null;
		}
	}
}
