namespace Snowship.NEntity
{
	public class DoorFactory : IJsonComponentFactory
	{
		public EEntityComponent Id => EEntityComponent.Door;

		public IComponent Create(JsonArgs args)
		{
			return new DoorComponent(args.GetStringOrDefault("open_sprite_path", null));
		}
	}
}
