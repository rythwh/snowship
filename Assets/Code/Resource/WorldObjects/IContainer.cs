using Snowship.NMap.NTile;
using Snowship.NResource.NInventory;

namespace Snowship.NResource
{
	// Something on the map that holds resources: a legacy Container or an entity's ContainerComponent.
	// Hauling, food and clothing jobs use this, so they work with both (ENT-15).
	public interface IContainer : IInventoriable
	{
		// Where a colonist goes to use it
		Tile Tile { get; }
	}
}
