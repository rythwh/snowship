using System;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Snowship.NUI
{
	public class UIStationRecipeElementComponent : UIElementComponent
	{
		[SerializeField] private Image outputImage;
		[SerializeField] private TMP_Text outputText;
		[SerializeField] private RectTransform inputList;
		// A disabled child of inputList, copied once per input
		[SerializeField] private GameObject inputTemplate;
		[SerializeField] private GameObject energyGroup;
		[SerializeField] private TMP_Text energyText;
		[SerializeField] private Button addButton;

		public event Action OnAddClicked;

		public override UniTask OnCreate() {
			addButton.onClick.AddListener(() => OnAddClicked?.Invoke());
			return UniTask.CompletedTask;
		}

		protected override void OnClose() {
			addButton.onClick.RemoveAllListeners();
		}

		public void SetOutput(Sprite sprite, string outputName, int outputAmount) {
			outputImage.sprite = sprite;
			outputText.SetText(outputAmount > 1 ? $"{outputName} x{outputAmount}" : outputName);
		}

		public void AddInput(Sprite sprite, string label) {
			GameObject input = Instantiate(inputTemplate, inputList, false);
			input.GetComponentInChildren<Image>().sprite = sprite;
			input.GetComponentInChildren<TMP_Text>().SetText(label);
			input.SetActive(true);
			// The energy stays after the inputs
			energyGroup.transform.SetAsLastSibling();
		}

		public void SetEnergy(int energy) {
			energyGroup.SetActive(energy > 0);
			energyText.SetText(energy.ToString());
		}
	}
}
