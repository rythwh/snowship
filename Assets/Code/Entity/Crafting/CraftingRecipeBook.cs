using System;
using System.Collections.Generic;
using System.Linq;
using Snowship.NMaterial;

namespace Snowship.NEntity
{
	public readonly struct CraftingAmount
	{
		public string MaterialId { get; }
		public int Amount { get; }

		public CraftingAmount(string materialId, int amount)
		{
			MaterialId = materialId;
			Amount = amount;
		}

		public override string ToString() => $"{MaterialId}:{Amount}";
	}

	// One material's Craftable trait, read for the stations that make it
	public sealed class CraftingRecipe
	{
		public string OutputId { get; }
		public int OutputAmount { get; }
		public IReadOnlyList<CraftingAmount> Inputs { get; }
		public int Energy { get; }
		public int Time { get; }
		public IReadOnlyList<string> StationIds { get; }

		public CraftingRecipe(string outputId, int outputAmount, IReadOnlyList<CraftingAmount> inputs, int energy, int time, IReadOnlyList<string> stationIds)
		{
			OutputId = outputId;
			OutputAmount = outputAmount;
			Inputs = inputs;
			Energy = energy;
			Time = time;
			StationIds = stationIds;
		}

		public bool IsMadeAt(string stationId)
		{
			return StationIds.Contains(stationId, StringComparer.OrdinalIgnoreCase);
		}
	}

	public readonly struct CraftingFuel
	{
		public string MaterialId { get; }
		public float EnergyPerUnit { get; }

		public CraftingFuel(string materialId, float energyPerUnit)
		{
			MaterialId = materialId;
			EnergyPerUnit = energyPerUnit;
		}
	}

	// Every recipe and fuel in materials.json, in file order
	public class CraftingRecipeBook
	{
		private readonly List<CraftingRecipe> recipes = new();
		private readonly Dictionary<string, CraftingRecipe> recipesByOutput = new(StringComparer.OrdinalIgnoreCase);
		private readonly List<CraftingFuel> fuels = new();
		private readonly Dictionary<string, CraftingFuel> fuelsById = new(StringComparer.OrdinalIgnoreCase);

		public IReadOnlyList<CraftingRecipe> Recipes => recipes;
		public IReadOnlyList<CraftingFuel> Fuels => fuels;

		public CraftingRecipeBook(MaterialRegistry materials)
		{
			foreach (Material material in materials.All) {
				foreach (IItemTraitBlueprint trait in material.Traits) {
					switch (trait) {
						case CraftableBlueprint craftable:
							CraftingRecipe recipe = new(
								material.Id,
								// An output of 0 in the data means one
								Math.Max(1, craftable.Output),
								craftable.MaterialsToCraft.Select(amount => new CraftingAmount(amount.Id, amount.Amount)).ToList(),
								Math.Max(0, craftable.EnergyRequired),
								craftable.Time,
								craftable.CraftWithEntities
							);
							recipes.Add(recipe);
							recipesByOutput[recipe.OutputId] = recipe;
							break;
						case FuelBlueprint fuel when fuel.EnergyPerUnit > 0:
							CraftingFuel craftingFuel = new(material.Id, fuel.EnergyPerUnit);
							fuels.Add(craftingFuel);
							fuelsById[craftingFuel.MaterialId] = craftingFuel;
							break;
					}
				}
			}
		}

		public IReadOnlyList<CraftingRecipe> GetRecipesFor(string stationId)
		{
			return recipes.Where(recipe => recipe.IsMadeAt(stationId)).ToList();
		}

		public bool TryGetRecipe(string outputId, out CraftingRecipe recipe)
		{
			return recipesByOutput.TryGetValue(outputId ?? string.Empty, out recipe);
		}

		public bool TryGetFuel(string materialId, out CraftingFuel fuel)
		{
			return fuelsById.TryGetValue(materialId ?? string.Empty, out fuel);
		}
	}
}
