using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Snowship.NMap.NTile;
using Snowship.NResource;
using Snowship.NResource.NInventory;
using UnityEngine;

namespace Snowship.NEntity
{
	public class ContainerComponent : IComponent, IContainer, ISaveableComponent
	{
		public Inventory Inventory { get; private set; }

		private Entity entity;

		// The entity's anchor tile; null while it isn't in the world
		public Tile Tile => entity != null && entity.TryGet(out WorldLocationComponent worldLocation) ? worldLocation.Tile : null;

		// weight or volume 0 means no limit, like the legacy "Max"
		public ContainerComponent(int weight, int volume)
		{
			Inventory = new Inventory(this, weight > 0 ? weight : int.MaxValue, volume > 0 ? volume : int.MaxValue);
		}

		public string SaveKey => "Container";

		// {"resources": {"Wood": 11}}, by EResource name. Reserving takes amounts out of Inventory.resources, and
		// reservations belong to jobs (which aren't saved), so reserved amounts are saved back as plain contents.
		public JObject SaveState()
		{
			Dictionary<string, int> amounts = new();
			void Add(ResourceAmount resourceAmount)
			{
				string name = resourceAmount.Resource.type.ToString();
				amounts[name] = amounts.GetValueOrDefault(name) + resourceAmount.Amount;
			}
			foreach (ResourceAmount resourceAmount in Inventory.resources) {
				Add(resourceAmount);
			}
			foreach (ReservedResources reservedResources in Inventory.reservedResources) {
				foreach (ResourceAmount resourceAmount in reservedResources.resources) {
					Add(resourceAmount);
				}
			}
			if (amounts.Count == 0) {
				return null;
			}
			JObject resources = new();
			foreach ((string name, int amount) in amounts) {
				resources[name] = amount;
			}
			return new JObject { ["resources"] = resources };
		}

		public void LoadState(JObject state, EntityLoadContext context)
		{
			if (state["resources"] is not JObject resources) {
				return;
			}
			foreach ((string resourceName, JToken amount) in resources) {
				// A resource the game no longer has is dropped, not the whole container
				if (!Enum.TryParse(resourceName, false, out EResource resourceType)) {
					Debug.LogWarning($"Container {entity?.Id} had unknown resource '{resourceName}' in its save; skipped");
					continue;
				}
				Inventory.ChangeResourceAmount(context.Resources.GetResourceByEnum(resourceType), amount.Value<int>(), false);
			}
		}

		public void OnAttach(Entity entity)
		{
			this.entity = entity;
		}

		public void OnDetach()
		{
			if (Inventory.UsedVolume() > 0 || Inventory.UsedWeight() > 0) {
				throw new InvalidOperationException($"Trying to remove container with resources still inside.");
			}
			entity = null;
		}
	}
}
