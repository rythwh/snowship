// Clicks the "Granite" button in the Wall item's material row, then left-clicks the Wall item, through the buttons' own
// click handlers (needs Use Entity System for Buildings). Reports the item label and what SelectionManager will place.
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var rowField = typeof(Snowship.NUI.UIActionItemButtonElementComponent).GetField("variationsLayoutGroup", flags);
var leftClick = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { button = UnityEngine.EventSystems.PointerEventData.InputButton.Left };
Snowship.NUI.UIActionItemButtonElementComponent wallItem = null;
foreach (var c in UnityEngine.Resources.FindObjectsOfTypeAll<Snowship.NUI.UIActionItemButtonElementComponent>()) {
	var row = (UnityEngine.UI.LayoutGroup)rowField.GetValue(c);
	if (row != null && row.transform.childCount > 0 && c.GetComponentInChildren<TMPro.TMP_Text>(true).text.EndsWith("Wall")) wallItem = c;
}
if (wallItem == null) return "No Wall item with a material row";
var wallRow = (UnityEngine.UI.LayoutGroup)rowField.GetValue(wallItem);
Snowship.NUI.UIActionItemButtonElementComponent granite = null;
foreach (UnityEngine.Transform child in wallRow.transform) {
	var c = child.GetComponent<Snowship.NUI.UIActionItemButtonElementComponent>();
	if (c != null && c.GetComponentInChildren<TMPro.TMP_Text>(true).text == "Granite") granite = c;
}
granite.OnClick(leftClick);
string label = wallItem.GetComponentInChildren<TMPro.TMP_Text>(true).text;
wallItem.OnClick(leftClick);
var sel = Snowship.GameManager.Get<Snowship.NSelection.SelectionManager>();
var p = typeof(Snowship.NSelection.SelectionManager).GetField("selectedJobParams", flags).GetValue(sel) as Snowship.NJob.EntityBuildJobParams;
string result = "label=" + label + " selected=" + (p == null ? "none" : p.JsonEntity.Id + " material=" + p.MaterialId + " preview=" + p.JobPreviewSprite?.name) + " rowOpen=" + wallRow.gameObject.activeSelf;
sel.ClearSelectedJob();
return result;
