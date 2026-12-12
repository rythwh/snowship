using System;
using Cysharp.Threading.Tasks;
using Snowship.NEntity;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Snowship.NUI
{
	// One order: drag handle, what it makes, its mode and amount with a line saying what that means, settings and remove
	public class UIStationOrderElement : UIElement<UIStationOrderElementComponent>
	{
		public readonly CraftingOrder Order;
		private readonly UIStationIngredient output;

		public Transform Transform => Component.transform;

		public event Action<UIStationOrderElement, ECraftMode> OnModeClicked;
		public event Action<UIStationOrderElement, int> OnAmountClicked;
		public event Action<UIStationOrderElement> OnRemoveClicked;
		public event Action<UIStationOrderElement, PointerEventData> OnDragBegan;
		public event Action<UIStationOrderElement, PointerEventData> OnDragged;
		public event Action<UIStationOrderElement, PointerEventData> OnDragEnded;

		public UIStationOrderElement(CraftingOrder order, UIStationIngredient output) {
			Order = order;
			this.output = output;
		}

		protected override UniTask OnCreate() {
			Component.SetOutput(output.Sprite, output.Name);
			Component.OnModeClicked += ModeClicked;
			Component.OnAmountClicked += AmountClicked;
			Component.OnRemoveClicked += RemoveClicked;
			Component.OnDragBegan += DragBegan;
			Component.OnDragged += Dragged;
			Component.OnDragEnded += DragEnded;
			RefreshMode();
			return UniTask.CompletedTask;
		}

		protected override void OnClose() {
			Component.OnModeClicked -= ModeClicked;
			Component.OnAmountClicked -= AmountClicked;
			Component.OnRemoveClicked -= RemoveClicked;
			Component.OnDragBegan -= DragBegan;
			Component.OnDragged -= Dragged;
			Component.OnDragEnded -= DragEnded;
			base.OnClose();
		}

		public void RefreshMode() {
			Component.SetMode(Order.Mode, Order.Amount, Explain(Order.Mode, Order.Amount));
		}

		public static string Explain(ECraftMode mode, int amount) {
			return mode switch {
				ECraftMode.MakeCount => $"Make {amount} more, then stop",
				ECraftMode.KeepStock => $"Keep {amount} in the colony",
				_ => "Never stop"
			};
		}

		public void SetStatus(float progress, Sprite blockedSprite, string blockedName) {
			Component.SetStatus(progress, blockedSprite, blockedName);
		}

		public void SetDragging(bool dragging) {
			Component.SetDragging(dragging);
		}

		private void ModeClicked(ECraftMode mode) => OnModeClicked?.Invoke(this, mode);
		private void AmountClicked(int delta) => OnAmountClicked?.Invoke(this, delta);
		private void RemoveClicked() => OnRemoveClicked?.Invoke(this);
		private void DragBegan(PointerEventData eventData) => OnDragBegan?.Invoke(this, eventData);
		private void Dragged(PointerEventData eventData) => OnDragged?.Invoke(this, eventData);
		private void DragEnded(PointerEventData eventData) => OnDragEnded?.Invoke(this, eventData);
	}
}
