using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using Snowship.NJob;
using Snowship.NMap.NTile;
using UnityEngine;

namespace Snowship.NEntity
{
	// A station's orders and fuels. EntityCraftingService turns them into one EntityCraftJob at a time.
	public class CraftingComponent : ISaveableComponent
	{
		private readonly List<CraftingOrder> orders = new();
		private readonly List<string> fuelIds = new();
		private Entity entity;

		// In priority order: the first order that can be made is made next
		public IReadOnlyList<CraftingOrder> Orders => orders;
		// Fuels the station may burn, preferred first. None by default, as on legacy crafting objects.
		public IReadOnlyList<string> FuelIds => fuelIds;
		// Off: no new crafts start, and the current one is cancelled
		public bool Active { get; private set; } = true;
		// The craft being worked, and its order; null between crafts. Not saved: the next tick starts a new one.
		public IJob CurrentJob { get; private set; }
		public CraftingOrder CurrentOrder { get; private set; }

		public Entity Entity => entity;
		public string DefinitionId => entity?.DefinitionId;
		public Tile Tile => entity != null && entity.TryGet(out WorldLocationComponent worldLocation) ? worldLocation.Tile : null;

		// Orders, fuels, Active or the current craft changed
		public event Action<CraftingComponent> OnChanged;

		public CraftingOrder AddOrder(string outputId, ECraftMode mode, int amount)
		{
			CraftingOrder order = new(outputId, mode, amount);
			orders.Add(order);
			Changed();
			return order;
		}

		public void RemoveOrder(CraftingOrder order)
		{
			if (!orders.Remove(order)) {
				return;
			}
			if (order == CurrentOrder) {
				CancelCurrentJob();
			}
			Changed();
		}

		// Moves an order up (negative) or down the priority list
		public void MoveOrder(CraftingOrder order, int offset)
		{
			int index = orders.IndexOf(order);
			if (index < 0) {
				return;
			}
			int newIndex = Mathf.Clamp(index + offset, 0, orders.Count - 1);
			if (newIndex == index) {
				return;
			}
			orders.RemoveAt(index);
			orders.Insert(newIndex, order);
			Changed();
		}

		public void SetOrder(CraftingOrder order, ECraftMode mode, int amount)
		{
			if (!orders.Contains(order)) {
				return;
			}
			order.Mode = mode;
			order.Amount = Math.Max(0, amount);
			Changed();
		}

		public void SetFuel(string fuelId, bool allowed)
		{
			int index = fuelIds.FindIndex(id => string.Equals(id, fuelId, StringComparison.OrdinalIgnoreCase));
			if (allowed == index >= 0) {
				return;
			}
			if (allowed) {
				fuelIds.Add(fuelId);
			} else {
				fuelIds.RemoveAt(index);
				// The current craft may be burning it; the next tick plans again with the fuels left
				CancelCurrentJob();
			}
			Changed();
		}

		public void SetActive(bool active)
		{
			if (Active == active) {
				return;
			}
			Active = active;
			if (!active) {
				CancelCurrentJob();
			}
			Changed();
		}

		internal void StartCraft(CraftingOrder order, IJob job)
		{
			CurrentOrder = order;
			CurrentJob = job;
			Changed();
		}

		// From EntityCraftJob when it finishes (amountMade > 0) or is cancelled (0)
		internal void OnCraftEnded(IJob job, int amountMade)
		{
			if (job != CurrentJob) {
				return;
			}
			if (amountMade > 0 && CurrentOrder != null && CurrentOrder.OnCrafted(amountMade)) {
				orders.Remove(CurrentOrder);
			}
			CurrentJob = null;
			CurrentOrder = null;
			Changed();
		}

		public void CancelCurrentJob()
		{
			// Cancel calls back into OnCraftEnded
			CurrentJob?.Cancel();
			CurrentJob = null;
			CurrentOrder = null;
		}

		private void Changed()
		{
			OnChanged?.Invoke(this);
		}

		public string SaveKey => "Crafting";

		// {"active": false, "orders": [{"output": "iron", "mode": "KeepStock", "amount": 10}], "fuels": ["coal"]}.
		// "active" only when off. Null when there is nothing to save.
		public JObject SaveState()
		{
			if (Active && orders.Count == 0 && fuelIds.Count == 0) {
				return null;
			}
			JObject state = new();
			if (!Active) {
				state["active"] = false;
			}
			if (orders.Count > 0) {
				state["orders"] = new JArray(orders.Select(order => new JObject {
					["output"] = order.OutputId,
					["mode"] = order.Mode.ToString(),
					["amount"] = order.Amount
				}));
			}
			if (fuelIds.Count > 0) {
				state["fuels"] = new JArray(fuelIds);
			}
			return state;
		}

		public void LoadState(JObject state, EntityLoadContext context)
		{
			Active = state.Value<bool?>("active") ?? true;
			if (state["orders"] is JArray savedOrders) {
				foreach (JToken savedOrder in savedOrders) {
					string outputId = savedOrder.Value<string>("output");
					// An order for something the game no longer makes, or in a mode it no longer has, is dropped, not the station
					if (context.Materials != null && (outputId == null || !context.Materials.TryGet(outputId, out _))) {
						Debug.LogWarning($"Station {entity?.Id} had an order for unknown material '{outputId}' in its save; skipped");
						continue;
					}
					if (!Enum.TryParse(savedOrder.Value<string>("mode"), false, out ECraftMode mode)) {
						Debug.LogWarning($"Station {entity?.Id} had an order with unknown mode '{savedOrder.Value<string>("mode")}' in its save; skipped");
						continue;
					}
					orders.Add(new CraftingOrder(outputId, mode, savedOrder.Value<int?>("amount") ?? 0));
				}
			}
			if (state["fuels"] is JArray savedFuels) {
				foreach (string fuelId in savedFuels.Values<string>()) {
					if (context.Materials != null && (fuelId == null || !context.Materials.TryGet(fuelId, out _))) {
						Debug.LogWarning($"Station {entity?.Id} had unknown fuel '{fuelId}' in its save; skipped");
						continue;
					}
					fuelIds.Add(fuelId);
				}
			}
			Changed();
		}

		public void OnAttach(Entity entity)
		{
			this.entity = entity;
		}

		public void OnDetach()
		{
			CancelCurrentJob();
			entity = null;
		}
	}
}
