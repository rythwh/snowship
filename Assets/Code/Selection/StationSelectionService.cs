using System;
using System.Linq;
using JetBrains.Annotations;
using Snowship.NCamera;
using Snowship.NEntity;
using Snowship.NHuman;
using Snowship.NInput;
using Snowship.NMap;
using Snowship.NMap.NTile;
using Snowship.NState;
using Snowship.NUtilities;
using UnityEngine;
using UnityEngine.InputSystem;
using VContainer.Unity;
using Object = UnityEngine.Object;

namespace Snowship.NSelection
{
	public interface IStationSelectionEvents
	{
		// The selected crafting station, or null when it is deselected
		event Action<CraftingComponent> OnStationSelected;
	}

	// Left-click a built crafting station to select it (UIStationPanel opens); right-click deselects it through
	// SelectionManager's selectable stack. A click doesn't select a station while a build job is chosen, over the UI,
	// on a colonist, or while a colonist is selected (that click moves the colonist).
	[UsedImplicitly]
	public class StationSelectionService : IInitializable, IDisposable, IStationSelectionEvents
	{
		private readonly InputManager inputM;
		private readonly SelectionManager selectionM;
		private readonly IStateQuery stateQuery;
		private readonly ICameraQuery cameraQuery;
		private readonly IMapQuery mapQuery;
		private readonly IHumanQuery humanQuery;
		private readonly IHumanEvents humanEvents;
		private readonly IEntityEvents entityEvents;
		private readonly EntityCraftingService crafting;

		private Human selectedHuman;
		private CraftingComponent selectedStation;
		private GameObject indicator;

		public event Action<CraftingComponent> OnStationSelected;

		public CraftingComponent SelectedStation => selectedStation;

		public StationSelectionService(
			InputManager inputM,
			SelectionManager selectionM,
			IStateQuery stateQuery,
			ICameraQuery cameraQuery,
			IMapQuery mapQuery,
			IHumanQuery humanQuery,
			IHumanEvents humanEvents,
			IEntityEvents entityEvents,
			EntityCraftingService crafting
		) {
			this.inputM = inputM;
			this.selectionM = selectionM;
			this.stateQuery = stateQuery;
			this.cameraQuery = cameraQuery;
			this.mapQuery = mapQuery;
			this.humanQuery = humanQuery;
			this.humanEvents = humanEvents;
			this.entityEvents = entityEvents;
			this.crafting = crafting;
		}

		public void Initialize() {
			inputM.InputSystemActions.Simulation.Select.performed += OnSelectPerformed;
			humanEvents.OnHumanSelected += OnHumanSelected;
			entityEvents.OnEntityUnbuilt += OnEntityUnbuilt;
		}

		public void Dispose() {
			inputM.InputSystemActions.Simulation.Select.performed -= OnSelectPerformed;
			humanEvents.OnHumanSelected -= OnHumanSelected;
			entityEvents.OnEntityUnbuilt -= OnEntityUnbuilt;
		}

		private void OnHumanSelected(Human human) {
			selectedHuman = human;
		}

		private void OnSelectPerformed(InputAction.CallbackContext _) {
			if (stateQuery.State != EState.Simulation || selectionM.HasSelectedJob || selectedHuman != null) {
				return;
			}
			if (inputM.IsPointerOverUI() || inputM.IsPlayerTyping() || Mouse.current == null || mapQuery.Map == null) {
				return;
			}
			Vector2 mousePosition = cameraQuery.ScreenToWorld(Mouse.current.position.ReadValue());
			// HumanManager selects a colonist under the cursor
			if (humanQuery.Humans.Any(human => Vector2.Distance(human.Position, mousePosition) < 0.5f)) {
				return;
			}
			Select(FindStation(mapQuery.Map.GetTileFromPosition(mousePosition)));
		}

		// A built station on the tile that makes something (the trading post has a Crafting component but no recipes)
		private CraftingComponent FindStation(Tile tile) {
			if (tile == null) {
				return null;
			}
			foreach (Entity entity in tile.Entities) {
				if (entity.TryGet(out CraftingComponent station) && !entity.TryGet(out BlueprintMarkerComponent _) && crafting.GetRecipes(station).Count > 0) {
					return station;
				}
			}
			return null;
		}

		// Also used by the playtest snippets
		public void Select(CraftingComponent station) {
			if (station == null || station == selectedStation) {
				return;
			}
			selectionM.AddSelectable(new StationSelectable(this, station));
		}

		private void SetSelected(CraftingComponent station) {
			selectedStation = station;
			UpdateIndicator();
			OnStationSelected?.Invoke(station);
		}

		private void OnEntityUnbuilt(Entity entity) {
			if (selectedStation != null && entity.TryGet(out CraftingComponent station) && station == selectedStation) {
				SetSelected(null);
			}
		}

		private void UpdateIndicator() {
			Tile tile = selectedStation?.Tile;
			if (tile == null) {
				if (indicator) {
					indicator.SetActive(false);
				}
				return;
			}
			if (!indicator) {
				indicator = Object.Instantiate(selectionM.SelectionIndicatorPrefab);
				indicator.name = "SelectedStationIndicator";
				indicator.GetComponent<SpriteRenderer>().sortingOrder = (int)SortingOrder.Selection;
			}
			indicator.transform.position = tile.obj.transform.position;
			indicator.SetActive(true);
		}

		private sealed class StationSelectable : ISelectable
		{
			private readonly StationSelectionService service;
			private readonly CraftingComponent station;

			public StationSelectable(StationSelectionService service, CraftingComponent station) {
				this.service = service;
				this.station = station;
			}

			public void Select() {
				service.SetSelected(station);
			}

			// A later selection may have replaced this one already
			public void Deselect() {
				if (service.selectedStation == station) {
					service.SetSelected(null);
				}
			}

			public override string ToString() => $"station {station.DefinitionId}";
		}
	}
}
