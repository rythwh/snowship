using System.Collections.Generic;

namespace Snowship.NEntity
{
	public enum ESpriteMode
	{
		// The sheet's first sprite
		Single,
		// One sprite per rotation, in sheet order (legacy objects that rotate)
		Rotations,
		// One of 47 sprites picked from the 8 neighbours with the same definition and layer (legacy bitmasking)
		Connected,
		// The sheet's stages spread over a PlantComponent's growth, first to last (legacy farms)
		Growth
	}

	public class RenderingComponent : IComponent
	{
		public ESpriteMode Mode { get; }
		public string SpritePath { get; }
		// Material id -> sheet, for entities whose look depends on the material (e.g. walls). Falls back to SpritePath.
		public IReadOnlyDictionary<string, string> MaterialSpritePaths { get; }
		public float PivotX { get; }
		public float PivotY { get; }

		public RenderingComponent(ESpriteMode mode, string spritePath, IReadOnlyDictionary<string, string> materialSpritePaths, float pivotX = 0.5f, float pivotY = 0.5f)
		{
			Mode = mode;
			SpritePath = spritePath;
			MaterialSpritePaths = materialSpritePaths ?? new Dictionary<string, string>();
			PivotX = pivotX;
			PivotY = pivotY;
		}

		public string GetSpritePath(string materialId)
		{
			if (materialId != null && MaterialSpritePaths.TryGetValue(materialId, out string path)) {
				return path;
			}
			return SpritePath;
		}
	}
}
