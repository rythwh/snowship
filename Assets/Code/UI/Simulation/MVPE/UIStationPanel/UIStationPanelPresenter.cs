using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using JetBrains.Annotations;
using Snowship.NEntity;
using Snowship.NJob;
using Snowship.NMaterial;
using Snowship.NResource;
using Snowship.NTime;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Snowship.NUI
{
	[UsedImplicitly]
	public class UIStationPanelPresenter : UIPresenter<UIStationPanelView, UIStationPanelParameters>
	{
		private readonly EntityCraftingService crafting;
		private readonly MaterialResourceBridge resourceBridge;
		private readonly JsonEntityRegistry entityDefinitions;
		private readonly TimeManager timeM;

		private readonly List<UIStationRecipeElement> recipeElements = new();
		private readonly List<UIStationFuelElement> fuelElements = new();
		private readonly Dictionary<CraftingOrder, UIStationOrderElement> orderElements = new();
		private readonly HashSet<UIStationOrderElement> openedOrderElements = new();
		private UIStationOrderElement draggedElement;
		private bool closed;

		private CraftingComponent Station => Parameters.Station;

		public UIStationPanelPresenter(
			UIStationPanelView view,
			UIStationPanelParameters parameters,
			EntityCraftingService crafting,
			MaterialResourceBridge resourceBridge,
			JsonEntityRegistry entityDefinitions,
			TimeManager timeM
		) : base(view, parameters) {
			this.crafting = crafting;
			this.resourceBridge = resourceBridge;
			this.entityDefinitions = entityDefinitions;
			this.timeM = timeM;
		}

		public override async UniTask OnCreate() {
			Entity entity = Station.Entity;
			string stationName = entity != null && entityDefinitions.TryGet(entity.DefinitionId, out JsonEntity definition) ? definition.Name : Station.DefinitionId;
			View.SetStation(entity != null ? EntitySprites.GetSprite(entity) : null, stationName);
			View.SetStationActive(Station.Active);
			View.OnActiveButtonClicked += OnActiveButtonClicked;

			IReadOnlyList<CraftingRecipe> recipes = crafting.GetRecipes(Station);
			foreach (CraftingRecipe recipe in recipes) {
				UIStationRecipeElement element = new(
					recipe,
					Ingredient(recipe.OutputId, recipe.OutputAmount),
					recipe.Inputs.Select(input => Ingredient(input.MaterialId, input.Amount)).ToList()
				);
				recipeElements.Add(element);
				element.OnAddClicked += OnAddClicked;
				await element.OpenAsync(View.RecipeList);
			}

			// Stations whose recipes burn nothing (anvil, loom...) have no fuel section
			bool burnsFuel = recipes.Any(recipe => recipe.Energy > 0);
			View.SetFuelSectionShown(burnsFuel);
			if (burnsFuel) {
				foreach (CraftingFuel fuel in crafting.Recipes.Fuels) {
					UIStationFuelElement element = new(fuel.MaterialId, Ingredient(fuel.MaterialId, 0));
					fuelElements.Add(element);
					element.OnClicked += OnFuelClicked;
					await element.OpenAsync(View.FuelList);
				}
			}

			Station.OnChanged += OnStationChanged;
			timeM.OnTimeChanged += OnTimeChanged;
			await SyncOrders();
			RefreshFuels();
		}

		public override void OnClose() {
			closed = true;
			View.OnActiveButtonClicked -= OnActiveButtonClicked;
			Station.OnChanged -= OnStationChanged;
			timeM.OnTimeChanged -= OnTimeChanged;
			foreach (UIStationRecipeElement element in recipeElements) {
				element.OnAddClicked -= OnAddClicked;
				element.Close();
			}
			foreach (UIStationFuelElement element in fuelElements) {
				element.OnClicked -= OnFuelClicked;
				element.Close();
			}
			foreach (UIStationOrderElement element in orderElements.Values) {
				CloseOrderElement(element);
			}
			recipeElements.Clear();
			fuelElements.Clear();
			orderElements.Clear();
			base.OnClose();
		}

		// The legacy resource's picture and name for a material (MAT-2)
		private UIStationIngredient Ingredient(string materialId, int amount) {
			return resourceBridge.TryGetResource(materialId, out Resource resource)
				? new UIStationIngredient(resource.image, resource.name, amount)
				: new UIStationIngredient(null, materialId, amount);
		}

		private void OnStationChanged(CraftingComponent _) {
			View.SetStationActive(Station.Active);
			RefreshFuels();
			SyncOrders().Forget();
		}

		private void OnTimeChanged(SimulationDateTime _) {
			RefreshStatuses();
		}

		private void OnActiveButtonClicked() {
			Station.SetActive(!Station.Active);
		}

		private void OnAddClicked(CraftingRecipe recipe) {
			// One craft's worth to start with
			Station.AddOrder(recipe.OutputId, ECraftMode.MakeCount, recipe.OutputAmount);
		}

		private void OnFuelClicked(string fuelId) {
			Station.SetFuel(fuelId, !Station.FuelIds.Contains(fuelId));
		}

		private void RefreshFuels() {
			foreach (UIStationFuelElement element in fuelElements) {
				element.SetBurnOrder(IndexOfFuel(element.FuelId) + 1);
			}
		}

		private int IndexOfFuel(string fuelId) {
			for (int i = 0; i < Station.FuelIds.Count; i++) {
				if (string.Equals(Station.FuelIds[i], fuelId, StringComparison.OrdinalIgnoreCase)) {
					return i;
				}
			}
			return -1;
		}

		// Makes the order rows match Station.Orders: closes rows for orders that went, opens rows for new ones, sorts them
		private async UniTask SyncOrders() {
			foreach ((CraftingOrder order, UIStationOrderElement element) in orderElements.ToList()) {
				if (!Station.Orders.Contains(order)) {
					orderElements.Remove(order);
					CloseOrderElement(element);
				}
			}
			foreach (CraftingOrder order in Station.Orders.ToList()) {
				if (orderElements.ContainsKey(order)) {
					continue;
				}
				UIStationOrderElement element = new(order, Ingredient(order.OutputId, 0));
				orderElements[order] = element;
				element.OnModeClicked += OnModeClicked;
				element.OnAmountClicked += OnAmountClicked;
				element.OnRemoveClicked += OnRemoveClicked;
				element.OnDragBegan += OnOrderDragBegan;
				element.OnDragged += OnOrderDragged;
				element.OnDragEnded += OnOrderDragEnded;
				await element.OpenAsync(View.OrderList);
				if (closed || !orderElements.ContainsValue(element)) {
					// The panel closed, or the order went, while the row was loading
					CloseOrderElement(element);
					if (closed) {
						return;
					}
					continue;
				}
				openedOrderElements.Add(element);
			}
			if (draggedElement == null) {
				for (int i = 0; i < Station.Orders.Count; i++) {
					if (orderElements.TryGetValue(Station.Orders[i], out UIStationOrderElement element) && openedOrderElements.Contains(element)) {
						element.Transform.SetSiblingIndex(i);
					}
				}
			}
			foreach (UIStationOrderElement element in openedOrderElements) {
				element.RefreshMode();
			}
			RefreshStatuses();
		}

		private void CloseOrderElement(UIStationOrderElement element) {
			element.OnModeClicked -= OnModeClicked;
			element.OnAmountClicked -= OnAmountClicked;
			element.OnRemoveClicked -= OnRemoveClicked;
			element.OnDragBegan -= OnOrderDragBegan;
			element.OnDragged -= OnOrderDragged;
			element.OnDragEnded -= OnOrderDragEnded;
			if (openedOrderElements.Remove(element)) {
				element.Close();
			}
			if (draggedElement == element) {
				draggedElement = null;
			}
		}

		// The current craft's progress, and the red tag on an order that wants more but can't be made
		private void RefreshStatuses() {
			foreach (UIStationOrderElement element in openedOrderElements) {
				CraftingOrder order = element.Order;
				float progress = -1;
				Sprite blockedSprite = null;
				string blockedName = null;
				if (order == Station.CurrentOrder && Station.CurrentJob is EntityCraftJob job) {
					progress = job.InProgress && job.Recipe.Time > 0 ? 1 - job.Progress / job.Recipe.Time : 0;
				} else if (crafting.Recipes.TryGetRecipe(order.OutputId, out CraftingRecipe recipe)
					&& order.WantsMore(crafting.GetColonyAmount(recipe.OutputId))
					&& !crafting.CanSupply(Station, recipe, out string missingInputId)) {
					if (missingInputId != null) {
						UIStationIngredient missing = Ingredient(missingInputId, 0);
						blockedSprite = missing.Sprite;
						blockedName = missing.Name;
					} else {
						blockedName = "fuel";
					}
				}
				element.SetStatus(progress, blockedSprite, blockedName);
			}
		}

		private void OnModeClicked(UIStationOrderElement element, ECraftMode mode) {
			Station.SetOrder(element.Order, mode, element.Order.Amount);
		}

		private void OnAmountClicked(UIStationOrderElement element, int delta) {
			Station.SetOrder(element.Order, element.Order.Mode, Math.Max(1, element.Order.Amount + delta));
		}

		private void OnRemoveClicked(UIStationOrderElement element) {
			Station.RemoveOrder(element.Order);
		}

		private void OnOrderDragBegan(UIStationOrderElement element, PointerEventData _) {
			draggedElement = element;
			element.SetDragging(true);
		}

		// The row takes the place of however many other rows are above the pointer
		private void OnOrderDragged(UIStationOrderElement element, PointerEventData eventData) {
			if (element != draggedElement) {
				return;
			}
			int above = 0;
			foreach (UIStationOrderElement other in openedOrderElements) {
				if (other == element) {
					continue;
				}
				RectTransform rect = (RectTransform)other.Transform;
				Vector2 centre = RectTransformUtility.WorldToScreenPoint(eventData.pressEventCamera, rect.TransformPoint(rect.rect.center));
				if (centre.y > eventData.position.y) {
					above++;
				}
			}
			element.Transform.SetSiblingIndex(above);
		}

		private void OnOrderDragEnded(UIStationOrderElement element, PointerEventData _) {
			if (element != draggedElement) {
				return;
			}
			draggedElement = null;
			element.SetDragging(false);
			int from = Station.Orders.ToList().IndexOf(element.Order);
			int to = element.Transform.GetSiblingIndex();
			if (from >= 0 && to != from) {
				Station.MoveOrder(element.Order, to - from);
			} else {
				SyncOrders().Forget();
			}
		}
	}
}
