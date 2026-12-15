using Snowship.NMap.NTile;
using UnityEngine;

namespace Snowship.NResource
{
	// Something that lights the tiles around it (LightComponent). Tiles key their light by this.
	public interface ILightSource
	{
		Color LightColour { get; }
		// In tiles
		int LightRadius { get; }
		Tile LightTile { get; }

		// Recast the light onto the tiles around it, e.g. after something that blocks light was built or removed nearby
		void SetTileBrightnesses();
		void RemoveTileBrightnesses();
	}
}
