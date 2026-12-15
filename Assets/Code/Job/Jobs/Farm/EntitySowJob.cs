using System;
using System.Collections.Generic;
using Snowship.NEntity;
using Snowship.NMap.NTile;
using Snowship.NResource;
using Snowship.NUtilities;

namespace Snowship.NJob
{
	// Not in the "Farm" group, so it doesn't appear as a button in the Farm menu; uses the legacy planting icon
	[RegisterJob("EntityFarm", "EntityFarm", "EntitySow", IconName = "PlantFarm")]
	public class EntitySowJobDefinition : JobDefinition<EntitySowJob>
	{
		public EntitySowJobDefinition(IGroupItem group, IGroupItem subGroup, string name) : base(group, subGroup, name) {
		}
	}

	// Sows a harvested farm field again. Made by EntityFarmService, which hears back through onEnded (true when sown).
	public class EntitySowJob : Job<EntitySowJobDefinition>
	{
		public PlantComponent Plant { get; }
		private readonly Action<EntitySowJob, bool> onEnded;

		public EntitySowJob(PlantComponent plant, Tile tile, string cropName, int workTime, IEnumerable<ResourceAmount> cost, Action<EntitySowJob, bool> onEnded) : base(tile) {
			Plant = plant;
			this.onEnded = onEnded;

			RequiredResources.AddRange(cost);
			if (workTime > 0) {
				SetTimeToWork(workTime);
				Experience = workTime;
			}

			TargetName = cropName;
			Description = $"Sowing {cropName}.";
		}

		protected override void OnJobFinished() {
			// base.OnJobFinished consumes RequiredResources (the sow cost) from the worker
			base.OnJobFinished();
			onEnded(this, true);
		}

		protected override void OnJobCancelled() {
			onEnded(this, false);
		}
	}
}
