using System.Collections.Generic;
using Snowship.NEntity;
using Snowship.NResource;
using Snowship.NUtilities;

namespace Snowship.NJob
{
	// Uses the legacy crafting icon
	[RegisterJob("Task", "Craft", "EntityCraft", IconName = "CreateResource")]
	public class EntityCraftJobDefinition : JobDefinition<EntityCraftJob>
	{
		public EntityCraftJobDefinition(IGroupItem group, IGroupItem subGroup, string name) : base(group, subGroup, name) {
		}
	}

	// One craft at a station: the worker fetches the inputs and fuel (RequiredResources), works the recipe's time at the
	// station, and carries the output away. Made by EntityCraftingService.
	public class EntityCraftJob : Job<EntityCraftJobDefinition>
	{
		public CraftingComponent Station { get; }
		public CraftingOrder Order { get; }
		public CraftingRecipe Recipe { get; }
		private readonly Resource output;

		public EntityCraftJob(CraftingComponent station, CraftingOrder order, CraftingRecipe recipe, Resource output, IEnumerable<ResourceAmount> required) : base(station.Tile) {
			Station = station;
			Order = order;
			Recipe = recipe;
			this.output = output;

			RequiredResources.AddRange(required);
			if (recipe.Time > 0) {
				SetTimeToWork(recipe.Time);
				Experience = recipe.Time;
			}

			TargetName = output.name;
			Description = $"Making {output.name}.";
		}

		protected override void OnJobFinished() {
			// base.OnJobFinished consumes RequiredResources from the worker
			base.OnJobFinished();

			Worker.Inventory.ChangeResourceAmount(output, Recipe.OutputAmount, false);
			Station.OnCraftEnded(this, Recipe.OutputAmount);
		}

		protected override void OnJobCancelled() {
			Station.OnCraftEnded(this, 0);
		}
	}
}
