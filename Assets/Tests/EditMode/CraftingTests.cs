using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Snowship.NEntity;
using Snowship.NMaterial;
using Snowship.NResource;
using UnityEngine;
using UnityEngine.TestTools;
using Material = Snowship.NMaterial.Material;

namespace Snowship.Tests
{
	// Crafting logic without a map: the planner, orders and the station's saved state
	public class CraftingTests
	{
		private static readonly CraftingFuel Coal = new("coal", 30);
		private static readonly CraftingFuel Wood = new("wood", 12);

		private static CraftingRecipe Recipe(int energy, params (string id, int amount)[] inputs)
		{
			return new CraftingRecipe("iron", 2, inputs.Select(input => new CraftingAmount(input.id, input.amount)).ToList(), energy, 10, new[] { "furnace" });
		}

		private static Func<string, int> Colony(params (string id, int amount)[] amounts)
		{
			Dictionary<string, int> byId = amounts.ToDictionary(amount => amount.id, amount => amount.amount);
			return id => byId.GetValueOrDefault(id);
		}

		private static string Plan(List<CraftingAmount> needed) => string.Join(",", needed);

		[Test]
		public void PlanTakesTheInputsAndBurnsFuelsInTheirOrder()
		{
			// 50 energy: the one coal gives 30, then wood at 12 each needs 2 more
			bool planned = CraftingPlanner.TryPlan(Recipe(50, ("iron_ore", 1)), new[] { Coal, Wood }, Colony(("iron_ore", 3), ("coal", 1), ("wood", 10)), out List<CraftingAmount> needed);
			Assert.That(planned, Is.True);
			Assert.That(Plan(needed), Is.EqualTo("iron_ore:1,coal:1,wood:2"));
		}

		[Test]
		public void PlanFailsWithoutTheInputsOrEnoughFuel()
		{
			Assert.That(CraftingPlanner.TryPlan(Recipe(50, ("iron_ore", 1)), new[] { Coal }, Colony(("coal", 5)), out List<CraftingAmount> noOre), Is.False);
			Assert.That(noOre, Is.Empty);
			// 1 coal + 1 wood is 42 of 50
			Assert.That(CraftingPlanner.TryPlan(Recipe(50, ("iron_ore", 1)), new[] { Coal, Wood }, Colony(("iron_ore", 1), ("coal", 1), ("wood", 1)), out List<CraftingAmount> noFuel), Is.False);
			Assert.That(noFuel, Is.Empty);
			// Energy but no fuel allowed
			Assert.That(CraftingPlanner.TryPlan(Recipe(50, ("iron_ore", 1)), Array.Empty<CraftingFuel>(), Colony(("iron_ore", 1)), out _), Is.False);
		}

		[Test]
		public void AFuelThatIsAlsoAnInputIsNotCountedTwice()
		{
			CraftingRecipe recipe = Recipe(12, ("wood", 1));
			Assert.That(CraftingPlanner.TryPlan(recipe, new[] { Wood }, Colony(("wood", 1)), out _), Is.False);
			Assert.That(CraftingPlanner.TryPlan(recipe, new[] { Wood }, Colony(("wood", 2)), out List<CraftingAmount> needed), Is.True);
			Assert.That(Plan(needed), Is.EqualTo("wood:2"));
		}

		[Test]
		public void ARecipeWithoutEnergyNeedsNoFuel()
		{
			Assert.That(CraftingPlanner.TryPlan(Recipe(0, ("log", 1)), Array.Empty<CraftingFuel>(), Colony(("log", 1)), out List<CraftingAmount> needed), Is.True);
			Assert.That(Plan(needed), Is.EqualTo("log:1"));
		}

		[Test]
		public void OrderModesDecideWhetherToCraft()
		{
			// MakeCount ignores the colony's stock
			Assert.That(new CraftingOrder("iron", ECraftMode.MakeCount, 3).WantsMore(100), Is.True);

			CraftingOrder keepTen = new("iron", ECraftMode.KeepStock, 10);
			Assert.That(keepTen.WantsMore(9), Is.True);
			Assert.That(keepTen.WantsMore(10), Is.False);

			Assert.That(new CraftingOrder("iron", ECraftMode.Forever, 0).WantsMore(1000), Is.True);
			Assert.That(new CraftingOrder("iron", ECraftMode.MakeCount, 0).WantsMore(0), Is.False);
		}

		[Test]
		public void OrdersMoveAndGo()
		{
			CraftingComponent station = new();
			CraftingOrder iron = station.AddOrder("iron", ECraftMode.KeepStock, 10);
			CraftingOrder gold = station.AddOrder("gold", ECraftMode.MakeCount, 1);
			int changes = 0;
			station.OnChanged += _ => changes++;

			station.MoveOrder(gold, -1);
			Assert.That(station.Orders, Is.EqualTo(new[] { gold, iron }));
			// Already first: nothing changes
			station.MoveOrder(gold, -5);
			station.RemoveOrder(iron);
			Assert.That(station.Orders, Is.EqualTo(new[] { gold }));
			Assert.That(changes, Is.EqualTo(2));
		}

		[Test]
		public void StationStateSurvivesSaving()
		{
			CraftingComponent station = new();
			Assert.That(station.SaveState(), Is.Null, "a new station has nothing to save");

			station.AddOrder("iron", ECraftMode.KeepStock, 10);
			station.AddOrder("gold", ECraftMode.MakeCount, 4);
			station.SetFuel("coal", true);
			station.SetFuel("wood", true);
			station.SetActive(false);
			JObject saved = station.SaveState();

			CraftingComponent loaded = new();
			loaded.LoadState(saved, new EntityLoadContext(null, null));
			Assert.That(loaded.SaveState().ToString(), Is.EqualTo(saved.ToString()));
			Assert.That(loaded.Active, Is.False);
			Assert.That(loaded.Orders.Select(order => $"{order.OutputId} {order.Mode} {order.Amount}"), Is.EqualTo(new[] { "iron KeepStock 10", "gold MakeCount 4" }));
			Assert.That(loaded.FuelIds, Is.EqualTo(new[] { "coal", "wood" }));
		}

		[Test]
		public void UnknownSavedOrdersAndFuelsAreSkipped()
		{
			MaterialRegistry materials = new(new[] {
				new Material("iron", "metals", 1, 1, 1, null, null),
				new Material("coal", "fuels", 1, 1, 1, null, null)
			});
			JObject saved = JObject.Parse(@"{
				""orders"": [
					{ ""output"": ""iron"", ""mode"": ""KeepStock"", ""amount"": 5 },
					{ ""output"": ""mithril"", ""mode"": ""Forever"", ""amount"": 0 },
					{ ""output"": ""iron"", ""mode"": ""Sometimes"", ""amount"": 1 }
				],
				""fuels"": [ ""coal"", ""unobtainium"" ]
			}");
			LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("unknown material 'mithril'"));
			LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("unknown mode 'Sometimes'"));
			LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("unknown fuel 'unobtainium'"));

			CraftingComponent loaded = new();
			loaded.LoadState(saved, new EntityLoadContext(null, materials));
			Assert.That(loaded.Orders.Select(order => order.OutputId), Is.EqualTo(new[] { "iron" }));
			Assert.That(loaded.FuelIds, Is.EqualTo(new[] { "coal" }));
		}

		[Test]
		public void MaterialIdsMapToLegacyResources()
		{
			Assert.That(MaterialResourceBridge.TryGetResourceType("baked_potato", out EResource bakedPotato) ? bakedPotato : EResource.None, Is.EqualTo(EResource.BakedPotato));
			Assert.That(MaterialResourceBridge.TryGetResourceType("small_backpack", out EResource backpack) ? backpack : EResource.None, Is.EqualTo(EResource.SmallBackpack));
			Assert.That(MaterialResourceBridge.TryGetResourceType("leaves", out EResource leaf) ? leaf : EResource.None, Is.EqualTo(EResource.Leaf));
			Assert.That(MaterialResourceBridge.TryGetResourceType("compacted_snow", out _), Is.False);
			Assert.That(MaterialResourceBridge.TryGetResourceType("none", out _), Is.False);
		}
	}
}
