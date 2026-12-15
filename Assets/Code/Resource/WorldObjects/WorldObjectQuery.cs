using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using Snowship.NEntity;
using Snowship.NMap.Models.Structure;
using Snowship.NMap.NTile;

namespace Snowship.NResource
{
	// The containers, beds and lights in the world, legacy objects and built entities together (ENT-15).
	// The only place that merges the legacy static registries with entities, so the cutover (M5) only has to change this class.
	public interface IWorldObjectQuery
	{
		IEnumerable<IContainer> GetContainers();
		List<IContainer> GetContainersInRegion(Region region);
		IEnumerable<IBed> GetBeds();
		IEnumerable<ILightSource> GetLightSources();
		// Where caravans arriving in the region walk to: legacy trading posts and entity trading post markers
		List<Tile> GetTradingPostTilesInRegion(Region region);
	}

	[UsedImplicitly]
	public class WorldObjectQuery : IWorldObjectQuery
	{
		private readonly IEntityQuery entityQuery;

		public WorldObjectQuery(IEntityQuery entityQuery)
		{
			this.entityQuery = entityQuery;
		}

		public IEnumerable<IContainer> GetContainers()
		{
			return Container.containers.Concat<IContainer>(entityQuery.GetBuiltComponents<ContainerComponent>());
		}

		public List<IContainer> GetContainersInRegion(Region region)
		{
			return GetContainers().Where(container => container.Tile.region == region).ToList();
		}

		public IEnumerable<IBed> GetBeds()
		{
			return Bed.Beds.Concat<IBed>(entityQuery.GetBuiltComponents<BedComponent>());
		}

		public IEnumerable<ILightSource> GetLightSources()
		{
			return LightSource.lightSources.Concat<ILightSource>(entityQuery.GetBuiltComponents<LightComponent>());
		}

		public List<Tile> GetTradingPostTilesInRegion(Region region)
		{
			return TradingPost.tradingPosts.Select(tradingPost => tradingPost.zeroPointTile)
				.Concat(entityQuery.GetBuiltComponents<TradingPostComponent>().Select(tradingPost => tradingPost.Tile))
				.Where(tile => tile != null && tile.region == region)
				.ToList();
		}
	}
}
