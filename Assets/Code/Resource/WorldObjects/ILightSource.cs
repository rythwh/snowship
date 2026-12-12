using Snowship.NMap.NTile;
using UnityEngine;

namespace Snowship.NResource
{
	// A legacy LightSource or an entity's LightComponent. Tiles key their light by this (ENT-15).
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
