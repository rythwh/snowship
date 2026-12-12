using System;
using System.Collections.Generic;
using UnityEngine;

namespace Snowship.NEntity
{
	public static class EntitySpriteLoader
	{
		private static readonly Dictionary<string, Sprite[]> sheetsByPath = new();

		// The sliced sheet in Resources.LoadAll order, the same call (and so the same indices) legacy ObjectPrefab uses
		public static IReadOnlyList<Sprite> LoadSheet(string spritePath)
		{
			if (string.IsNullOrEmpty(spritePath)) {
				return Array.Empty<Sprite>();
			}

			if (sheetsByPath.TryGetValue(spritePath, out Sprite[] sheet)) {
				return sheet;
			}

			sheet = Resources.LoadAll<Sprite>(spritePath);
			if (sheet.Length == 0) {
				Debug.LogWarning($"No sprite found at Resources path '{spritePath}'");
			}

			sheetsByPath[spritePath] = sheet;
			return sheet;
		}

		public static Sprite Load(string spritePath)
		{
			IReadOnlyList<Sprite> sheet = LoadSheet(spritePath);
			return sheet.Count > 0 ? sheet[0] : null;
		}
	}
}
