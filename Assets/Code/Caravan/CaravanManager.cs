using Snowship.NTime;
using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using Snowship.NMap.NTile;
using Snowship.NMap;
using Snowship.NResource;
using Snowship.NUI;
using UnityEngine;
using VContainer.Unity;

namespace Snowship.NCaravan
{
	[UsedImplicitly]
	public class CaravanManager : IStartable, ITickable, IDisposable {
		private readonly TimeManager timeM;
		private readonly IMapQuery mapQuery;
		private readonly UIManager uiM;
		private readonly IWorldObjectQuery worldObjectQuery;

		public List<Caravan> caravans = new List<Caravan>();
		private readonly List<Caravan> removeCaravans = new List<Caravan>();

		public int caravanTimer = 0; // The time since the last caravan visited
		private const int CaravanTimeMin = SimulationDateTime.DayLengthSeconds * 7; // Caravans will only come once every caravanTimeMin in-game minutes
		private const int CaravanTimeMax = SimulationDateTime.DayLengthSeconds * 27; // Caravans will definitely come if the caravanTimer is greater than caravanTimeMax

		public Caravan selectedCaravan;

		public CaravanManager(TimeManager timeM, IMapQuery mapQuery, UIManager uiM, IWorldObjectQuery worldObjectQuery) {
			this.timeM = timeM;
			this.mapQuery = mapQuery;
			this.uiM = uiM;
			this.worldObjectQuery = worldObjectQuery;
		}

		public void Start() {
			timeM.OnTimeChanged += OnTimeChanged;
		}

		public void Tick() {
			foreach (Caravan caravan in caravans) {
				if (!caravan.Update()) {
					removeCaravans.Add(caravan);
				}
			}

			foreach (Caravan caravan in removeCaravans) {
				if (selectedCaravan == caravan) {
					SetSelectedCaravan(null);
				}

				caravans.Remove(caravan);

				// GameManager.Get<UIManagerOld>().SetCaravanElements();
			}

			removeCaravans.Clear();

			if (selectedCaravan != null && Input.GetMouseButtonDown(1)) {
				SetSelectedCaravan(null);
			}
		}

		public void Dispose() {
			timeM.OnTimeChanged -= OnTimeChanged;
		}

		private void OnTimeChanged(SimulationDateTime simulationDateTime) {
			UpdateCaravanTimer();
		}

		private void UpdateCaravanTimer() {

			caravanTimer += 1;

			if (caravanTimer <= CaravanTimeMin) {
				return;
			}

			if (Random.Unit() < (((float)caravanTimer - CaravanTimeMin) / (CaravanTimeMax - CaravanTimeMin))) {
				caravanTimer = 0;
				SpawnCaravan(CaravanType.Foot, 4);
			}
		}

		public void SpawnCaravan(CaravanType caravanType, int maxNumTraders) {

			List<Tile> validSpawnTiles = new List<Tile>();

			switch (caravanType) {
				case CaravanType.Foot or CaravanType.Wagon:
					validSpawnTiles.AddRange(mapQuery.Map.edgeTiles.Where(tile => tile.walkable && !tile.tileType.classes[TileType.ClassEnum.LiquidWater]).ToList());
					break;
				case CaravanType.Boat:
					// TODO Implement boat caravans
					break;
			}

			if (validSpawnTiles.Count <= 0) {
				return;
			}

			Tile targetSpawnTile = validSpawnTiles.RandomElement();

			List<Tile> edgeTilesConnectedToTargetSpawnTile = new();

			List<Tile> spawnTilesFrontier = new() { targetSpawnTile };
			List<Tile> spawnTilesChecked = new();
			while (spawnTilesFrontier.Count > 0) {
				Tile currentTile = spawnTilesFrontier[0];
				spawnTilesFrontier.RemoveAt(0);
				spawnTilesChecked.Add(currentTile);
				edgeTilesConnectedToTargetSpawnTile.Add(currentTile);
				foreach (Tile nTile in currentTile.SurroundingTiles[EGridConnectivity.FourWay]) {
					if (!spawnTilesChecked.Contains(nTile) && validSpawnTiles.Contains(nTile)) {
						spawnTilesFrontier.Add(nTile);
					}
				}
			}

			if (edgeTilesConnectedToTargetSpawnTile.Count <= 0) {
				return;
			}

			int numTraders = Random.Range(1, maxNumTraders + 1);
			List<Tile> edgeTilesCloseToTargetSpawnTile = edgeTilesConnectedToTargetSpawnTile.Where(tile => Vector2.Distance(tile.PositionGrid, targetSpawnTile.PositionGrid) <= numTraders * 2).ToList();

			if (edgeTilesCloseToTargetSpawnTile.Count <= 0) {
				return;
			}

			if (edgeTilesCloseToTargetSpawnTile.Count < numTraders) {
				numTraders = edgeTilesCloseToTargetSpawnTile.Count;
			}

			// Legacy trading posts and entity trading post markers (ENT-15 bridge)
			List<Tile> tradingPostTiles = worldObjectQuery.GetTradingPostTilesInRegion(targetSpawnTile.region);

			Tile targetTile;
			if (tradingPostTiles.Count > 0) {
				targetTile = tradingPostTiles.RandomElement();
			} else {
				List<Tile> validTargetTiles = targetSpawnTile.region.tiles.Where(tile => tile.walkable && !tile.tileType.classes[TileType.ClassEnum.LiquidWater]).ToList();
				targetTile = validTargetTiles.RandomElement();
			}

			AddCaravan(new Caravan(numTraders, CaravanType.Foot, edgeTilesCloseToTargetSpawnTile, targetTile));
		}

		public void AddCaravan(Caravan caravan) {
			caravans.Add(caravan);

			// GameManager.Get<UIManagerOld>().SetCaravanElements();
		}

		// TODO Convert to an event, with OnCaravanSelected?
		public async void SetSelectedCaravan(Caravan selectedCaravan) {
			this.selectedCaravan = selectedCaravan;

			await uiM.OpenViewAsync<UITradeMenu>();
		}
	}
}
