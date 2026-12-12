// Crafting panel check: presses one control of the open UIStationPanel through its real Button/drag handlers.
// Replace ACTION before running (sed): "add:Iron x2" (recipe Add), "fuel:Coal" (fuel tile), "active" (On/Off),
// "mode:0:Keep" (row 0's Make/Keep/Always), "amount:0:+" or "amount:0:-", "remove:0", "drag:2:0" (drag row 2 to the top).
var action = "ACTION";
var view = UnityEngine.Object.FindAnyObjectByType<Snowship.NUI.UIStationPanelView>();
if (view == null) return "panel not open";
var parts = action.Split(':');
System.Func<UnityEngine.Transform, string, UnityEngine.UI.Button> B = (root, name) => {
	foreach (var b in root.GetComponentsInChildren<UnityEngine.UI.Button>(true)) if (b.name == name) return b;
	return null;
};
switch (parts[0]) {
	case "add":
		foreach (UnityEngine.Transform r in view.RecipeList) {
			foreach (var t in r.GetComponentsInChildren<TMPro.TMP_Text>()) if (t.name == "Output-Text" && t.text == parts[1]) { B(r, "Add-Button").onClick.Invoke(); return "added " + parts[1]; }
		}
		return "no recipe " + parts[1];
	case "fuel":
		foreach (UnityEngine.Transform f in view.FuelList) {
			foreach (var t in f.GetComponentsInChildren<TMPro.TMP_Text>()) if (t.name == "FuelName-Text" && t.text == parts[1]) { f.GetComponent<UnityEngine.UI.Button>().onClick.Invoke(); return "toggled " + parts[1]; }
		}
		return "no fuel " + parts[1];
	case "active":
		B(view.transform, "Active-Button").onClick.Invoke();
		return "toggled active";
}
var row = view.OrderList.GetChild(int.Parse(parts[1]));
switch (parts[0]) {
	case "mode": B(row, parts[2] + "-Button").onClick.Invoke(); return "mode " + parts[2];
	case "amount": B(row, parts[2] == "+" ? "Plus-Button" : "Minus-Button").onClick.Invoke(); return "amount " + parts[2];
	case "remove": B(row, "Remove-Button").onClick.Invoke(); return "removed row " + parts[1];
	case "drag":
		var handle = row.GetComponentInChildren<Snowship.NUI.UIDragHandle>();
		var target = (UnityEngine.RectTransform)view.OrderList.GetChild(int.Parse(parts[2]));
		var ev = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
		ev.position = UnityEngine.RectTransformUtility.WorldToScreenPoint(null, row.position);
		handle.OnBeginDrag(ev);
		// Just above the target row's centre
		var centre = UnityEngine.RectTransformUtility.WorldToScreenPoint(null, target.TransformPoint(target.rect.center));
		ev.position = centre + new UnityEngine.Vector2(0, 5);
		handle.OnDrag(ev);
		int during = row.GetSiblingIndex();
		handle.OnEndDrag(ev);
		return "dragged; index during drag=" + during;
}
return "unknown action " + action;
