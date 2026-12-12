using System.IO;
using Snowship.NUI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Snowship.NEditor
{
	// Builds the crafting station panel and its three element prefabs (approved concept v3, docs/plans/entity-system.md).
	// Re-running overwrites the prefabs in place: the paths and GUIDs, and so the Addressables entries, stay the same,
	// but any change made by hand in the prefabs is lost. Change the look here instead.
	public static class StationPanelPrefabBuilder
	{
		private const string Folder = "Assets/Prefabs/UI/Simulation/UIStationPanel";
		private const string ElementFolder = Folder + "/Elements";

		private static readonly Color Panel = Hex("DCDCDC");
		private static readonly Color Section = Hex("C8C8C8");
		private static readonly Color Row = Hex("F5F5F5");
		private static readonly Color Text = Hex("323232");
		private static readonly Color Muted = Hex("7D7D7D");
		private static readonly Color Green = Hex("2EB84D");
		private static readonly Color Red = Hex("D9443F");
		private static readonly Color Dark = Hex("292929");
		private static readonly Color ButtonGrey = Hex("CCCCCC");

		private const float SpriteCornerPixels = 20;

		private static Sprite rounded;
		private static Sprite square;
		private static TMP_FontAsset regular;
		private static TMP_FontAsset medium;
		private static TMP_FontAsset bold;

		[MenuItem("Snowship/Build Station Panel Prefabs")]
		public static void Build() {
			foreach (string icon in new[] { "flame-symbol", "gear-symbol", "grip-symbol" }) {
				MakeSingleSprite($"Assets/Resources/UI/{icon}.png");
			}

			rounded = Load<Sprite>("Assets/Resources/UI/white-round-corners.png");
			square = Load<Sprite>("Assets/Resources/UI/white-square.png");
			regular = Load<TMP_FontAsset>("Assets/Resources/Fonts/Quicksand-Regular SDF.asset");
			medium = Load<TMP_FontAsset>("Assets/Resources/Fonts/Quicksand-Medium SDF.asset");
			bold = Load<TMP_FontAsset>("Assets/Resources/Fonts/Quicksand-Bold SDF.asset");

			Directory.CreateDirectory(ElementFolder);
			Save(BuildPanel(), $"{Folder}/UIStationPanel.prefab");
			Save(BuildRecipeElement(), $"{ElementFolder}/UIStationRecipeElement.prefab");
			Save(BuildOrderElement(), $"{ElementFolder}/UIStationOrderElement.prefab");
			Save(BuildFuelElement(), $"{ElementFolder}/UIStationFuelElement.prefab");
			AssetDatabase.SaveAssets();
			Debug.Log("Station panel prefabs built in " + Folder);
		}

		// 600x560, top-left: header, then Make (1) over Fuel (3) on the left and Orders (2) full height on the right
		private static GameObject BuildPanel() {
			GameObject root = Node("UIStationPanel", null);
			RectTransform rootRect = Rect(root);
			rootRect.anchorMin = rootRect.anchorMax = rootRect.pivot = new Vector2(0, 1);
			rootRect.sizeDelta = new Vector2(600, 560);
			rootRect.anchoredPosition = new Vector2(5, -5);
			Picture(root, rounded, Panel, 10, true);
			UIStationPanelView view = root.AddComponent<UIStationPanelView>();

			Image stationImage = Picture(Place(Node("Station-Image", root), 14, -9, 32, 32), null, Color.white);
			stationImage.preserveAspect = true;
			TMP_Text stationName = Label(Place(Node("StationName-Text", root), 56, -10, 400, 30), "Station", 22, medium);

			GameObject active = PlaceRight(Node("Active-Button", root), -12, -13, 54, 24);
			Image activeImage = Picture(active, rounded, Green, 5, true);
			Button activeButton = active.AddComponent<Button>();
			activeButton.targetGraphic = activeImage;
			TMP_Text activeText = Label(Fill(Node("Active-Text", active)), "On", 16, bold, Color.white, TextAlignmentOptions.Center);

			GameObject make = Place(Node("Make-Section", root), 8, -56, 290, 304);
			Picture(make, rounded, Section, 8);
			SectionTitle(make, "1", "Make");
			RectTransform recipeList = ScrollList(make, "Recipe", 4);

			GameObject fuel = Place(Node("Fuel-Section", root), 8, -368, 290, 184);
			Picture(fuel, rounded, Section, 8);
			SectionTitle(fuel, "3", "Fuel");
			GameObject fuelGrid = Stretch(Node("FuelList-Panel", fuel), 8, 38, 8, 8);
			GridLayoutGroup grid = fuelGrid.AddComponent<GridLayoutGroup>();
			grid.cellSize = new Vector2(64, 56);
			grid.spacing = new Vector2(5, 6);
			grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
			grid.constraintCount = 4;

			GameObject orders = Place(Node("Orders-Section", root), 306, -56, 286, 496);
			Picture(orders, rounded, Section, 8);
			SectionTitle(orders, "2", "Orders");
			Label(PlaceRight(Node("TopFirst-Text", orders), -10, -10, 100, 20), "Top first", 12, regular, Muted, TextAlignmentOptions.Right);
			RectTransform orderList = ScrollList(orders, "Order", 5);

			Wire(view, ("stationImage", stationImage), ("stationNameText", stationName), ("activeButton", activeButton),
				("activeButtonImage", activeImage), ("activeButtonText", activeText), ("recipeList", recipeList),
				("orderList", orderList), ("fuelList", fuelGrid.GetComponent<RectTransform>()), ("fuelSection", fuel));
			return root;
		}

		// Icon, name (x amount), inputs and fuel energy below, Add on the right
		private static GameObject BuildRecipeElement() {
			GameObject root = Node("UIStationRecipeElement", null);
			Rect(root).sizeDelta = new Vector2(270, 42);
			Height(root, 42);
			Picture(root, rounded, Row, 6);
			UIStationRecipeElementComponent component = root.AddComponent<UIStationRecipeElementComponent>();

			Image output = Icon(PlaceMiddle(Node("Output-Image", root), 8, 0, 26, 26));
			TMP_Text outputText = Label(Place(Node("Output-Text", root), 42, -3, 170, 20), "Output", 15, medium);

			GameObject inputs = Place(Node("InputList-Panel", root), 42, -23, 170, 14);
			HorizontalLayoutGroup inputLayout = inputs.AddComponent<HorizontalLayoutGroup>();
			Flow(inputLayout, 9);

			GameObject template = Ingredient(inputs, "Input-Template", null, "1 Input");
			template.SetActive(false);
			GameObject energy = Ingredient(inputs, "Energy-Panel", Load<Sprite>("Assets/Resources/UI/flame-symbol.png"), "0");
			TMP_Text energyText = energy.GetComponentInChildren<TMP_Text>();

			Button add = SmallButton(PlaceRightMiddle(Node("Add-Button", root), -8, 0, 44, 22), Green, "Add", Color.white, 14);

			Wire(component, ("outputImage", output), ("outputText", outputText), ("inputList", inputs.GetComponent<RectTransform>()),
				("inputTemplate", template), ("energyGroup", energy), ("energyText", energyText), ("addButton", add));
			return root;
		}

		// Grip, progress, icon, name and "No X", settings and remove; Make/Keep/Always, -/amount/+, a line saying what it means
		private static GameObject BuildOrderElement() {
			GameObject root = Node("UIStationOrderElement", null);
			Rect(root).sizeDelta = new Vector2(268, 80);
			Height(root, 80);
			Image outline = Picture(root, rounded, Color.clear, 7);
			UIStationOrderElementComponent component = root.AddComponent<UIStationOrderElementComponent>();
			Picture(Stretch(Node("Background-Image", root), 2, 2, 2, 2), rounded, Row, 6);

			GameObject handle = Place(Node("Drag-Handle", root), 2, -2, 18, 76);
			Picture(handle, null, Color.clear, 1, true);
			UIDragHandle dragHandle = handle.AddComponent<UIDragHandle>();
			Icon(PlaceMiddle(Node("Grip-Image", handle), 3, -6, 12, 18), Load<Sprite>("Assets/Resources/UI/grip-symbol.png"), Hex("8C8C8C"));

			GameObject progress = Place(Node("Progress-Bar", root), 24, -6, 168, 4);
			Picture(progress, square, Section);
			GameObject fill = Node("Progress-Fill", progress);
			RectTransform fillRect = Rect(fill);
			fillRect.anchorMin = Vector2.zero;
			fillRect.anchorMax = new Vector2(0.5f, 1);
			fillRect.offsetMin = fillRect.offsetMax = Vector2.zero;
			Picture(fill, square, Green);

			Image output = Icon(Place(Node("Output-Image", root), 24, -12, 24, 24));

			GameObject title = Place(Node("Title-Panel", root), 54, -13, 160, 22);
			HorizontalLayoutGroup titleLayout = title.AddComponent<HorizontalLayoutGroup>();
			Flow(titleLayout, 8);
			TMP_Text name = Label(Node("Name-Text", title), "Output", 15, medium);
			name.overflowMode = TextOverflowModes.Ellipsis;

			GameObject blocked = Node("Blocked-Tag", title);
			Picture(blocked, rounded, Hex("FBE4E3"), 4);
			HorizontalLayoutGroup blockedLayout = blocked.AddComponent<HorizontalLayoutGroup>();
			Flow(blockedLayout, 3);
			blockedLayout.padding = new RectOffset(5, 5, 2, 2);
			Image blockedImage = Icon(Node("Blocked-Image", blocked));
			Size(blockedImage.gameObject, 13, 13);
			TMP_Text blockedText = Label(Node("Blocked-Text", blocked), "No input", 12, regular, Red);

			Button settings = IconButton(PlaceRight(Node("Settings-Button", root), -36, -8, 24, 24), ButtonGrey,
				Load<Sprite>("Assets/Resources/UI/gear-symbol.png"), Text);
			Button remove = IconButton(PlaceRight(Node("Remove-Button", root), -8, -8, 24, 24), Red,
				Load<Sprite>("Assets/Resources/UI/x-symbol.png"), Color.white);

			GameObject modes = Place(Node("Modes-Panel", root), 24, -38, 150, 20);
			HorizontalLayoutGroup modeLayout = modes.AddComponent<HorizontalLayoutGroup>();
			modeLayout.spacing = 3;
			modeLayout.childControlWidth = modeLayout.childControlHeight = true;
			modeLayout.childForceExpandWidth = modeLayout.childForceExpandHeight = true;
			Button make = SmallButton(Node("Make-Button", modes), ButtonGrey, "Make", Text, 13);
			Button keep = SmallButton(Node("Keep-Button", modes), ButtonGrey, "Keep", Text, 13);
			Button always = SmallButton(Node("Always-Button", modes), ButtonGrey, "Always", Text, 13);

			GameObject amount = Place(Node("Amount-Panel", root), 184, -38, 76, 20);
			Button minus = SmallButton(Place(Node("Minus-Button", amount), 0, 0, 20, 20), ButtonGrey, "-", Text, 14);
			TMP_Text amountText = Label(Place(Node("Amount-Text", amount), 20, 0, 36, 20), "1", 15, medium, Text, TextAlignmentOptions.Center);
			Button plus = SmallButton(Place(Node("Plus-Button", amount), 56, 0, 20, 20), ButtonGrey, "+", Text, 14);

			TMP_Text explain = Label(Place(Node("Explain-Text", root), 24, -60, 236, 16), "Make 1 more, then stop", 12, regular, Muted);

			Wire(component, ("dragHandle", dragHandle), ("outlineImage", outline), ("outputImage", output), ("nameText", name),
				("blockedTag", blocked), ("blockedImage", blockedImage), ("blockedText", blockedText), ("progressBar", progress),
				("progressFill", fillRect), ("makeButton", make), ("keepButton", keep), ("alwaysButton", always),
				("amountGroup", amount), ("minusButton", minus), ("plusButton", plus), ("amountText", amountText),
				("explainText", explain), ("settingsButton", settings), ("removeButton", remove));
			return root;
		}

		// A tile: icon over name, green outline and burn order badge when allowed
		private static GameObject BuildFuelElement() {
			GameObject root = Node("UIStationFuelElement", null);
			Rect(root).sizeDelta = new Vector2(64, 56);
			Image outline = Picture(root, rounded, Section, 7, true);
			UIStationFuelElementComponent component = root.AddComponent<UIStationFuelElementComponent>();
			Image background = Picture(Stretch(Node("Background-Image", root), 2, 2, 2, 2), rounded, Row, 6);
			Button button = root.AddComponent<Button>();
			button.targetGraphic = background;

			Image fuelImage = Icon(PlaceTopCentre(Node("Fuel-Image", root), -7, 26, 26));
			GameObject nameNode = Node("FuelName-Text", root);
			RectTransform nameRect = Rect(nameNode);
			nameRect.anchorMin = Vector2.zero;
			nameRect.anchorMax = new Vector2(1, 0);
			nameRect.pivot = new Vector2(0.5f, 0);
			nameRect.sizeDelta = new Vector2(-4, 18);
			nameRect.anchoredPosition = new Vector2(0, 4);
			TMP_Text fuelName = Label(nameNode, "Fuel", 12, regular, Text, TextAlignmentOptions.Center);
			fuelName.overflowMode = TextOverflowModes.Ellipsis;

			GameObject badge = Node("Badge", root);
			RectTransform badgeRect = Rect(badge);
			badgeRect.anchorMin = badgeRect.anchorMax = badgeRect.pivot = Vector2.one;
			badgeRect.sizeDelta = new Vector2(18, 18);
			badgeRect.anchoredPosition = new Vector2(5, 5);
			Picture(badge, rounded, Green, 8.5f);
			TMP_Text badgeText = Label(Fill(Node("Badge-Text", badge)), "1", 12, bold, Color.white, TextAlignmentOptions.Center);

			Wire(component, ("button", button), ("outlineImage", outline), ("fuelImage", fuelImage), ("fuelNameText", fuelName),
				("badge", badge), ("badgeText", badgeText));
			return root;
		}

		// Numbered step circle and section name
		private static void SectionTitle(GameObject section, string step, string title) {
			GameObject circle = Place(Node("Step-Image", section), 8, -9, 22, 22);
			Picture(circle, rounded, Dark, 10.4f);
			Label(Fill(Node("Step-Text", circle)), step, 13, bold, Color.white, TextAlignmentOptions.Center);
			Label(Place(Node("Title-Text", section), 36, -7, 150, 26), title, 19, medium);
		}

		// Scroll view filling a section below its title; returns the content that the rows go in
		private static RectTransform ScrollList(GameObject section, string name, float spacing) {
			GameObject scroll = Stretch(Node(name + "List-Scroll", section), 6, 38, 6, 6);
			ScrollRect scrollRect = scroll.AddComponent<ScrollRect>();
			scrollRect.horizontal = false;
			scrollRect.movementType = ScrollRect.MovementType.Clamped;
			scrollRect.scrollSensitivity = 20;

			GameObject viewport = Stretch(Node("Viewport", scroll), 0, 0, 10, 0);
			viewport.AddComponent<RectMask2D>();
			Picture(viewport, null, Color.clear, 1, true);

			GameObject content = Node(name + "List-Panel", viewport);
			RectTransform contentRect = Rect(content);
			contentRect.anchorMin = new Vector2(0, 1);
			contentRect.anchorMax = Vector2.one;
			contentRect.pivot = new Vector2(0.5f, 1);
			contentRect.sizeDelta = Vector2.zero;
			VerticalLayoutGroup layout = content.AddComponent<VerticalLayoutGroup>();
			layout.spacing = spacing;
			layout.padding = new RectOffset(0, 0, 1, 2);
			layout.childControlWidth = layout.childControlHeight = true;
			layout.childForceExpandWidth = true;
			layout.childForceExpandHeight = false;
			content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

			GameObject bar = Node("Scrollbar", scroll);
			RectTransform barRect = Rect(bar);
			barRect.anchorMin = new Vector2(1, 0);
			barRect.anchorMax = Vector2.one;
			barRect.pivot = new Vector2(1, 0.5f);
			barRect.sizeDelta = new Vector2(6, 0);
			barRect.anchoredPosition = Vector2.zero;
			Picture(bar, rounded, Hex("BEBEBE"), 2.8f, true);
			GameObject area = Stretch(Node("Sliding-Area", bar), 0, 0, 0, 0);
			GameObject handle = Fill(Node("Handle", area));
			Image handleImage = Picture(handle, rounded, Hex("8C8C8C"), 2.8f, true);
			Scrollbar scrollbar = bar.AddComponent<Scrollbar>();
			scrollbar.direction = Scrollbar.Direction.BottomToTop;
			scrollbar.handleRect = handle.GetComponent<RectTransform>();
			scrollbar.targetGraphic = handleImage;

			scrollRect.viewport = viewport.GetComponent<RectTransform>();
			scrollRect.content = contentRect;
			scrollRect.verticalScrollbar = scrollbar;
			scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
			return contentRect;
		}

		// Small icon and label side by side, sized by a parent layout group
		private static GameObject Ingredient(GameObject parent, string name, Sprite sprite, string text) {
			GameObject node = Node(name, parent);
			HorizontalLayoutGroup layout = node.AddComponent<HorizontalLayoutGroup>();
			Flow(layout, 3);
			Image image = Icon(Node("Image", node), sprite);
			Size(image.gameObject, 12, 12);
			Label(Node("Text", node), text, 12, regular, Muted);
			return node;
		}

		private static Button SmallButton(GameObject node, Color colour, string text, Color textColour, float size) {
			Image image = Picture(node, rounded, colour, 4, true);
			Button button = node.AddComponent<Button>();
			button.targetGraphic = image;
			Label(Fill(Node("Text", node)), text, size, medium, textColour, TextAlignmentOptions.Center);
			return button;
		}

		private static Button IconButton(GameObject node, Color colour, Sprite sprite, Color iconColour) {
			Image image = Picture(node, rounded, colour, 4, true);
			Button button = node.AddComponent<Button>();
			button.targetGraphic = image;
			Image icon = Icon(Stretch(Node("Icon", node), 4, 4, 4, 4), sprite, iconColour);
			icon.raycastTarget = false;
			return button;
		}

		private static void Flow(HorizontalLayoutGroup layout, float spacing) {
			layout.spacing = spacing;
			layout.childAlignment = TextAnchor.MiddleLeft;
			layout.childControlWidth = layout.childControlHeight = true;
			layout.childForceExpandWidth = layout.childForceExpandHeight = false;
		}

		private static GameObject Node(string name, GameObject parent) {
			GameObject node = new(name, typeof(RectTransform));
			node.layer = LayerMask.NameToLayer("UI");
			if (parent != null) {
				node.transform.SetParent(parent.transform, false);
			}
			return node;
		}

		private static RectTransform Rect(GameObject node) => node.GetComponent<RectTransform>();

		// Top-left anchored at (x, y) from the parent's top-left corner
		private static GameObject Place(GameObject node, float x, float y, float width, float height) {
			return Anchor(node, new Vector2(0, 1), x, y, width, height);
		}

		private static GameObject PlaceRight(GameObject node, float x, float y, float width, float height) {
			return Anchor(node, Vector2.one, x, y, width, height);
		}

		private static GameObject PlaceMiddle(GameObject node, float x, float y, float width, float height) {
			return Anchor(node, new Vector2(0, 0.5f), x, y, width, height);
		}

		private static GameObject PlaceRightMiddle(GameObject node, float x, float y, float width, float height) {
			return Anchor(node, new Vector2(1, 0.5f), x, y, width, height);
		}

		private static GameObject PlaceTopCentre(GameObject node, float y, float width, float height) {
			return Anchor(node, new Vector2(0.5f, 1), 0, y, width, height);
		}

		private static GameObject Anchor(GameObject node, Vector2 anchor, float x, float y, float width, float height) {
			RectTransform rect = Rect(node);
			rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
			rect.sizeDelta = new Vector2(width, height);
			rect.anchoredPosition = new Vector2(x, y);
			return node;
		}

		// Fills the parent, inset by the given margins
		private static GameObject Stretch(GameObject node, float left, float top, float right, float bottom) {
			RectTransform rect = Rect(node);
			rect.anchorMin = Vector2.zero;
			rect.anchorMax = Vector2.one;
			rect.offsetMin = new Vector2(left, bottom);
			rect.offsetMax = new Vector2(-right, -top);
			return node;
		}

		private static GameObject Fill(GameObject node) => Stretch(node, 0, 0, 0, 0);

		private static void Height(GameObject node, float height) {
			LayoutElement element = node.AddComponent<LayoutElement>();
			element.preferredHeight = height;
			element.minHeight = height;
		}

		private static void Size(GameObject node, float width, float height) {
			LayoutElement element = node.AddComponent<LayoutElement>();
			element.preferredWidth = element.minWidth = width;
			element.preferredHeight = element.minHeight = height;
		}

		// radius: corner radius in pixels. Keep it at most size / 2.1, or the 9-slice borders overlap.
		private static Image Picture(GameObject node, Sprite sprite, Color colour, float radius = 8, bool raycast = false) {
			Image image = node.AddComponent<Image>();
			image.sprite = sprite;
			image.color = colour;
			image.raycastTarget = raycast;
			if (sprite == rounded) {
				image.type = Image.Type.Sliced;
				// The sprite has a 20px curve inside its 21px border, at its own pixels per unit
				image.pixelsPerUnitMultiplier = SpriteCornerPixels * (100f / sprite.pixelsPerUnit) / radius;
			}
			return image;
		}

		private static Image Icon(GameObject node, Sprite sprite = null, Color? colour = null) {
			Image image = Picture(node, sprite, colour ?? Color.white);
			image.preserveAspect = true;
			return image;
		}

		private static TMP_Text Label(GameObject node, string text, float size, TMP_FontAsset font, Color? colour = null,
			TextAlignmentOptions alignment = TextAlignmentOptions.Left) {
			TextMeshProUGUI label = node.AddComponent<TextMeshProUGUI>();
			label.font = font;
			label.text = text;
			label.fontSize = size;
			label.color = colour ?? Text;
			label.alignment = alignment == TextAlignmentOptions.Left ? TextAlignmentOptions.MidlineLeft : alignment;
			label.textWrappingMode = TextWrappingModes.NoWrap;
			label.raycastTarget = false;
			return label;
		}

		private static void Wire(Object target, params (string field, Object value)[] fields) {
			SerializedObject serialized = new(target);
			foreach ((string field, Object value) in fields) {
				SerializedProperty property = serialized.FindProperty(field);
				if (property == null) {
					Debug.LogError($"{target.GetType().Name} has no serialized field {field}");
					continue;
				}
				property.objectReferenceValue = value;
			}
			serialized.ApplyModifiedPropertiesWithoutUndo();
		}

		private static void Save(GameObject root, string path) {
			PrefabUtility.SaveAsPrefabAsset(root, path);
			Object.DestroyImmediate(root);
		}

		private static void MakeSingleSprite(string path) {
			TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
			if (importer == null || (importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Single)) {
				return;
			}
			importer.textureType = TextureImporterType.Sprite;
			importer.spriteImportMode = SpriteImportMode.Single;
			importer.SaveAndReimport();
		}

		private static T Load<T>(string path) where T : Object {
			T asset = AssetDatabase.LoadAssetAtPath<T>(path);
			if (asset == null) {
				Debug.LogError("Missing " + path);
			}
			return asset;
		}

		private static Color Hex(string hex) {
			ColorUtility.TryParseHtmlString("#" + hex, out Color colour);
			return colour;
		}
	}
}
