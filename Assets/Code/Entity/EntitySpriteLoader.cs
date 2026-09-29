using System.Collections.Generic;
using UnityEngine;

namespace Snowship.NEntity
{
	public static class EntitySpriteLoader
	{
		private static readonly Dictionary<string, Sprite> spritesByPath = new();

		// Legacy object sheets are sliced into several sprites; until rotation/bitmask rendering exists (ENT-13) the first sprite is used
		public static Sprite Load(string spritePath)
		{
			if (string.IsNullOrEmpty(spritePath)) {
				return null;
			}

			if (spritesByPath.TryGetValue(spritePath, out Sprite sprite)) {
				return sprite;
			}

			Sprite[] sprites = Resources.LoadAll<Sprite>(spritePath);
			sprite = sprites.Length > 0 ? sprites[0] : null;
			if (sprite == null) {
				Debug.LogWarning($"No sprite found at Resources path '{spritePath}'");
			}

			spritesByPath[spritePath] = sprite;
			return sprite;
		}
	}
}
