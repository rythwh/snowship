using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using Snowship.NResource;

namespace Snowship.NEntity
{
	// Entity costs are paid with legacy Resources until inventories move to Material (MAT-2, decision D1 in docs/plans/entity-system.md).
	// This is the only place that maps ingredient ids to Resources, so the migration only has to change this class.
	[UsedImplicitly]
	public class EntityCostBridge
	{
		private readonly IResourceQuery resourceQuery;

		public EntityCostBridge(IResourceQuery resourceQuery)
		{
			this.resourceQuery = resourceQuery;
		}

		public List<ResourceAmount> ToResourceAmounts(IEnumerable<Ingredient> ingredients)
		{
			List<ResourceAmount> resourceAmounts = new();
			foreach (Ingredient ingredient in ingredients) {
				if (!Enum.TryParse(ingredient.ResourceId, false, out EResource resourceType)) {
					throw new KeyNotFoundException($"Ingredient '{ingredient.ResourceId}' is not a legacy resource name (EResource)");
				}
				resourceAmounts.Add(new ResourceAmount(resourceQuery.GetResourceByEnum(resourceType), ingredient.Amount));
			}
			return resourceAmounts;
		}
	}
}
