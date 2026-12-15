using Snowship.NMap.NTile;

namespace Snowship.NEntity
{
	// Marks where arriving caravans walk to (the user's choice 2026-12-12: the post is a marker; trade itself gets its own
	// plan, docs/plans/trade.md). No storage and nothing to save.
	public class TradingPostComponent : IComponent
	{
		private Entity entity;

		// The entity's anchor tile; null while it isn't in the world
		public Tile Tile => entity != null && entity.TryGet(out WorldLocationComponent location) ? location.Tile : null;

		public void OnAttach(Entity entity)
		{
			this.entity = entity;
		}

		public void OnDetach()
		{
			entity = null;
		}
	}
}
