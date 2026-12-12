using System;
using System.Collections.Generic;
using System.Linq;

namespace Snowship.NEntity
{
	// Saved by name: never rename a value (append new ones)
	public enum ECraftMode
	{
		// Make Amount more, then the order goes
		MakeCount,
		// Craft while the colony has fewer than Amount
		KeepStock,
		// Craft whenever the inputs are there
		Forever
	}

	// What a station has been told to make. The order of a station's orders is their priority.
	public class CraftingOrder
	{
		public string OutputId { get; }
		public ECraftMode Mode { get; internal set; }
		// MakeCount: how many are still to make. KeepStock: the stock to keep. Forever: unused.
		public int Amount { get; internal set; }

		public CraftingOrder(string outputId, ECraftMode mode, int amount)
		{
			OutputId = outputId;
			Mode = mode;
			Amount = Math.Max(0, amount);
		}

		public bool WantsMore(int colonyAmount)
		{
			return Mode switch {
				ECraftMode.MakeCount => Amount > 0,
				ECraftMode.KeepStock => colonyAmount < Amount,
				ECraftMode.Forever => true,
				_ => false
			};
		}

		// True when the order is done and should go
		internal bool OnCrafted(int amountMade)
		{
			if (Mode != ECraftMode.MakeCount) {
				return false;
			}
			Amount = Math.Max(0, Amount - amountMade);
			return Amount == 0;
		}
	}

	public static class CraftingPlanner
	{
		// What one craft takes: the recipe's inputs, then fuel for its energy from the station's fuels in order
		// (the first is burnt first). False if the colony doesn't have enough of either.
		public static bool TryPlan(CraftingRecipe recipe, IEnumerable<CraftingFuel> fuels, Func<string, int> colonyAmount, out List<CraftingAmount> needed)
		{
			needed = new List<CraftingAmount>();
			Dictionary<string, int> taken = new(StringComparer.OrdinalIgnoreCase);

			int Left(string materialId) => colonyAmount(materialId) - taken.GetValueOrDefault(materialId);
			void Take(string materialId, int amount) => taken[materialId] = taken.GetValueOrDefault(materialId) + amount;

			foreach (CraftingAmount input in recipe.Inputs) {
				if (Left(input.MaterialId) < input.Amount) {
					needed.Clear();
					return false;
				}
				Take(input.MaterialId, input.Amount);
			}

			float energyLeft = recipe.Energy;
			foreach (CraftingFuel fuel in fuels) {
				if (energyLeft <= 0) {
					break;
				}
				int available = Left(fuel.MaterialId);
				if (available <= 0 || fuel.EnergyPerUnit <= 0) {
					continue;
				}
				int units = Math.Min(available, (int)Math.Ceiling(energyLeft / fuel.EnergyPerUnit));
				Take(fuel.MaterialId, units);
				energyLeft -= units * fuel.EnergyPerUnit;
			}
			if (energyLeft > 0) {
				needed.Clear();
				return false;
			}

			// One entry per material, inputs first
			foreach (string materialId in recipe.Inputs.Select(input => input.MaterialId).Concat(taken.Keys).Distinct(StringComparer.OrdinalIgnoreCase)) {
				needed.Add(new CraftingAmount(materialId, taken[materialId]));
			}
			return true;
		}
	}
}
