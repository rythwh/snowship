using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using Snowship.NResource;

namespace Snowship.NMaterial
{
	// Inventories hold legacy Resources until they move to Material (MAT-2, decision D1 in docs/plans/entity-system.md).
	// This is the only place that maps a material id to a Resource (crafting recipes, outputs and fuels), so the
	// migration only has to change this class. Costs, whose ids are already EResource names, go through EntityCostBridge.
	[UsedImplicitly]
	public class MaterialResourceBridge
	{
		// Ids whose PascalCase form isn't the EResource name
		private static readonly Dictionary<string, EResource> Exceptions = new(StringComparer.OrdinalIgnoreCase) {
			{ "leaves", EResource.Leaf }
		};

		private readonly IResourceQuery resourceQuery;

		public MaterialResourceBridge(IResourceQuery resourceQuery)
		{
			this.resourceQuery = resourceQuery;
		}

		// "baked_potato" -> BakedPotato
		public static bool TryGetResourceType(string materialId, out EResource resourceType)
		{
			resourceType = EResource.None;
			if (string.IsNullOrEmpty(materialId)) {
				return false;
			}
			if (Exceptions.TryGetValue(materialId, out resourceType)) {
				return true;
			}
			string pascal = string.Concat(materialId
				.Split('_', StringSplitOptions.RemoveEmptyEntries)
				.Select(part => char.ToUpperInvariant(part[0]) + part.Substring(1)));
			return Enum.TryParse(pascal, false, out resourceType) && resourceType != EResource.None;
		}

		public bool TryGetResource(string materialId, out Resource resource)
		{
			resource = TryGetResourceType(materialId, out EResource resourceType) ? resourceQuery.GetResourceByEnum(resourceType) : null;
			return resource != null;
		}

		public Resource GetResource(string materialId)
		{
			if (!TryGetResource(materialId, out Resource resource)) {
				throw new KeyNotFoundException($"Material '{materialId}' has no legacy resource (EResource)");
			}
			return resource;
		}
	}
}
