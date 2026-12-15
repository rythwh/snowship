using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using Snowship.NEntity;
using Snowship.NMap.Models.Structure;
using Snowship.NMap.NTile;

namespace Snowship.NResource
{
	// What the gameplay systems need to know about the built entities in the world
	public interface IWorldObjectQuery
	{
		IEnumerable<IContainer> GetContainers();
		List<IContainer> GetContainersInRegion(Region region);
		IEnumerable<IBed> GetBeds();
		IEnumerable<ILightSource> GetLightSources();
		// Where caravans arriving in the region walk to
		List<Tile> GetTradingPostTilesInRegion(Region region);
		// Whether a built object of this build menu sub-category (entities.json) is on the tile, e.g. "Chairs"
		bool HasObjectOfSubCategory(Tile tile, string subCategory);
	}

	[UsedImplicitly]
	public class WorldObjectQuery : IWorldObjectQuery
	{
		private readonly IEntityQuery entityQuery;
		private readonly JsonEntityRegistry jsonEntityRegistry;

		public WorldObjectQuery(IEntityQuery entityQuery, JsonEntityRegistry jsonEntityRegistry)
		{
			this.entityQuery = entityQuery;
			this.jsonEntityRegistry = jsonEntityRegistry;
		}

		public IEnumerable<IContainer> GetContainers()
		{
			return entityQuery.GetBuiltComponents<ContainerComponent>();
		}

		public List<IContainer> GetContainersInRegion(Region region)
		{
			return GetContainers().Where(container => container.Tile.region == region).ToList();
		}

		public IEnumerable<IBed> GetBeds()
		{
			return entityQuery.GetBuiltComponents<BedComponent>();
		}

		public IEnumerable<ILightSource> GetLightSources()
		{
			return entityQuery.GetBuiltComponents<LightComponent>();
		}

		public List<Tile> GetTradingPostTilesInRegion(Region region)
		{
			return entityQuery.GetBuiltComponents<TradingPostComponent>()
				.Select(tradingPost => tradingPost.Tile)
				.Where(tile => tile != null && tile.region == region)
				.ToList();
		}

		public bool HasObjectOfSubCategory(Tile tile, string subCategory)
		{
			Entity entity = tile?.GetBuiltEntityAtLayer(BuildingComponent.ObjectLayer);
			return entity != null
				&& jsonEntityRegistry.TryGet(entity.DefinitionId, out JsonEntity jsonEntity)
				&& jsonEntity.SubCategory == subCategory;
		}
	}
}
