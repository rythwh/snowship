using System.Collections.Generic;
using Snowship.NResource;
using Snowship.NResource.NInventory;
using Snowship.NUtilities;

namespace Snowship.NJob
{
	[RegisterJob("Hauling", "Hauling", "TransferResources")]
	public class TransferResourcesJobDefinition : JobDefinition<TransferResourcesJob>
	{
		public TransferResourcesJobDefinition(IGroupItem group, IGroupItem subGroup, string name) : base(group, subGroup, name) {
		}
	}

	public class TransferResourcesJob : Job<TransferResourcesJobDefinition>
	{
		private readonly IContainer container;

		public TransferResourcesJob(IContainer container, List<ResourceAmount> requiredResources) : base(container.Tile) {
			this.container = container;
			RequiredResources.AddRange(requiredResources);

			Description = "Transferring resources.";
		}

		// RequiredResources is what gets transferred into the container, not consumed
		protected override void ConsumeRequiredResources() {
		}

		protected override void OnJobFinished() {
			base.OnJobFinished();

			// The container may have been removed in the meantime
			if (container?.Tile == null) {
				return;
			}
			Inventory.TransferResourcesBetweenInventories(
				Worker.Inventory,
				container.Inventory,
				RequiredResources,
				true
			);
		}
	}
}
