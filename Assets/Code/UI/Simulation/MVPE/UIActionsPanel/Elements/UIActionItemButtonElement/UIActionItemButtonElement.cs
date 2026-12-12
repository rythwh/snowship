using System;
using Cysharp.Threading.Tasks;
using Snowship.NResource;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Snowship.NUI
{
	public class UIActionItemButtonElement : UIElement<UIActionItemButtonElementComponent>, ITreeButton
	{
		private string itemName;
		private Sprite itemIcon;

		public bool ChildElementsActiveState { get; private set; } = false;

		private bool hasVariations = false;

		public event Action OnButtonClicked;

		public UIActionItemButtonElement(string itemName, Sprite itemIcon) {
			this.itemName = itemName;
			this.itemIcon = itemIcon;
		}

		protected override UniTask OnCreate() {
			Component.SetItemName(itemName);
			Component.SetItemIcon(itemIcon);

			Component.OnButtonClicked += OnComponentButtonClicked;

			SetChildElementsActive(ChildElementsActiveState);

			return UniTask.CompletedTask;
		}

		private void OnComponentButtonClicked(PointerEventData eventData) {
			if (eventData.button == PointerEventData.InputButton.Left) {
				OnButtonClicked?.Invoke();
			}
			SetChildElementsActive(!ChildElementsActiveState && hasVariations && eventData.button == PointerEventData.InputButton.Right);
		}

		public void SetChildSiblingChildElementsActive(ITreeButton childButtonToBeActive) {
			throw new NotImplementedException();
		}

		public void SetChildElementsActive(bool active) {
			ChildElementsActiveState = active;
			Component.SetChildElementsActive(active);
		}

		public UniTask<UIActionItemButtonElement> AddVariation(ObjectPrefab prefab, Variation variation) {
			return AddVariation(variation.name, prefab.GetBaseSpriteForVariation(variation));
		}

		// A sub-button in the row that right-click opens (legacy variations, entity materials)
		public UniTask<UIActionItemButtonElement> AddVariation(string variationName, Sprite variationIcon) {
			hasVariations = true;
			return Component.AddVariation(variationName, variationIcon);
		}

		public void SetVariation(ObjectPrefab prefab, Variation variation, UIActionItemButtonElement variationButton) {
			prefab.SetVariation(variation);
			SetVariation(prefab.selectedVariation.instanceName, prefab.GetBaseSpriteForVariation(variation), variationButton);
		}

		// Shows the picked variation on this button and closes the row
		public void SetVariation(string name, Sprite icon, UIActionItemButtonElement variationButton) {
			itemName = name;
			itemIcon = icon;

			Component.SetItemName(itemName);
			Component.SetItemIcon(itemIcon);

			// TODO Refresh Required Resources

			SetChildElementsActive(false);
			variationButton?.SetChildElementsActive(false);
		}
	}
}
