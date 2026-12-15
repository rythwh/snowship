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
		public Farm farm;

		private float precipitation = 0;
		public float temperature = 0;

		public bool walkable = false;
		public float walkSpeed = 0;

		public bool buildable = false;

		public bool blocksLight = false;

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

		public Dictionary<int, ObjectInstance> objectInstances = new();

		// Entities on this tile, one per layer (BuildingComponent.Layer), blueprints included. Only built ones change
		// walkable, buildable, light and walk speed. Written only through EntityTileService.
		private readonly SortedDictionary<int, Entity> entitiesByLayer = new();
		public IReadOnlyCollection<Entity> Entities => entitiesByLayer.Values;

		public Plant plant;
		public ObjectInstance Plant {
			get {
				objectInstances.TryGetValue(2, out ObjectInstance plant);
				if (plant != null && plant.prefab.groupType == ObjectPrefabGroup.ObjectGroupEnum.Plant) {
					return plant;
				}
				return null;
			}
			set {
				if (Plant != null) {
					RemoveObjectAtLayer(2);
				}
				AddObjectInstanceToLayer(value, value.prefab.layer);
			}
		}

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

		public void SetObject(ObjectInstance instance) {
			AddObjectInstanceToLayer(instance, instance.prefab.layer);
			PostChangeObject();
		}

		public void PostChangeObject() {
			bool wasWalkable = walkable;
			bool blockedLight = blocksLight;

			walkable = tileType.walkable;
			buildable = tileType.buildable;
			blocksLight = tileType.blocksLight;

			// Lowest layer to highest, so the highest object decides buildable (MAP-8)
			foreach (KeyValuePair<int, ObjectInstance> layerToObjectInstance in objectInstances.OrderBy(kvp => kvp.Key)) {
				ObjectInstance objectInstance = layerToObjectInstance.Value;
				if (objectInstance == null) {
					continue;
				}
				buildable = objectInstance.prefab.buildable;
				blocksLight |= objectInstance.prefab.blocksLight;
				walkable &= objectInstance.prefab.walkable;
			}

			int highestObjectLayer = objectInstances.Where(kvp => kvp.Value != null).Select(kvp => kvp.Key).DefaultIfEmpty(int.MinValue).Max();
			foreach ((int layer, Entity entity) in entitiesByLayer) {
				if (!TryGetBuiltBuilding(entity, out BuildingComponent building)) {
					continue;
				}
				if (layer > highestObjectLayer) {
					buildable = building.Buildable;
				}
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

		private void AddObjectInstanceToLayer(ObjectInstance instance, int layer) {
			if (objectInstances.ContainsKey(layer)) { // If the layer exists
				if (objectInstances[layer] != null) { // If the object at the layer exists
					if (instance != null) { // If the object being added exists, throw error
						Debug.LogError("Trying to add object where one already exists at " + PositionGrid);
					} else { // If the object being added is null, set this layer to null
						objectInstances[layer] = null;
					}
				} else { // If the object at the layer does not exist
					objectInstances[layer] = instance;
				}
			} else { // If the layer does not exist
				objectInstances.Add(layer, instance);
			}
		}

		public void RemoveObjectAtLayer(int layer) {
			if (objectInstances.ContainsKey(layer)) {
				ObjectInstance instance = objectInstances[layer];
				if (instance != null) {
					MonoBehaviour.Destroy(instance.obj);
					foreach (Tile additionalTile in instance.additionalTiles) {
						additionalTile.objectInstances[layer] = null;
						additionalTile.PostChangeObject();
					}
					if (instance.prefab.instanceType == ObjectInstance.ObjectInstanceType.Farm) {
						farm = null;
					}
					objectInstances[layer] = null;
				}
			}
			PostChangeObject();
		}

		public void SetObjectInstanceReference(ObjectInstance objectInstanceReference) {
			if (objectInstances.ContainsKey(objectInstanceReference.prefab.layer)) {
				if (objectInstances[objectInstanceReference.prefab.layer] != null) {
					if (objectInstanceReference != null) {
						Debug.LogError("Trying to add object where one already exists at " + obj.transform.position);
					} else {
						objectInstances[objectInstanceReference.prefab.layer] = null;
					}
				} else {
					objectInstances[objectInstanceReference.prefab.layer] = objectInstanceReference;
				}
			} else {
				objectInstances.Add(objectInstanceReference.prefab.layer, objectInstanceReference);
			}
			PostChangeObject();
		}

		public ObjectInstance GetObjectInstanceAtLayer(int layer) {
			if (objectInstances.ContainsKey(layer)) {
				return objectInstances[layer];
			}
			return null;
		}

		public List<ObjectInstance> GetAllObjectInstances() {
			List<ObjectInstance> allObjectInstances = new();
			foreach (KeyValuePair<int, ObjectInstance> kvp in objectInstances) {
				if (kvp.Value != null) {
					allObjectInstances.Add(kvp.Value);
				}
			}
			return allObjectInstances;
		}

		public bool HasRoof() {
			return roof;
		}

		public void SetRoof(bool roof) {
			this.roof = roof;
		}

		public void SetWalkSpeed() {
			walkSpeed = tileType.walkSpeed;
			if (plant != null && walkSpeed > 0.6f) {
				walkSpeed = 0.6f;
			}
			ObjectInstance lowestWalkSpeedObject = objectInstances.Values.Where(o => o != null).OrderBy(o => o.prefab.walkSpeed).FirstOrDefault();
			if (lowestWalkSpeedObject != null) {
				walkSpeed = lowestWalkSpeedObject.prefab.walkSpeed;
			}
			float? lowestBuildingWalkSpeed = null;
			foreach (Entity entity in entitiesByLayer.Values) {
				if (TryGetBuiltBuilding(entity, out BuildingComponent building)) {
					lowestBuildingWalkSpeed = Mathf.Min(lowestBuildingWalkSpeed ?? float.MaxValue, building.WalkSpeed);
				}
			}
			// Like objects, the slowest building overrides the tile's speed; with both, the slower of the two wins
			if (lowestBuildingWalkSpeed.HasValue) {
				walkSpeed = lowestWalkSpeedObject == null ? lowestBuildingWalkSpeed.Value : Mathf.Min(walkSpeed, lowestBuildingWalkSpeed.Value);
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
			foreach (ObjectInstance instance in GetAllObjectInstances()) {
				instance.SetColour(sr.color);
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

			foreach (ObjectInstance objectInstance in GetAllObjectInstances()) {
				objectInstance.SetVisible(visible);
			}
		}
	}
}
