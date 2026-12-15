namespace Snowship.NEntity
{
	public class TradingPostFactory : IJsonComponentFactory
	{
		public EEntityComponent Id => EEntityComponent.TradingPost;

		public IComponent Create(JsonArgs args)
		{
			return new TradingPostComponent();
		}
	}
}
