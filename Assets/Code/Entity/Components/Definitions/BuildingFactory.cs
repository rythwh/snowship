using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace Snowship.NEntity
{
	public class BuildingFactory : IJsonComponentFactory
	{
		public EEntityComponent Id => EEntityComponent.Building;

		public IComponent Create(JsonArgs args)
		{
			int width = args.GetIntOrDefault("width", 1);
			int height = args.GetIntOrDefault("height", 1);
			int layer = args.GetIntOrDefault("layer", BuildingComponent.ObjectLayer);
			bool blocksLight = args.GetBoolOrDefault("blocks_light", false);
			bool walkable = args.GetBoolOrDefault("walkable", true);
			bool buildable = args.GetBoolOrDefault("buildable", true);
			float walkSpeed = args.GetFloatOrDefault("walk_speed", 1f);

			bool floorUnder = args.GetBoolOrDefault("floor_under", false);
			bool dragOutline = args.GetBoolOrDefault("drag_outline", false);

			List<EPlacementRule> placementRules = new();
			foreach (JToken rule in args.GetArrayOrDefault("placement") ?? new JArray()) {
				placementRules.Add((EPlacementRule)Enum.Parse(typeof(EPlacementRule), rule.Value<string>()));
			}

			return new BuildingComponent(width, height, layer, blocksLight, walkable, buildable, walkSpeed, floorUnder, dragOutline, placementRules);
		}
	}
}
