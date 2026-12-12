using System;
using Cysharp.Threading.Tasks;
using Snowship.NEntity;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Snowship.NUI
{
	public class UIStationOrderElementComponent : UIElementComponent
	{
		[SerializeField] private UIDragHandle dragHandle;
		[SerializeField] private Image outlineImage;
		[SerializeField] private Image outputImage;
		[SerializeField] private TMP_Text nameText;
		[SerializeField] private GameObject blockedTag;
		[SerializeField] private Image blockedImage;
		[SerializeField] private TMP_Text blockedText;
		[SerializeField] private GameObject progressBar;
		[SerializeField] private RectTransform progressFill;
		[SerializeField] private Button makeButton;
		[SerializeField] private Button keepButton;
		[SerializeField] private Button alwaysButton;
		[SerializeField] private GameObject amountGroup;
		[SerializeField] private Button minusButton;
		[SerializeField] private Button plusButton;
		[SerializeField] private TMP_Text amountText;
		[SerializeField] private TMP_Text explainText;
		[SerializeField] private Button settingsButton;
		[SerializeField] private Button removeButton;

		private static readonly Color Text = new(0.16f, 0.16f, 0.16f);
		private static readonly Color Muted = new(0.49f, 0.49f, 0.49f);
		private static readonly Color ModeOn = new(0.16f, 0.16f, 0.16f);
		private static readonly Color ModeOff = new(0.80f, 0.80f, 0.80f);
		private static readonly Color Dragging = new(0.18f, 0.72f, 0.30f);

		public event Action<ECraftMode> OnModeClicked;
		// +1/-1, or +10/-10 with Shift held
		public event Action<int> OnAmountClicked;
		public event Action OnRemoveClicked;
		public event Action<PointerEventData> OnDragBegan;
		public event Action<PointerEventData> OnDragged;
		public event Action<PointerEventData> OnDragEnded;

		public override UniTask OnCreate() {
			makeButton.onClick.AddListener(() => OnModeClicked?.Invoke(ECraftMode.MakeCount));
			keepButton.onClick.AddListener(() => OnModeClicked?.Invoke(ECraftMode.KeepStock));
			alwaysButton.onClick.AddListener(() => OnModeClicked?.Invoke(ECraftMode.Forever));
			minusButton.onClick.AddListener(() => OnAmountClicked?.Invoke(-Step()));
			plusButton.onClick.AddListener(() => OnAmountClicked?.Invoke(Step()));
			removeButton.onClick.AddListener(() => OnRemoveClicked?.Invoke());
			// No per-order settings yet: shown greyed (the user's choice)
			settingsButton.interactable = false;
			dragHandle.OnDragBegan += DragBegan;
			dragHandle.OnDragged += Dragged;
			dragHandle.OnDragEnded += DragEnded;
			SetDragging(false);
			return UniTask.CompletedTask;
		}

		protected override void OnClose() {
			makeButton.onClick.RemoveAllListeners();
			keepButton.onClick.RemoveAllListeners();
			alwaysButton.onClick.RemoveAllListeners();
			minusButton.onClick.RemoveAllListeners();
			plusButton.onClick.RemoveAllListeners();
			removeButton.onClick.RemoveAllListeners();
			dragHandle.OnDragBegan -= DragBegan;
			dragHandle.OnDragged -= Dragged;
			dragHandle.OnDragEnded -= DragEnded;
		}

		private static int Step() => Keyboard.current != null && Keyboard.current.shiftKey.isPressed ? 10 : 1;

		private void DragBegan(PointerEventData eventData) => OnDragBegan?.Invoke(eventData);
		private void Dragged(PointerEventData eventData) => OnDragged?.Invoke(eventData);
		private void DragEnded(PointerEventData eventData) => OnDragEnded?.Invoke(eventData);

		public void SetOutput(Sprite sprite, string outputName) {
			outputImage.sprite = sprite;
			nameText.SetText(outputName);
		}

		public void SetMode(ECraftMode mode, int amount, string explanation) {
			SetModeButton(makeButton, mode == ECraftMode.MakeCount);
			SetModeButton(keepButton, mode == ECraftMode.KeepStock);
			SetModeButton(alwaysButton, mode == ECraftMode.Forever);
			amountGroup.SetActive(mode != ECraftMode.Forever);
			amountText.SetText(amount.ToString());
			explainText.SetText(explanation);
		}

		private static void SetModeButton(Button button, bool chosen) {
			button.GetComponent<Image>().color = chosen ? ModeOn : ModeOff;
			button.GetComponentInChildren<TMP_Text>().color = chosen ? Color.white : Text;
		}

		// progress 0-1, or below 0 to hide the bar. blockedName: the missing input ("Sand", "fuel"), or null.
		public void SetStatus(float progress, Sprite blockedSprite, string blockedName) {
			progressBar.SetActive(progress >= 0);
			progressFill.anchorMax = new Vector2(Mathf.Clamp01(progress), 1);

			bool blocked = blockedName != null;
			blockedTag.SetActive(blocked);
			if (blocked) {
				blockedImage.sprite = blockedSprite;
				blockedImage.enabled = blockedSprite != null;
				blockedText.SetText($"No {blockedName}");
			}
			outputImage.color = blocked ? new Color(0.6f, 0.6f, 0.6f, 0.4f) : Color.white;
			nameText.color = blocked ? Muted : Text;
		}

		public void SetDragging(bool dragging) {
			outlineImage.color = dragging ? Dragging : Color.clear;
		}
	}
}
