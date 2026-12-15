using System;
using Snowship.NEntity;
using Snowship.NMap.NTile;
using Snowship.NUtilities;

namespace Snowship.NJob
{
	// Not in the "Farm" group, so it doesn't appear as a button in the Farm menu; uses the legacy harvest icon
	[RegisterJob("EntityFarm", "EntityFarm", "EntityHarvest", IconName = "HarvestFarm")]
	public class EntityHarvestJobDefinition : JobDefinition<EntityHarvestJob>
	{
		public EntityHarvestJobDefinition(IGroupItem group, IGroupItem subGroup, string name) : base(group, subGroup, name) {
		}
	}

	// Harvests a grown farm field: the worker gets a random amount within each of the plant's harvest ranges. Made by
	// EntityFarmService, which hears back through onEnded (true when harvested) and queues the re-sow.
	public class EntityHarvestJob : Job<EntityHarvestJobDefinition>
	{
		public PlantComponent Plant { get; }
		private readonly Action<EntityHarvestJob, bool> onEnded;

		public EntityHarvestJob(PlantComponent plant, Tile tile, string cropName, int workTime, Action<EntityHarvestJob, bool> onEnded) : base(tile) {
			Plant = plant;
			this.onEnded = onEnded;

			if (workTime > 0) {
				SetTimeToWork(workTime);
				Experience = workTime;
			}

			TargetName = cropName;
			Description = $"Harvesting {cropName}.";
		}

		protected override void OnJobFinished() {
			base.OnJobFinished();
			foreach (PlantHarvest harvest in Plant.Harvest) {
				// Max is inclusive ("Wheat 2-6" can give 6); legacy's exclusive range never gave the top amount
				int amount = Random.Range(harvest.Min, harvest.Max + 1);
				if (amount > 0) {
					Worker.Inventory.ChangeResourceAmount(harvest.Resource, amount, false);
				}
			}
			onEnded(this, true);
		}

		protected override void OnJobCancelled() {
			onEnded(this, false);
		}
	}
}
