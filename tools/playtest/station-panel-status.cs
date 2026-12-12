// Crafting panel check: reports what the open UIStationPanel shows (header, recipes, orders in row order with their
// mode, amount, explanation, progress and missing input, fuels with burn order) next to the station's own state.
var view = UnityEngine.Object.FindAnyObjectByType<Snowship.NUI.UIStationPanelView>();
if (view == null) return "panel not open";
var sb = new System.Text.StringBuilder();
System.Func<UnityEngine.Transform, string, string> T = (root, name) => {
	foreach (var t in root.GetComponentsInChildren<TMPro.TMP_Text>(true)) if (t.name == name) return t.text;
	return "?";
};
System.Func<UnityEngine.Transform, string, bool> On = (root, name) => {
	foreach (var t in root.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name == name) return t.gameObject.activeSelf;
	return false;
};
sb.AppendLine("header: " + T(view.transform, "StationName-Text") + " [" + T(view.transform, "Active-Text") + "] fuelSection=" + On(view.transform, "Fuel-Section"));
sb.Append("recipes: ");
foreach (UnityEngine.Transform r in view.RecipeList) {
	var inputs = new System.Collections.Generic.List<string>();
	foreach (UnityEngine.Transform i in r.Find("InputList-Panel")) if (i.gameObject.activeSelf) inputs.Add(i.GetComponentInChildren<TMPro.TMP_Text>().text + (i.name.StartsWith("Energy") ? "e" : ""));
	sb.Append(T(r, "Output-Text") + "(" + string.Join(",", inputs) + ") ");
}
sb.AppendLine();
sb.AppendLine("orders:");
foreach (UnityEngine.Transform o in view.OrderList) {
	var c = o.GetComponent<Snowship.NUI.UIStationOrderElementComponent>();
	string mode = "";
	foreach (var b in new[] { "Make-Button", "Keep-Button", "Always-Button" }) {
		var img = o.Find("Modes-Panel/" + b).GetComponent<UnityEngine.UI.Image>();
		if (img.color.r < 0.5f) mode = b.Replace("-Button", "");
	}
	var fill = (UnityEngine.RectTransform)o.Find("Progress-Bar/Progress-Fill");
	sb.AppendLine("  " + T(o, "Name-Text") + " mode=" + mode + " amount=" + (On(o, "Amount-Panel") ? T(o, "Amount-Text") : "-") + " '" + T(o, "Explain-Text") + "'"
		+ " progress=" + (On(o, "Progress-Bar") ? fill.anchorMax.x.ToString("0.00") : "hidden") + " blocked=" + (On(o, "Blocked-Tag") ? T(o, "Blocked-Text") : "-"));
}
sb.Append("fuels: ");
foreach (UnityEngine.Transform f in view.FuelList) sb.Append(T(f, "FuelName-Text") + (On(f, "Badge") ? "#" + T(f, "Badge-Text") : "") + " ");
sb.AppendLine();
var station = Snowship.GameManager.Get<Snowship.NSelection.StationSelectionService>().SelectedStation;
if (station != null) {
	sb.AppendLine("station: active=" + station.Active + " fuels=[" + string.Join(",", station.FuelIds) + "] orders=[" + string.Join("; ", System.Linq.Enumerable.Select(station.Orders, x => x.OutputId + " " + x.Mode + " " + x.Amount)) + "]"
		+ " job=" + (station.CurrentJob != null ? station.CurrentJob.JobState.ToString() : "none"));
}
return sb.ToString();
