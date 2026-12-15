using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Snowship.NResource;
using UnityEngine;

namespace Snowship.NEntity
{
	// {"growth_time_days": 4, "sow_cost": [{"id": "WheatSeed", "amount": 1}], "harvest": [{"id": "Wheat", "min": 2, "max": 6}]}.
	// Ids are legacy resource names (decision D2). An empty or missing sow_cost is free planting.
	public class PlantFactory : IJsonComponentFactory
	{
		public EEntityComponent Id => EEntityComponent.Plant;

		private readonly IResourceQuery resourceQuery;

		public PlantFactory(IResourceQuery resourceQuery)
		{
			this.resourceQuery = resourceQuery;
		}

		public IComponent Create(JsonArgs args)
		{
			float growthTimeDays = args.GetFloatOrDefault("growth_time_days", 0);

			List<ResourceAmount> sowCost = new();
			foreach (JObject cost in Objects(args.GetArrayOrDefault("sow_cost"))) {
				if (TryGetResource(cost, out Resource resource)) {
					sowCost.Add(new ResourceAmount(resource, cost["amount"]?.Value<int>() ?? 1));
				}
			}

			List<PlantHarvest> harvest = new();
			foreach (JObject range in Objects(args.GetArrayOrDefault("harvest"))) {
				if (TryGetResource(range, out Resource resource)) {
					int min = range["min"]?.Value<int>() ?? 0;
					harvest.Add(new PlantHarvest(resource, min, range["max"]?.Value<int>() ?? min));
				}
			}

			return new PlantComponent(growthTimeDays, sowCost, harvest);
		}

		private static IEnumerable<JObject> Objects(JArray array)
		{
			if (array == null) {
				yield break;
			}
			foreach (JToken token in array) {
				if (token is JObject obj) {
					yield return obj;
				}
			}
		}

		private bool TryGetResource(JObject obj, out Resource resource)
		{
			string id = obj["id"]?.Value<string>();
			resource = System.Enum.TryParse(id, false, out EResource type) ? resourceQuery.GetResourceByEnum(type) : null;
			if (resource == null) {
				Debug.LogError($"Plant data names unknown resource '{id}'");
				return false;
			}
			return true;
		}
	}
}
