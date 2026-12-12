using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Snowship.NEntity;
using UnityEngine;

namespace Snowship.NUI
{
	// One recipe in the Make list: what it makes, what it takes, and Add
	public class UIStationRecipeElement : UIElement<UIStationRecipeElementComponent>
	{
		public readonly CraftingRecipe Recipe;
		private readonly UIStationIngredient output;
		private readonly IReadOnlyList<UIStationIngredient> inputs;

		public event Action<CraftingRecipe> OnAddClicked;

		public UIStationRecipeElement(CraftingRecipe recipe, UIStationIngredient output, IReadOnlyList<UIStationIngredient> inputs) {
			Recipe = recipe;
			this.output = output;
			this.inputs = inputs;
		}

		protected override UniTask OnCreate() {
			Component.SetOutput(output.Sprite, output.Name, Recipe.OutputAmount);
			foreach (UIStationIngredient input in inputs) {
				Component.AddInput(input.Sprite, $"{input.Amount} {input.Name}");
			}
			Component.SetEnergy(Recipe.Energy);
			Component.OnAddClicked += AddClicked;
			return UniTask.CompletedTask;
		}

		protected override void OnClose() {
			Component.OnAddClicked -= AddClicked;
			base.OnClose();
		}

		private void AddClicked() {
			OnAddClicked?.Invoke(Recipe);
		}
	}

	// A material as the panel shows it: its legacy resource's picture and name
	public readonly struct UIStationIngredient
	{
		public Sprite Sprite { get; }
		public string Name { get; }
		public int Amount { get; }

		public UIStationIngredient(Sprite sprite, string name, int amount) {
			Sprite = sprite;
			Name = name;
			Amount = amount;
		}
	}
}
