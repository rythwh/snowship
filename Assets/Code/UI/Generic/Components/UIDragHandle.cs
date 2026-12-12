using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Snowship.NUI
{
	// Put on a graphic (raycast target) to drag something by it; the owner decides what moves
	public class UIDragHandle : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
	{
		public event Action<PointerEventData> OnDragBegan;
		public event Action<PointerEventData> OnDragged;
		public event Action<PointerEventData> OnDragEnded;

		public void OnBeginDrag(PointerEventData eventData) => OnDragBegan?.Invoke(eventData);
		public void OnDrag(PointerEventData eventData) => OnDragged?.Invoke(eventData);
		public void OnEndDrag(PointerEventData eventData) => OnDragEnded?.Invoke(eventData);
	}
}
