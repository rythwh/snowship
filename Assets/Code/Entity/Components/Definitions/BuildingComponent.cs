using System.Collections.Generic;
using UnityEngine;

namespace Snowship.NEntity
{
	public class BuildingComponent : IComponent
	{
		// The same integers as the legacy ObjectPrefab.layer, so entities and legacy objects share a tile's layers
		public const int RoofLayer = 0;
		public const int FloorLayer = 1;
		public const int ObjectLayer = 2;

		public int Width { get; }
		public int Height { get; }
		public int Layer { get; }
		public bool BlocksLight { get; }
		public bool Walkable { get; }
		// Whether something can be built on top; the highest built layer decides the tile's buildable (legacy rule)
		public bool Buildable { get; }
		public float WalkSpeed { get; }

		public BuildingComponent(int width, int height, int layer, bool blocksLight, bool walkable, bool buildable, float walkSpeed)
		{
			Width = width;
			Height = height;
			Layer = layer;
			BlocksLight = blocksLight;
			Walkable = walkable;
			Buildable = buildable;
			WalkSpeed = walkSpeed;
		}

		public IEnumerable<Vector2Int> GetFootprint(int rotation)
		{
			int w = rotation % 2 == 0 ? Width : Height;
			int h = rotation % 2 == 0 ? Height : Width;

			for (int y = 0; y < h; y++) {
				for (int x = 0; x < w; x++) {
					yield return new Vector2Int(x, y);
				}
			}
		}
	}
}
