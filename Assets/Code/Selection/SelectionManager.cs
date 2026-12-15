using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using JetBrains.Annotations;
using Snowship.NMap;
using Snowship.NMap.NTile;
using Snowship.NCamera;
using Snowship.NInput;
using Snowship.NJob;
using Snowship.NState;
using Snowship.NUtilities;
using Snowship.NEntity;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.InputSystem;
using UnityEngine.ResourceManagement.AsyncOperations;
using VContainer.Unity;
using Object = UnityEngine.Object;

namespace Snowship.NSelection
{
	[UsedImplicitly]
	public class SelectionManager : IAsyncStartable, ITickable
	{
		private readonly InputManager inputM;
		private readonly IStateEvents stateEvents;
		private readonly IMapQuery mapQuery;
		private readonly ICameraQuery cameraQuery;
		private readonly JobManager jobM;
		private readonly TileManager tileM;
		private readonly JobRegistry jobRegistry;
		private readonly BlueprintBuilder blueprintBuilder;
		private readonly EntityRegistry entityRegistry;

		private readonly Stack<ISelectable> selectables = new();

		private Type selectedJobType;
		private IJobDefinition selectedJobDefinition;
		private IJobParams selectedJobParams;
		private bool selecting = false;
		private SpriteRenderer selectedJobPreviewObject;
		private int rotation = 0;

		private Tile firstTile;
		private Tile secondTile;
		private Tile previousSecondTile;

		public GameObject SelectionIndicatorPrefab { get; private set; }
		public bool HasSelectedJob => selectedJobDefinition != null;
		private HashSet<Tile> selectionArea = new();
		private readonly Dictionary<Tile, GameObject> selectionIndicators = new();

		private Map map;

		public SelectionManager(
			SharedReferences sharedReferences,
			InputManager inputM,
			IStateEvents stateEvents,
			IMapQuery mapQuery,
			ICameraQuery cameraQuery,
			JobManager jobM,
			TileManager tileM,
			JobRegistry jobRegistry,
			BlueprintBuilder blueprintBuilder,
			EntityRegistry entityRegistry
		) {
			this.inputM = inputM;
			this.stateEvents = stateEvents;
			this.mapQuery = mapQuery;
			this.cameraQuery = cameraQuery;
			this.jobM = jobM;
			this.tileM = tileM;
			this.jobRegistry = jobRegistry;
			this.blueprintBuilder = blueprintBuilder;
			this.entityRegistry = entityRegistry;

			selectedJobPreviewObject = sharedReferences.SelectedJobPreview;
		}

		public async UniTask StartAsync(CancellationToken cancellation = new CancellationToken()) {

			await LoadSelectionIndicatorPrefab();

			inputM.InputSystemActions.Simulation.Select.performed += OnSelectPerformed;
			inputM.InputSystemActions.Simulation.Select.canceled += OnSelectCanceled;

			inputM.InputSystemActions.Simulation.Deselect.canceled += OnDeselectCanceled;

			inputM.InputSystemActions.Simulation.Rotate.performed += OnRotatePerformed;

			stateEvents.OnStateChanged += OnStateChanged;
		}

		private async UniTask LoadSelectionIndicatorPrefab() {
			AsyncOperationHandle<GameObject> handle = Addressables.LoadAssetAsync<GameObject>("Prefabs/Game/SelectionIndicator");
			handle.ReleaseHandleOnCompletion();
			SelectionIndicatorPrefab = await handle;
		}

		public void Tick() {
			UpdateSelectedJobPreview();
			if (selecting) {
				UpdateSelectionArea();
			}
		}

		private void OnStateChanged((EState previousState, EState newState) state) {
			if (state is { previousState: EState.LoadToSimulation, newState: EState.Simulation }) {
				map = mapQuery.Map;
			}
		}

		public void AddSelectable(ISelectable selectable) {
			selectables.Push(selectable);
			selectable.Select();

			Debug.Log("Selected " + selectable);
		}

		private void RemoveSelectable() {

			if (selectables.Count <= 0) {
				return;
			}

			ISelectable selectable = selectables.Pop();
			selectable.Deselect();

			Debug.Log("Deselected " + selectable);
		}

		private void OnDeselectCanceled(InputAction.CallbackContext callbackContext) {
			if (selectedJobDefinition != null) {
				ClearSelectedJob();
				return;
			}
			RemoveSelectable();
		}

		public void SetSelectedJob<TJob, TJobDefinition>()
			where TJob : class, IJob
			where TJobDefinition : class, IJobDefinition {

			ClearSelectedJob();

			selectedJobType = typeof(TJob);
			selectedJobDefinition = jobRegistry.GetJobDefinition(typeof(TJobDefinition)) as TJobDefinition;
			selectedJobParams = null;
		}

		public void SetSelectedJob<TJob, TJobDefinition>(IJobParams jobParams)
			where TJob : class, IJob
			where TJobDefinition : class, IJobDefinition {

			SetSelectedJob<TJob, TJobDefinition>();
			selectedJobParams = jobParams;
		}

		public void SetSelectedJob<TJobDefinition>(TJobDefinition jobDefinition) where TJobDefinition : class, IJobDefinition {

			ClearSelectedJob();

			selectedJobType = jobDefinition.JobType;
			selectedJobDefinition = jobDefinition;
			selectedJobParams = null;
		}

		public void SetSelectedJob<TJobDefinition>(TJobDefinition jobDefinition, IJobParams jobParams) where TJobDefinition : class, IJobDefinition {
			SetSelectedJob(jobDefinition);
			selectedJobParams = jobParams;
		}

		public void ClearSelectedJob() {
			selectedJobType = null;
			selectedJobDefinition = null;
			rotation = selectedJobParams?.SetRotation(0) ?? 0;
			selectedJobParams = null;
		}

		private void OnSelectPerformed(InputAction.CallbackContext callbackContext) {

			if (selectedJobDefinition == null) {
				return;
			}

			selecting = true;
			firstTile = GetTileFromMouseScreenPosition(Input.mousePosition);
		}

		private void OnSelectCanceled(InputAction.CallbackContext callbackContext) {
			selecting = false;

			if (selectionArea is { Count: > 0 }) {
				if (selectedJobDefinition is IJobSelectionCommand selectionCommand) {
					selectionCommand.Execute(selectionArea);
				} else {
					foreach (Tile tile in selectionArea) {
						CreateJobAtTile(tile);
					}
				}
				selectionArea.Clear();
			}
			SetSelectionIndicators(null);

			firstTile = null;
			secondTile = null;
			previousSecondTile = null;
		}

		private void CreateJobAtTile(Tile tile) {
			// Checked again because a job created earlier in the same drag (e.g. a 2-tile footprint) may now overlap
			if (!(selectedJobDefinition.SelectionConditions?.All(condition => condition(tile, selectedJobDefinition.Layer)) ?? true)) {
				return;
			}
			if (!(selectedJobParams?.SelectionConditions?.All(condition => condition(tile, selectedJobDefinition.Layer)) ?? true)) {
				return;
			}

			Entity entity = null;
			IJob job = null;
			try {
				if (selectedJobParams is EntityBuildJobParams entityParams) {
					entity = blueprintBuilder.CreateBlueprint(entityRegistry, entityParams.JsonEntity.Id, entityParams.MaterialId, tile, entityParams.Rotation);
				}

				if (selectedJobParams == null) {
					job = Activator.CreateInstance(selectedJobType, tile) as IJob;
				} else {
					job = Activator.CreateInstance(selectedJobType, tile, selectedJobParams) as IJob;
				}

				if (job is EntityBuildJob entityBuildJob) {
					entityBuildJob.InitializeEntity(entity);
				}
			} catch (Exception e) {
				// Don't leave a half-made blueprint or job (and its preview object) behind
				Debug.LogException(e);
				job?.Close();
				if (entity != null) {
					blueprintBuilder.RemoveEntity(entityRegistry, entity);
				}
				return;
			}

			jobM.AddJob(job);
		}

		private void OnRotatePerformed(InputAction.CallbackContext context) {
			if (selectedJobParams == null) {
				return;
			}

			rotation = selectedJobParams.SetRotation(rotation + 1);
			UpdateSelectedJobPreview();
		}

		private void UpdateSelectedJobPreview() {

			if (selectedJobDefinition == null || selecting) {
				selectedJobPreviewObject.gameObject.SetActive(false);
				return;
			}

			selectedJobPreviewObject.gameObject.SetActive(true);

			selectedJobPreviewObject.sprite = jobM.GetJobSprite(selectedJobDefinition, selectedJobParams);
			Tile overTile = GetTileFromMouseScreenPosition(Input.mousePosition);
			Vector3 basePosition = overTile.obj.transform.position;

			if (selectedJobParams is EntityBuildJobParams entityParams) {
				JsonEntityComponent rendering = entityParams.JsonEntity.Components.FirstOrDefault(c => c.Type == EEntityComponent.Rendering);
				if (rendering != null && selectedJobPreviewObject.sprite != null) {
					JsonArgs args = new JsonArgs(rendering.Data);
					float pivotX = args.GetFloatOrDefault("pivot_x", 0.5f);
					float pivotY = args.GetFloatOrDefault("pivot_y", 0.5f);

					float pixelsPerUnit = selectedJobPreviewObject.sprite.pixelsPerUnit;
					float height = selectedJobPreviewObject.sprite.rect.height / pixelsPerUnit;
					float width = selectedJobPreviewObject.sprite.rect.width / pixelsPerUnit;

					Vector2 actualPivot = selectedJobPreviewObject.sprite.pivot / selectedJobPreviewObject.sprite.rect.size;

					float offsetX = (pivotX - actualPivot.x) * width;
					float offsetY = (pivotY - actualPivot.y) * height;

					basePosition -= new Vector3(offsetX, offsetY, 0);
				}
			}

			selectedJobPreviewObject.transform.position = basePosition + (Vector3)(selectedJobParams?.PreviewOffset ?? Vector2.zero);
			selectedJobPreviewObject.sortingOrder = selectedJobDefinition.Layer + overTile.sr.sortingOrder + (int)SortingOrder.Selection;
		}

		private void UpdateSelectionArea() {
			previousSecondTile = secondTile;
			secondTile = GetTileFromMouseScreenPosition(Input.mousePosition);
			if (previousSecondTile == secondTile) {
				return;
			}

			selectionArea = GetSelectionArea(selectedJobDefinition, selectedJobParams);

			SetSelectionIndicators(selectedJobParams);
		}

		private HashSet<Tile> GetSelectionArea(IJobDefinition jobDefinition, IJobParams jobParams = null) {
			if (!selecting) {
				return null;
			}
			if (map == null) {
				return null;
			}
			if (jobDefinition == null) {
				return null;
			}

			Vector2Int smallerPosition = new(
				Mathf.FloorToInt(Mathf.Min(firstTile.PositionGrid.x, secondTile.PositionGrid.x)),
				Mathf.FloorToInt(Mathf.Min(firstTile.PositionGrid.y, secondTile.PositionGrid.y))
			);
			Vector2Int largerPosition = new(
				Mathf.FloorToInt(Mathf.Max(firstTile.PositionGrid.x, secondTile.PositionGrid.x)),
				Mathf.FloorToInt(Mathf.Max(firstTile.PositionGrid.y, secondTile.PositionGrid.y))
			);

			HashSet<Tile> selection = new();
			SelectionType selectionType = jobParams?.SelectionType ?? jobDefinition.SelectionType;

			for (int y = smallerPosition.y; y <= largerPosition.y; y++) {
				for (int x = smallerPosition.x; x <= largerPosition.x; x++) {
					bool positionMatchesSelectionType = false;
					switch (selectionType) {
						case SelectionType.Full:
							positionMatchesSelectionType = true;
							break;
						case SelectionType.Outline:
							if (x == smallerPosition.x || x == largerPosition.x || y == smallerPosition.y || y == largerPosition.y) {
								positionMatchesSelectionType = true;
							}
							break;
						case SelectionType.Single:
							if (x == smallerPosition.x && y == smallerPosition.y) {
								positionMatchesSelectionType = true;
							}
							break;
						default:
							throw new ArgumentOutOfRangeException(nameof(selectionType), selectionType, null);
					}

					if (!positionMatchesSelectionType) {
						continue;
					}

					Tile tile = map.GetTileFromPosition(x, y);

					if (!(jobDefinition.SelectionConditions?.All(condition => condition(tile, jobDefinition.Layer)) ?? true)) {
						continue;
					}

					if (!(jobParams?.SelectionConditions?.All(condition => condition(tile, jobDefinition.Layer)) ?? true)) {
						continue;
					}

					selection.Add(tile);
				}
			}
			return selection;
		}

		private Tile GetTileFromMouseScreenPosition(Vector2 mousePosition) {
			return map?.GetTileFromPosition(cameraQuery.ScreenToWorld(mousePosition));
		}

		private void SetSelectionIndicators(IJobParams jobParams) {
			List<Tile> selectionIndicatorsToRemove = new();

			if (selectionArea == null || selectionArea.Count == 0) {
				foreach (Tile tile in selectionIndicators.Keys) {
					Object.Destroy(selectionIndicators[tile]);
				}
				selectionIndicators.Clear();
				return;
			}

			foreach (Tile tile in selectionIndicators.Keys) {
				if (!selectionArea.Contains(tile)) {
					selectionIndicatorsToRemove.Add(tile);
				}
			}
			foreach (Tile tile in selectionIndicatorsToRemove) {
				Object.Destroy(selectionIndicators[tile]);
				selectionIndicators.Remove(tile);
			}
			foreach (Tile tile in selectionArea) {
				if (!selectionIndicators.ContainsKey(tile)) {
					GameObject selectionIndicator = Object.Instantiate(tileM.TilePrefab, tile.obj.transform, false);
					SpriteRenderer selectionIndicatorSpriteRenderer = selectionIndicator.GetComponent<SpriteRenderer>();
					selectionIndicatorSpriteRenderer.sprite = jobM.GetJobSprite(selectedJobDefinition, selectedJobParams);
					selectionIndicatorSpriteRenderer.sortingOrder = selectedJobDefinition.Layer + tile.sr.sortingOrder + (int)SortingOrder.Selection;
					selectionIndicators.Add(tile, selectionIndicator);
				}
			}
		}
	}
}
