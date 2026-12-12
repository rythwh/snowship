using System;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Snowship.NUI
{
	public class UIStationFuelElementComponent : UIElementComponent
	{
		[SerializeField] private Button button;
		[SerializeField] private Image outlineImage;
		[SerializeField] private Image fuelImage;
		[SerializeField] private TMP_Text fuelNameText;
		[SerializeField] private GameObject badge;
		[SerializeField] private TMP_Text badgeText;

		private static readonly Color OnOutline = new(0.18f, 0.72f, 0.30f);
		private static readonly Color OffOutline = new(0.78f, 0.78f, 0.78f);
		private static readonly Color OnText = new(0.16f, 0.16f, 0.16f);
		private static readonly Color OffText = new(0.49f, 0.49f, 0.49f);

		public event Action OnClicked;

		public override UniTask OnCreate() {
			button.onClick.AddListener(() => OnClicked?.Invoke());
			return UniTask.CompletedTask;
		}

		protected override void OnClose() {
			button.onClick.RemoveAllListeners();
		}

		public void SetFuel(Sprite sprite, string fuelName) {
			fuelImage.sprite = sprite;
			fuelNameText.SetText(fuelName);
		}

		public void SetBurnOrder(int burnOrder) {
			bool on = burnOrder > 0;
			outlineImage.color = on ? OnOutline : OffOutline;
			fuelImage.color = on ? Color.white : new Color(0.6f, 0.6f, 0.6f, 0.4f);
			fuelNameText.color = on ? OnText : OffText;
			badge.SetActive(on);
			badgeText.SetText(burnOrder.ToString());
		}
	}
}
