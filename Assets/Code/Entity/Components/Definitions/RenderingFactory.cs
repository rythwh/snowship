using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Snowship.NEntity
{
	public class RenderingFactory : IJsonComponentFactory
	{
		public EEntityComponent Id => EEntityComponent.Rendering;

		public IComponent Create(JsonArgs args)
		{
			string modeName = args.GetStringOrDefault("sprite_mode", nameof(ESpriteMode.Single));
			if (!Enum.TryParse(modeName, true, out ESpriteMode mode)) {
				Debug.LogWarning($"Unknown sprite_mode '{modeName}', using {ESpriteMode.Single}");
				mode = ESpriteMode.Single;
			}

			string spritePath = args.GetStringOrDefault("sprite_path", string.Empty);

			Dictionary<string, string> materialSpritePaths = new();
			JObject materialPaths = args.GetObjectOrDefault<JObject>("material_sprite_paths");
			if (materialPaths != null) {
				foreach ((string materialId, JToken path) in materialPaths) {
					materialSpritePaths[materialId] = path.ToString();
				}
			}

			float pivotX = args.GetFloatOrDefault("pivot_x", 0.5f);
			float pivotY = args.GetFloatOrDefault("pivot_y", 0.5f);
			return new RenderingComponent(mode, spritePath, materialSpritePaths, pivotX, pivotY);
		}
	}
}
