using Snowship.NMap.NTile;
using Snowship.NResource.NInventory;

namespace Snowship.NResource
{
	// Something on the map that holds resources (ContainerComponent), for hauling, food and clothing jobs and trade
	public interface IContainer : IInventoriable
	{
		// Where a colonist goes to use it; null once it is off the map
		Tile Tile { get; }
	}
}
