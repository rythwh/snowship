using System.Collections.Generic;
using System.Linq;
using Snowship.NMap.NTile;
using Snowship.NColonist;
using Snowship.NResource;
using Snowship.NUtilities;

namespace Snowship.NJob
{
	[RegisterJob("Needs", "Food", "Eat")]
	public class EatJobDefinition : JobDefinition<EatJob>
	{
		public EatJobDefinition(IGroupItem group, IGroupItem subGroup, string name) : base(group, subGroup, name) {
			Returnable = false;
		}
	}

	public class EatJob : Job<EatJobDefinition>
	{
		private NeedInstance foodNeed;

		public EatJob(Tile tile) : base(tile) {
			Description = "Eating.";
		}

		protected override void OnJobTaken() {
			base.OnJobTaken();

			foodNeed = Worker.Needs.Get(ENeed.Food);
		}

		protected override void OnJobFinished() {
			base.OnJobFinished();

			List<ResourceAmount> resourcesToEat = Worker.Inventory.resources
				.Where(r => r.Resource.classes.Contains(Resource.ResourceClassEnum.Food))
				.OrderBy(r => ((Food)r.Resource).nutrition)
				.ToList();

			float startingFoodNeedValue = foodNeed.GetValue();
			foreach (ResourceAmount ra in resourcesToEat) {
				bool stopEating = false;
				for (int i = 0; i < ra.Amount; i++) {
					if (foodNeed.GetValue() <= 0) {
						stopEating = true;
						break;
					}
					foodNeed.ChangeValue(-((Food)ra.Resource).nutrition);
					Worker.Inventory.ChangeResourceAmount(ra.Resource, -1, false);
					if (ra.Resource.type == EResource.Apple || ra.Resource.type == EResource.BakedApple) {
						Worker.Inventory.ChangeResourceAmount(GameManager.Get<IResourceQuery>().GetResourceByEnum(EResource.AppleSeed), Random.Range(1, 5), false);
					}
				}
				if (stopEating) {
					break;
				}
			}

			float amountEaten = startingFoodNeedValue - foodNeed.GetValue();
			if (amountEaten >= 15 && foodNeed.GetValue() <= -10) {
				Worker.Moods.AddMoodModifier(MoodModifierEnum.Stuffed);
			} else if (amountEaten >= 15) {
				Worker.Moods.AddMoodModifier(MoodModifierEnum.Full);
			}

			if (foodNeed.GetValue() < 0) {
				foodNeed.SetValue(0);
			}

			// They eat where they stand; nothing sends them to a chair (LIFE-12)
			IWorldObjectQuery worldObjectQuery = GameManager.Get<IWorldObjectQuery>();
			if (!worldObjectQuery.HasObjectOfSubCategory(Worker.Tile, "Chairs")) {
				Worker.Moods.AddMoodModifier(MoodModifierEnum.AteOnTheFloor);
			} else if (!Worker.Tile.SurroundingTiles[EGridConnectivity.EightWay].Any(tile => worldObjectQuery.HasObjectOfSubCategory(tile, "Tables"))) {
				Worker.Moods.AddMoodModifier(MoodModifierEnum.AteWithoutATable);
			}
		}
	}
}
