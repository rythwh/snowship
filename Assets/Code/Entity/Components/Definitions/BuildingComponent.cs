using System;
using System.Collections.Generic;
using UnityEngine;

namespace Snowship.NEntity
{
	// Written by name in entities.json: never rename a value
	public enum EPlacementRule
	{
		// On liquid water instead of buildable ground
		OnWater,
		// Not under a roof, built or natural
		NoRoof,
		// Within SelectionConditions.SupportDistance of something that holds a roof up (rock or a wall)
		NearSupport,
		// Not where a farm field is
		NoFarm,
		// Nothing else on the tile (a roof doesn't count)
		NoObjects
	}

	public class BuildingComponent : IComponent
	{
		// A tile holds one entity per layer
		public const int RoofLayer = 0;
		public const int FloorLayer = 1;
		public const int ObjectLayer = 2;

		public int Width { get; }
		public int Height { get; }
		public int Layer { get; }
		public bool BlocksLight { get; }
		public bool Walkable { get; }
		// Whether something can be built on top; the highest built layer decides the tile's buildable
		public bool Buildable { get; }
		public float WalkSpeed { get; }
		// A floor can be built under it although it isn't walkable (fences)
		public bool FloorUnder { get; }
		// Dragging places only the edge of the area (walls, fences)
		public bool DragOutline { get; }
		// What this entity needs of its tiles beyond the rules every entity has (EntityBuildJobParams)
		public IReadOnlyList<EPlacementRule> PlacementRules { get; }

		public BuildingComponent(
			int width,
			int height,
			int layer,
			bool blocksLight,
			bool walkable,
			bool buildable,
			float walkSpeed,
			bool floorUnder = false,
			bool dragOutline = false,
			IReadOnlyList<EPlacementRule> placementRules = null
		) {
			Width = width;
			Height = height;
			Layer = layer;
			BlocksLight = blocksLight;
			Walkable = walkable;
			Buildable = buildable;
			WalkSpeed = walkSpeed;
			FloorUnder = floorUnder;
			DragOutline = dragOutline;
			PlacementRules = placementRules ?? Array.Empty<EPlacementRule>();
		}

		// From the anchor tile's centre to the footprint's centre, where the sprite is drawn
		public Vector2 GetCentreOffset(int rotation)
		{
			return rotation % 2 == 0
				? new Vector2((Width - 1) / 2f, (Height - 1) / 2f)
				: new Vector2((Height - 1) / 2f, (Width - 1) / 2f);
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
