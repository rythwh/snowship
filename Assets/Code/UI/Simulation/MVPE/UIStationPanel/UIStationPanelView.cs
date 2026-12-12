using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Snowship.NUI
{
	public class UIStationPanelView : UIView
	{
		[SerializeField] private Image stationImage;
		[SerializeField] private TMP_Text stationNameText;
		[SerializeField] private Button activeButton;
		[SerializeField] private Image activeButtonImage;
		[SerializeField] private TMP_Text activeButtonText;
		[SerializeField] private RectTransform recipeList;
		[SerializeField] private RectTransform orderList;
		[SerializeField] private RectTransform fuelList;
		[SerializeField] private GameObject fuelSection;

		private static readonly Color OnColour = new(0.18f, 0.72f, 0.30f);
		private static readonly Color OffColour = new(0.70f, 0.70f, 0.70f);

		public event Action OnActiveButtonClicked;

		public RectTransform RecipeList => recipeList;
		public RectTransform OrderList => orderList;
		public RectTransform FuelList => fuelList;

		public override void OnOpen() {
			activeButton.onClick.AddListener(() => OnActiveButtonClicked?.Invoke());
		}

		public override void OnClose() {
			activeButton.onClick.RemoveAllListeners();
		}

		public void SetStation(Sprite sprite, string stationName) {
			stationImage.sprite = sprite;
			stationImage.enabled = sprite != null;
			stationNameText.SetText(stationName);
		}

		public void SetStationActive(bool active) {
			activeButtonImage.color = active ? OnColour : OffColour;
			activeButtonText.SetText(active ? "On" : "Off");
		}

		public void SetFuelSectionShown(bool shown) {
			fuelSection.SetActive(shown);
		}
	}
}
