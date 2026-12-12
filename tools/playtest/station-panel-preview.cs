// Visual preview only: puts the station panel prefab on the simulation canvas with sample rows (no presenter)
var old = UnityEngine.GameObject.Find("PREVIEW-StationPanel");
if (old != null) UnityEngine.Object.Destroy(old);
UnityEngine.Canvas canvas = null;
foreach (var c in UnityEngine.Object.FindObjectsByType<UnityEngine.Canvas>(UnityEngine.FindObjectsSortMode.None)) {
	if (c.isRootCanvas && c.renderMode != UnityEngine.RenderMode.WorldSpace && c.gameObject.activeInHierarchy) { canvas = c; break; }
}
if (canvas == null) return "no canvas";
var bridge = Snowship.GameManager.Get<Snowship.NMaterial.MaterialResourceBridge>();
System.Func<string, UnityEngine.Sprite> S = id => bridge.TryGetResource(id, out var r) ? r.image : null;
const string F = "Assets/Prefabs/UI/Simulation/UIStationPanel/";
var panel = UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(F + "UIStationPanel.prefab"), canvas.transform, false);
panel.name = "PREVIEW-StationPanel";
var view = panel.GetComponent<Snowship.NUI.UIStationPanelView>();
view.SetStation(S("granite"), "Furnace");
view.SetStationActive(true);

var recipePrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(F + "Elements/UIStationRecipeElement.prefab");
foreach (var (id, name, n, inId, inName, energy) in new[] {
	("iron", "Iron", 2, "iron_ore", "1 Iron Ore", 50), ("gold", "Gold", 2, "gold_ore", "1 Gold Ore", 50),
	("glass", "Glass", 1, "sand", "2 Sand", 50), ("brick", "Brick", 1, "clay", "2 Clay", 30),
	("charcoal", "Charcoal", 2, "firewood", "1 Firewood", 20), ("baked_potato", "Baked Potato", 1, "potato", "1 Potato", 10),
	("mudbrick", "Mudbrick", 10, "mud", "1 Mud", 0) }) {
	var r = UnityEngine.Object.Instantiate(recipePrefab, view.RecipeList, false).GetComponent<Snowship.NUI.UIStationRecipeElementComponent>();
	r.SetOutput(S(id), name, n);
	r.AddInput(S(inId), inName);
	r.SetEnergy(energy);
}

var orderPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(F + "Elements/UIStationOrderElement.prefab");
var o1 = UnityEngine.Object.Instantiate(orderPrefab, view.OrderList, false).GetComponent<Snowship.NUI.UIStationOrderElementComponent>();
o1.SetOutput(S("iron"), "Iron"); o1.SetMode(Snowship.NEntity.ECraftMode.MakeCount, 4, "Make 4 more, then stop"); o1.SetStatus(0.6f, null, null); o1.SetDragging(false);
var o2 = UnityEngine.Object.Instantiate(orderPrefab, view.OrderList, false).GetComponent<Snowship.NUI.UIStationOrderElementComponent>();
o2.SetOutput(S("glass"), "Glass"); o2.SetMode(Snowship.NEntity.ECraftMode.KeepStock, 10, "Keep 10 in the colony"); o2.SetStatus(-1, S("sand"), "Sand"); o2.SetDragging(true);
var o3 = UnityEngine.Object.Instantiate(orderPrefab, view.OrderList, false).GetComponent<Snowship.NUI.UIStationOrderElementComponent>();
o3.SetOutput(S("baked_potato"), "Baked Potato"); o3.SetMode(Snowship.NEntity.ECraftMode.Forever, 1, "Never stop"); o3.SetStatus(-1, null, null); o3.SetDragging(false);
foreach (var b in panel.GetComponentsInChildren<UnityEngine.UI.Button>(true)) if (b.name == "Settings-Button") b.interactable = false;

var fuelPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(F + "Elements/UIStationFuelElement.prefab");
int i = 0;
foreach (var (id, name) in new[] { ("coal", "Coal"), ("wood", "Wood"), ("charcoal", "Charcoal"), ("firewood", "Firewood"), ("anthracite", "Anthracite"), ("lignite", "Lignite"), ("log", "Log"), ("cloth", "Cloth") }) {
	var f = UnityEngine.Object.Instantiate(fuelPrefab, view.FuelList, false).GetComponent<Snowship.NUI.UIStationFuelElementComponent>();
	f.SetFuel(S(id), name);
	f.SetBurnOrder(i < 2 ? i + 1 : 0);
	i++;
}
return "previewed on " + canvas.name;
