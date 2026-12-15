using System.Collections.Generic;
using System.Linq;
using Snowship.NMap.Models.Geography;
using Snowship.NEntity;
using Snowship.NMap.Models.Structure;
using Snowship.NResource;
using Snowship.NUtilities;
using UnityEngine;

namespace Snowship.NMap.NTile
{
	public class Tile {

		public readonly Map map;

		public GameObject obj;
		public SpriteRenderer sr;

		public Vector2Int PositionGrid { get; }
		public Vector2 PositionWorld => obj.transform.position;

		public Dictionary<EGridConnectivity, List<Tile>> SurroundingTiles { get; } = new();

		public float height;

		public TileType tileType;

		public Region region;
		public Region drainageBasin;
		public RegionBlock regionBlock;
		public RegionBlock squareRegionBlock;

		public Biome biome;

		private float precipitation = 0;
		public float temperature = 0;

		public bool walkable = false;
		public float walkSpeed = 0;

		public bool buildable = false;

		public bool blocksLight = false;

		// Natural roof, under a mountain. Built roofs are entities (HasRoof).
		private bool roof = false;
		public bool CoastalWater { get; set; } = false;
		public River River { get; set; }

		public float brightness = 0;
		public Dictionary<int, float> brightnessAtHour = new Dictionary<int, float>();
		public Dictionary<int, Dictionary<Tile, float>> shadowsFrom = new Dictionary<int, Dictionary<Tile, float>>(); // Tiles that affect the shadow on this tile
		public Dictionary<int, List<Tile>> shadowsTo = new Dictionary<int, List<Tile>>(); // Tiles that have shadows due to this tile
		public Dictionary<int, List<Tile>> blockingShadowsFrom = new Dictionary<int, List<Tile>>(); // Tiles that have shadows that were cut short because this tile was in the way

		public Dictionary<ILightSource, float> lightSourceBrightnesses = new();
		public ILightSource primaryLightSource;
		public float lightSourceBrightness;

		// Entities on this tile, one per layer (BuildingComponent.Layer), blueprints included. Only built ones change
		// walkable, buildable, light and walk speed. Written only through EntityTileService.
		private readonly SortedDictionary<int, Entity> entitiesByLayer = new();
		public IReadOnlyCollection<Entity> Entities => entitiesByLayer.Values;

		public Plant plant;

		public bool dugPreviously;

		public bool visible;

		public Tile(GameObject tilePrefab, Map map, Vector2Int positionGrid, float height) {
			this.map = map;

			this.PositionGrid = positionGrid;

			// TODO Move somewhere else to allow creating a "headless" map
			obj = Object.Instantiate(
				tilePrefab,
				new Vector2(positionGrid.x + 0.5f, positionGrid.y + 0.5f),
				Quaternion.identity
			);
			obj.transform.SetParent(GameManager.Get<SharedReferences>().TileParent, true);
			obj.name = $"Tile-{positionGrid}";

			sr = obj.GetComponent<SpriteRenderer>();
			sr.sortingOrder = (int)SortingOrder.Tile + (Mathf.RoundToInt(positionGrid.y) * 2);

			SetTileHeight(height);

			SetBrightness(1f, 12);
		}

		public void SetTileHeight(float newHeight) {
			height = newHeight;
			SetTileTypeByHeight();
		}

		public void SetTileType(TileType tileType, bool setBiomeTileType, bool bitmask, bool redetermineRegion) {
			TileType oldTileType = this.tileType;
			this.tileType = tileType;

			if (setBiomeTileType && biome != null) {
				SetBiome(biome, true);
			}

			walkable = tileType.walkable;
			buildable = tileType.buildable;
			blocksLight = tileType.blocksLight;

			if (bitmask) {
				map.RedrawTiles(new List<Tile>() { this }.Concat(SurroundingTiles[EGridConnectivity.EightWay]).ToList(), true, !redetermineRegion); // Lighting automatically recalculated in RedetermineRegion()
			}

			if (plant != null && !tileType.classes[TileType.ClassEnum.Plantable]) {
				plant.Remove();
				plant = null;
			}

			if (redetermineRegion) {
				RedetermineRegion(oldTileType);
			}

			SetWalkSpeed();
		}

		public void RedetermineRegion(TileType oldTileType) {
			if (walkable != oldTileType.walkable) {
				map.UpdateRegionsAtTile(this);
			}
		}

		public void ChangeRegion(Region region, bool changeTileTypeToRegionType, bool bitmask) {
			//if (this.region != null) {
			//	this.region.tiles.Remove(this);
			//}
			this.region = region;
			if (region != null) {
				region.tiles.Add(this);
				if (!map.regions.Contains(region)) {
					map.regions.Add(region);
				}
				if (changeTileTypeToRegionType) {
					SetTileType(region.tileType, true, bitmask, false);
				}
			}
		}

		public void SetTileTypeByHeight() {
			if (height < map.MapData.terrainTypeHeights[TileTypeGroup.TypeEnum.Water]) {
				SetTileType(TileType.GetTileTypeByEnum(TileTypeGroup.GetTileTypeGroupByEnum(TileTypeGroup.TypeEnum.Water).defaultTileType), false, false, false);
			} else if (height > map.MapData.terrainTypeHeights[TileTypeGroup.TypeEnum.Stone]) {
				SetTileType(TileType.GetTileTypeByEnum(TileTypeGroup.GetTileTypeGroupByEnum(TileTypeGroup.TypeEnum.Stone).defaultTileType), false, false, false);
			} else {
				SetTileType(TileType.GetTileTypeByEnum(TileTypeGroup.GetTileTypeGroupByEnum(TileTypeGroup.TypeEnum.Ground).defaultTileType), false, false, false);
			}
		}

		public void SetBiome(Biome biome, bool setPlant) {
			this.biome = biome;
			SetTileType(biome.tileTypes[tileType.groupType], false, false, false);
			if (setPlant && tileType.classes[TileType.ClassEnum.Plantable]) {
				SetPlant(false, null);
			}
		}

		public void SetPlant(bool onlyRemovePlant, Plant specificPlant) {
			if (plant != null) {
				plant.Remove();
				plant = null;
			}
			if (!onlyRemovePlant) {
				if (specificPlant == null) {
					PlantPrefab biomePlantGroup = PlantPrefab.GetPlantPrefabByBiome(biome, false);
					if (biomePlantGroup != null) {
						plant = new Plant(biomePlantGroup, this, null, true, null);
					}
				} else {
					plant = specificPlant;
				}
			}
			SetWalkSpeed();
		}

		public void PostChangeObject() {
			bool wasWalkable = walkable;
			bool blockedLight = blocksLight;

			walkable = tileType.walkable;
			buildable = tileType.buildable;
			blocksLight = tileType.blocksLight;

			// Lowest layer to highest, so the highest entity decides buildable (MAP-8)
			foreach (Entity entity in entitiesByLayer.Values) {
				if (!TryGetBuiltBuilding(entity, out BuildingComponent building)) {
					continue;
				}
				buildable = building.Buildable;
				// An open door lets light through (EntityDoorService)
				blocksLight |= building.BlocksLight && !(entity.TryGet(out DoorComponent door) && door.IsOpen);
				walkable &= building.Walkable;
			}

			if (blocksLight != blockedLight) {
				map.RecalculateLighting(new List<Tile>() { this }, true);
				// Lights nearby may now reach further or less far, e.g. a wall was built next to a torch
				LightCasting.RecastLightsNear(this);
			}
			if (walkable != wasWalkable) {
				map.UpdateRegionsAtTile(this);
			}
			SetWalkSpeed();
		}

		public Entity GetEntityAtLayer(int layer) {
			return entitiesByLayer.GetValueOrDefault(layer);
		}

		// Leaves out blueprints
		public Entity GetBuiltEntityAtLayer(int layer) {
			Entity entity = GetEntityAtLayer(layer);
			return entity != null && TryGetBuiltBuilding(entity, out _) ? entity : null;
		}

		public void AddEntity(Entity entity, int layer) {
			if (entitiesByLayer.TryGetValue(layer, out Entity existing)) {
				if (existing != entity) {
					Debug.LogError($"Trying to add entity {entity.Id} at layer {layer} where entity {existing.Id} already is, at {PositionGrid}");
				}
				return;
			}
			entitiesByLayer.Add(layer, entity);
			PostChangeObject();
		}

		public void RemoveEntity(Entity entity) {
			foreach ((int layer, Entity layerEntity) in entitiesByLayer) {
				if (layerEntity == entity) {
					entitiesByLayer.Remove(layer);
					PostChangeObject();
					return;
				}
			}
		}

		// Blueprints sit on a tile's layer but don't change the tile until they're built
		private static bool TryGetBuiltBuilding(Entity entity, out BuildingComponent building) {
			building = null;
			return !entity.TryGet(out BlueprintMarkerComponent _) && entity.TryGet(out building);
		}

		public bool HasRoof() {
			return roof || GetBuiltEntityAtLayer(BuildingComponent.RoofLayer) != null;
		}

		public void SetRoof(bool roof) {
			this.roof = roof;
		}

		public void SetWalkSpeed() {
			walkSpeed = tileType.walkSpeed;
			if (plant != null && walkSpeed > 0.6f) {
				walkSpeed = 0.6f;
			}
			float? lowestBuildingWalkSpeed = null;
			foreach (Entity entity in entitiesByLayer.Values) {
				// Nobody walks on a roof
				if (TryGetBuiltBuilding(entity, out BuildingComponent building) && building.Layer != BuildingComponent.RoofLayer) {
					lowestBuildingWalkSpeed = Mathf.Min(lowestBuildingWalkSpeed ?? float.MaxValue, building.WalkSpeed);
				}
			}
			// The slowest building overrides the tile's speed
			if (lowestBuildingWalkSpeed.HasValue) {
				walkSpeed = lowestBuildingWalkSpeed.Value;
			}
		}

		public void SetColour(Color newColour, float decimalHour) {
			int hour = Mathf.FloorToInt(decimalHour);
			float currentHourBrightness = Mathf.Max((brightnessAtHour.ContainsKey(hour) ? brightnessAtHour[hour] : 1f), lightSourceBrightness);
			int nextHour = (hour == 23 ? 0 : hour + 1);
			float nextHourBrightness = Mathf.Max((brightnessAtHour.ContainsKey(nextHour) ? brightnessAtHour[nextHour] : 1f), lightSourceBrightness);

			if (primaryLightSource != null) {
				sr.color = Color.Lerp(newColour, primaryLightSource.LightColour + (newColour * (brightnessAtHour.ContainsKey(hour) ? brightnessAtHour[hour] : 1f) * 0.8f), lightSourceBrightness);
			} else {
				sr.color = newColour;
			}
			float colourBrightnessMultiplier = Mathf.Lerp(currentHourBrightness, nextHourBrightness, decimalHour - hour);
			sr.color = new Color(sr.color.r * colourBrightnessMultiplier, sr.color.g * colourBrightnessMultiplier, sr.color.b * colourBrightnessMultiplier, 1f);

			if (plant != null) {
				plant.obj.GetComponent<SpriteRenderer>().color = sr.color;
			}
			brightness = colourBrightnessMultiplier;
		}

		public void SetBrightness(float newBrightness, int hour) {
			brightness = newBrightness;
			SetColour(sr.color, hour);
		}

		public void AddLightSourceBrightness(ILightSource lightSource, float brightness) {
			lightSourceBrightnesses.Add(lightSource, brightness);
			lightSourceBrightness = lightSourceBrightnesses.Max(kvp => kvp.Value);
			primaryLightSource = lightSourceBrightnesses.Aggregate((l, r) => l.Value > r.Value ? l : r).Key;
		}

		public void RemoveLightSourceBrightness(ILightSource lightSource) {
			lightSourceBrightnesses.Remove(lightSource);
			if (lightSourceBrightnesses.Count > 0) {
				lightSourceBrightness = lightSourceBrightnesses.Max(kvp => kvp.Value);
				primaryLightSource = lightSourceBrightnesses.Aggregate((l, r) => l.Value > r.Value ? l : r).Key;
			} else {
				lightSourceBrightness = 0;
				primaryLightSource = null;
			}
		}

		public void SetPrecipitation(float precipitation) {
			this.precipitation = precipitation;
		}

		public float GetPrecipitation() {
			return precipitation;
		}



		public void SetVisible(bool visible) {
			this.visible = visible;

			obj.SetActive(visible);

			if (plant != null) {
				plant.SetVisible(visible);
			}
		}
	}
}
