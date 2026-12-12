using System.Collections.Generic;
using System.Linq;
using Snowship.NMap.NTile;
using Snowship.NColonist;
using Snowship.NPath;
using Snowship.NResource;
using Snowship.NUtilities;

namespace Snowship.NJob
{
	[RegisterJob("Needs", "Food", "CollectFood")]
	public class CollectFoodJobDefinition : JobDefinition<CollectFoodJob>
	{
		public CollectFoodJobDefinition(IGroupItem group, IGroupItem subGroup, string name) : base(group, subGroup, name) {
			Returnable = false;
		}
	}

	public class CollectFoodJob : Job<CollectFoodJobDefinition>
	{
		private readonly IContainer container;
		private List<IContainer> alreadyCheckedContainers;
		private float nutritionTarget;

		private Colonist colonist;

		public CollectFoodJob(
			Tile tile,
			IContainer container,
			List<IContainer> alreadyCheckedContainers,
			float nutritionTarget
		) : base(
			tile
		) {
			this.container = container;
			this.alreadyCheckedContainers = alreadyCheckedContainers ?? new List<IContainer>();
			this.nutritionTarget = nutritionTarget;

			Description = "Finding something to eat.";
		}

		protected override void OnJobTaken() {
			base.OnJobTaken();

			colonist = Worker as Colonist; // TODO Remove cast when Humans have Job ability
			if (colonist == null) {
				Close();
				return;
			}

			if (container == null) {
				List<ResourceAmount> currentFood = Worker.Inventory.GetResourcesByClass(Resource.ResourceClassEnum.Food).ToList();
				if (currentFood.Count > 0) {
					colonist.Jobs.ForceJob(new EatJob(Worker.Tile));
				}
			} else {
				alreadyCheckedContainers.Add(container);

				List<ResourceAmount> foodInContainer = container.Inventory.GetResourcesByClass(Resource.ResourceClassEnum.Food).ToList();
				List<ResourceAmount> resourcesToEat = new();
				foreach (ResourceAmount food in foodInContainer.OrderBy(ra => ((Food)ra.Resource).nutrition)) {
					nutritionTarget -= ((Food)food.Resource).nutrition;
					// Clone: ReserveResources subtracts from the container's own ResourceAmount, which would also empty this reservation
					resourcesToEat.Add(food.Clone());
					if (nutritionTarget <= 0) {
						break;
					}
				}
				if (resourcesToEat.Count > 0) {
					container.Inventory.ReserveResources(resourcesToEat, Worker);
				}
			}
		}

		protected override void OnJobFinished() {
			base.OnJobFinished();

			// The food was reserved in the container (OnJobTaken), not in the worker's own inventory
			container?.Inventory.TakeReservedResources(Worker);

			if (nutritionTarget <= 0) {
				colonist.Jobs.ForceJob(new EatJob(Worker.Tile));
			} else {
				IContainer nextContainerToCheck = GameManager.Get<IWorldObjectQuery>()
					.GetContainersInRegion(Worker.Tile.region)
					.Where(c => !alreadyCheckedContainers.Contains(c))
					.OrderBy(c => Path.RegionBlockDistance(Worker.Tile.regionBlock, c.Tile.regionBlock, true, true, false))
					.FirstOrDefault();
				if (nextContainerToCheck == null) {
					colonist.Jobs.ForceJob(new CollectFoodJob(colonist.Tile, null, alreadyCheckedContainers, nutritionTarget));
					return;
				}
				alreadyCheckedContainers.Add(nextContainerToCheck);
				colonist.Jobs.ForceJob(new CollectFoodJob(nextContainerToCheck.Tile, nextContainerToCheck, alreadyCheckedContainers, nutritionTarget));
			}
		}
	}
}
