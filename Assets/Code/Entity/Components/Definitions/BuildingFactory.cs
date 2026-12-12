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

			return new BuildingComponent(width, height, layer, blocksLight, walkable, buildable, walkSpeed);
		}
	}
}
