using Snowship.NResource;
using Snowship.NResource.NInventory;
using Snowship.NUtilities;

namespace Snowship.NJob
{
	[RegisterJob("Hauling", "Hauling", "EmptyInventory")]
	public class EmptyInventoryJobDefinition : JobDefinition<EmptyInventoryJob>
	{
		public EmptyInventoryJobDefinition(IGroupItem group, IGroupItem subGroup, string name) : base(group, subGroup, name) {
			Returnable = false;
		}
	}

	public class EmptyInventoryJob : Job<EmptyInventoryJobDefinition>
	{
		private readonly IContainer container;

		public EmptyInventoryJob(IContainer container) : base(container.Tile) {
			this.container = container;

			Description = "Emptying inventory.";
		}

		protected override void OnJobFinished() {
			base.OnJobFinished();

			// The container may have been removed in the meantime
			if (container?.Tile != null) {
				Inventory.TransferResourcesBetweenInventories(
					Worker.Inventory,
					container.Inventory,
					Worker.Inventory.resources,
					true
				);
			}
		}
	}
}
