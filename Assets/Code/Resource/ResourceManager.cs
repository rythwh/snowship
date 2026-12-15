using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using Snowship.NMap;
using Snowship.NMap.NTile;
using Snowship.NCaravan;
using Snowship.NColonist;
using Snowship.NColony;
using Snowship.NEntity;
using Snowship.NJob;
using Snowship.NMap.Models.Geography;
using Snowship.NPersistence;
using Snowship.NPlanet;
using Snowship.NResource.NInventory;
using Snowship.NTime;
using Snowship.NUniverse;
using Snowship.NUtilities;
using UnityEngine;
using VContainer.Unity;

namespace Snowship.NResource
{
	[UsedImplicitly]
	public class ResourceManager : IStartable, IPostStartable, IDisposable
	{
		private readonly TimeManager timeM;
		private readonly JobManager jobM;
		private readonly IColonistQuery colonistQuery;
		private readonly UniverseManager universeM;
		private readonly PlanetManager planetM;
		private readonly ColonyManager colonyM;
		private readonly CaravanManager caravanM;
		private readonly ResourceLoader resourceLoader;
		private readonly IResourceQuery resourceQuery;
		private readonly IWorldObjectQuery worldObjectQuery;
		private readonly IEntityEvents entityEvents;

		public Sprite selectionCornersSprite;
		public Sprite whiteSquareSprite;
		public GameObject colonyObj;
		public GameObject tileImage;
		public GameObject objectDataPanel;

		public event Action OnResourceTotalsUpdated;

		private static readonly List<string> locationNames = new();

		public ResourceManager(
			TimeManager timeM,
			JobManager jobM,
			IColonistQuery colonistQuery,
			UniverseManager universeM,
			PlanetManager planetM,
			ColonyManager colonyM,
			CaravanManager caravanM,
			ResourceLoader resourceLoader,
			IResourceQuery resourceQuery,
			IWorldObjectQuery worldObjectQuery,
			IEntityEvents entityEvents
		)
		{
			this.timeM = timeM;
			this.jobM = jobM;
			this.colonistQuery = colonistQuery;
			this.universeM = universeM;
			this.planetM = planetM;
			this.colonyM = colonyM;
			this.caravanM = caravanM;
			this.resourceLoader = resourceLoader;
			this.resourceQuery = resourceQuery;
			this.worldObjectQuery = worldObjectQuery;
			this.entityEvents = entityEvents;
		}

		// Not async, so the static data below is there before anything that waits a frame can ask for it (FLOW-7)
		public void Start()
		{
			SetResourceReferences();
			CreatePlantPrefabs();
			LoadLocationNames();

			TileType.InitializeTileTypes();
			Biome.InitializeBiomes();
			ResourceVein.InitializeResourceVeins();

			Inventory.AnyInventoryChanged += OnAnyInventoryChanged;
			entityEvents.OnEntityBuilt += OnEntityBuiltOrUnbuilt;
			entityEvents.OnEntityUnbuilt += OnEntityBuiltOrUnbuilt;
		}

		public void PostStart()
		{
			timeM.OnTimeChanged += OnTimeChanged;
		}

		public void Dispose()
		{
			timeM.OnTimeChanged -= OnTimeChanged;
			Inventory.AnyInventoryChanged -= OnAnyInventoryChanged;
			entityEvents.OnEntityBuilt -= OnEntityBuiltOrUnbuilt;
			entityEvents.OnEntityUnbuilt -= OnEntityBuiltOrUnbuilt;
		}

		private void OnTimeChanged(SimulationDateTime time)
		{
			GrowPlants();
		}

		private void SetResourceReferences()
		{
			selectionCornersSprite = Resources.Load<Sprite>(@"UI/selectionCorners");
			whiteSquareSprite = Resources.Load<Sprite>(@"UI/white-square");
			colonyObj = Resources.Load<GameObject>(@"UI/UIElements/ColonyObj");
			tileImage = Resources.Load<GameObject>(@"UI/UIElements/TileInfoElement-TileImage");
			objectDataPanel = Resources.Load<GameObject>(@"UI/UIElements/TileInfoElement-ObjectData-Panel");
		}

		// An entity container joins or leaves the totals when it is built or taken off the map
		private void OnEntityBuiltOrUnbuilt(Entity entity)
		{
			if (entity.TryGet(out ContainerComponent _)) {
				CalculateResourceTotals();
			}
		}

		private void OnAnyInventoryChanged()
		{
			CalculateResourceTotals();
		}

		public void CalculateResourceTotals()
		{
			foreach (Resource resource in resourceQuery.GetResources()) {
				resource.SetWorldTotalAmount(0);
				resource.SetColonistsTotalAmount(0);
				resource.SetContainerTotalAmount(0);
				resource.SetUnreservedContainerTotalAmount(0);
				resource.SetAvailableAmount(0);
			}

			foreach (Colonist colonist in colonistQuery.Colonists) {
				foreach (ResourceAmount resourceAmount in colonist.Inventory.resources) {
					resourceAmount.Resource.AddToWorldTotalAmount(resourceAmount.Amount);
					resourceAmount.Resource.AddToColonistsTotalAmount(resourceAmount.Amount);
				}
				foreach (ReservedResources reservedResources in colonist.Inventory.reservedResources) {
					foreach (ResourceAmount resourceAmount in reservedResources.resources) {
						resourceAmount.Resource.AddToWorldTotalAmount(resourceAmount.Amount);
						resourceAmount.Resource.AddToColonistsTotalAmount(resourceAmount.Amount);
					}
				}
			}
			foreach (IContainer container in worldObjectQuery.GetContainers()) {
				foreach (ResourceAmount resourceAmount in container.Inventory.resources) {
					resourceAmount.Resource.AddToWorldTotalAmount(resourceAmount.Amount);
					resourceAmount.Resource.AddToContainerTotalAmount(resourceAmount.Amount);
					resourceAmount.Resource.AddToUnreservedContainerTotalAmount(resourceAmount.Amount);
				}
				foreach (ReservedResources reservedResources in container.Inventory.reservedResources) {
					foreach (ResourceAmount resourceAmount in reservedResources.resources) {
						resourceAmount.Resource.AddToWorldTotalAmount(resourceAmount.Amount);
						resourceAmount.Resource.AddToContainerTotalAmount(resourceAmount.Amount);
					}
				}
			}
			foreach (Resource resource in resourceQuery.GetResources()) {
				resource.CalculateAvailableAmount();
			}

			OnResourceTotalsUpdated?.Invoke();
		}

		public List<ResourceAmount> GetFilteredResources(bool colonistInventory, bool colonistReserved, bool containerInventory, bool containerReserved)
		{
			List<ResourceAmount> returnResources = new();
			if (colonistInventory || colonistReserved) {
				foreach (Colonist colonist in colonistQuery.Colonists) {
					if (colonistInventory) {
						foreach (ResourceAmount resourceAmount in colonist.Inventory.resources) {
							ResourceAmount existingResourceAmount = returnResources.Find(ra => ra.Resource == resourceAmount.Resource);
							if (existingResourceAmount == null) {
								returnResources.Add(new ResourceAmount(resourceAmount.Resource, resourceAmount.Amount));
							} else {
								existingResourceAmount.Amount += resourceAmount.Amount;
							}
						}
					}
					if (colonistReserved) {
						foreach (ReservedResources reservedResources in colonist.Inventory.reservedResources) {
							foreach (ResourceAmount resourceAmount in reservedResources.resources) {
								ResourceAmount existingResourceAmount = returnResources.Find(ra => ra.Resource == resourceAmount.Resource);
								if (existingResourceAmount == null) {
									returnResources.Add(new ResourceAmount(resourceAmount.Resource, resourceAmount.Amount));
								} else {
									existingResourceAmount.Amount += resourceAmount.Amount;
								}
							}
						}
					}
				}
			}
			if (containerInventory || containerReserved) {
				foreach (IContainer container in worldObjectQuery.GetContainers()) {
					if (containerInventory) {
						foreach (ResourceAmount resourceAmount in container.Inventory.resources) {
							ResourceAmount existingResourceAmount = returnResources.Find(ra => ra.Resource == resourceAmount.Resource);
							if (existingResourceAmount == null) {
								returnResources.Add(new ResourceAmount(resourceAmount.Resource, resourceAmount.Amount));
							} else {
								existingResourceAmount.Amount += resourceAmount.Amount;
							}
						}
					}
					if (containerReserved) {
						foreach (ReservedResources reservedResources in container.Inventory.reservedResources) {
							foreach (ResourceAmount resourceAmount in reservedResources.resources) {
								ResourceAmount existingResourceAmount = returnResources.Find(ra => ra.Resource == resourceAmount.Resource);
								if (existingResourceAmount == null) {
									returnResources.Add(new ResourceAmount(resourceAmount.Resource, resourceAmount.Amount));
								} else {
									existingResourceAmount.Amount += resourceAmount.Amount;
								}
							}
						}
					}
				}
			}
			return returnResources;
		}

		private enum PlantGroupPropertyEnum
		{
			PlantGroup,
			Type,
			Plants
		}

		private enum PlantPropertyEnum
		{
			Plant,
			Type,
			Living,
			Integrity,
			Seed,
			//PlantJob, // TODO Use this?
			ReturnResources,
			HarvestResources
		}

		private void CreatePlantPrefabs()
		{
			List<KeyValuePair<string, object>> plantGroupProperties = PersistenceUtilities.GetKeyValuePairsFromLines(Resources.Load<TextAsset>(@"Data/plants").text.Split('\n').ToList());
			foreach (KeyValuePair<string, object> plantGroupProperty in plantGroupProperties) {
				switch ((PlantGroupPropertyEnum)Enum.Parse(typeof(PlantGroupPropertyEnum), plantGroupProperty.Key)) {
					case PlantGroupPropertyEnum.PlantGroup:

						PlantGroup plantGroup = ParsePlantGroup(plantGroupProperty);
						PlantGroup.plantGroups.Add(plantGroup.type, plantGroup);

						break;
					default:
						Debug.LogError("Unknown plant group property: " + plantGroupProperty.Key + " " + plantGroupProperty.Value);
						break;

				}
			}
		}

		private PlantGroup ParsePlantGroup(KeyValuePair<string, object> plantGroupProperty)
		{

			PlantGroup.PlantGroupEnum? groupType = null;
			List<PlantPrefab> prefabs = new();

			foreach (KeyValuePair<string, object> plantGroupSubProperty in (List<KeyValuePair<string, object>>)plantGroupProperty.Value) {
				switch ((PlantGroupPropertyEnum)Enum.Parse(typeof(PlantGroupPropertyEnum), plantGroupSubProperty.Key)) {
					case PlantGroupPropertyEnum.Type:
						groupType = (PlantGroup.PlantGroupEnum)Enum.Parse(typeof(PlantGroup.PlantGroupEnum), (string)plantGroupSubProperty.Value);
						break;
					case PlantGroupPropertyEnum.Plants:
						foreach (KeyValuePair<string, object> plantProperty in (List<KeyValuePair<string, object>>)plantGroupSubProperty.Value) {
							switch ((PlantPropertyEnum)Enum.Parse(typeof(PlantPropertyEnum), plantProperty.Key)) {
								case PlantPropertyEnum.Plant:

									PlantPrefab plantPrefab = ParsePlantPrefab(groupType, plantProperty);
									prefabs.Add(plantPrefab);
									PlantPrefab.plantPrefabs.Add(plantPrefab.type, plantPrefab);

									break;
								default:
									Debug.LogError("Unknown plant property: " + plantProperty.Key + " " + plantProperty.Value);
									break;
							}
						}
						break;
					default:
						Debug.LogError("Unknown plant group sub property: " + plantGroupSubProperty.Key + " " + plantGroupSubProperty.Value);
						break;
				}

			}

			return new PlantGroup(
				groupType.GetValueOrDefault(),
				prefabs
			);
		}

		private PlantPrefab ParsePlantPrefab(PlantGroup.PlantGroupEnum? groupType, KeyValuePair<string, object> plantProperty)
		{

			Plant.PlantEnum? type = null;
			bool? living = null;
			int? integrity = null;
			Resource seed = null;
			List<ResourceRange> returnResources = new();
			List<ResourceRange> harvestResources = new();

			foreach (KeyValuePair<string, object> plantSubProperty in (List<KeyValuePair<string, object>>)plantProperty.Value) {
				switch ((PlantPropertyEnum)Enum.Parse(typeof(PlantPropertyEnum), plantSubProperty.Key)) {
					case PlantPropertyEnum.Type:
						type = (Plant.PlantEnum)Enum.Parse(typeof(Plant.PlantEnum), (string)plantSubProperty.Value);
						break;
					case PlantPropertyEnum.Living:
						living = bool.Parse((string)plantSubProperty.Value);
						break;
					case PlantPropertyEnum.Integrity:
						integrity = int.Parse((string)plantSubProperty.Value);
						break;
					case PlantPropertyEnum.Seed:
						seed = resourceQuery.GetResourceByString((string)plantSubProperty.Value);
						break;
					case PlantPropertyEnum.ReturnResources:
						foreach (string resourceRangeString in ((string)plantSubProperty.Value).Split(',')) {
							Resource resource = resourceQuery.GetResourceByString(resourceRangeString.Split(':')[0]);
							int min = int.Parse(resourceRangeString.Split(':')[1].Split('-')[0]);
							int max = int.Parse(resourceRangeString.Split(':')[1].Split('-')[1]);
							returnResources.Add(new ResourceRange(resource, min, max));
						}
						break;
					case PlantPropertyEnum.HarvestResources:
						foreach (string resourceRangeString in ((string)plantSubProperty.Value).Split(',')) {
							Resource resource = resourceQuery.GetResourceByString(resourceRangeString.Split(':')[0]);
							int min = int.Parse(resourceRangeString.Split(':')[1].Split('-')[0]);
							int max = int.Parse(resourceRangeString.Split(':')[1].Split('-')[1]);
							harvestResources.Add(new ResourceRange(resource, min, max));
						}
						break;
					default:
						Debug.LogError("Unknown plant sub property: " + plantSubProperty.Key + " " + plantSubProperty.Value);
						break;
				}
			}

			System.Diagnostics.Debug.Assert(type != null, nameof(type) + " != null");
			System.Diagnostics.Debug.Assert(groupType != null, nameof(groupType) + " != null");
			System.Diagnostics.Debug.Assert(living != null, nameof(living) + " != null");
			System.Diagnostics.Debug.Assert(integrity != null, nameof(integrity) + " != null");

			return new PlantPrefab(
				type.Value,
				groupType.Value,
				living.Value,
				integrity.Value,
				seed,
				returnResources,
				harvestResources
			);
		}

		private void GrowPlants()
		{
			List<Plant> growPlants = new();
			foreach (Plant plant in Plant.smallPlants) {
				plant.growthProgress += 1;
				if (plant.growthProgress > SimulationDateTime.DayLengthSeconds * 4) {
					if (Random.Range(0, 100) < 0.01f * (plant.growthProgress / SimulationDateTime.DayLengthSeconds * 4)) {
						growPlants.Add(plant);
					}
				}
			}
			foreach (Plant plant in growPlants) {
				plant.Grow();
			}
		}

		private void LoadLocationNames()
		{
			locationNames.AddRange(Resources.Load<TextAsset>(@"Data/names-locations").text.Split('\n').Select(StringUtilities.RemoveNonAlphanumericChars).ToList());
		}

		public string GetRandomLocationName()
		{
			string[] filteredLocationNames = locationNames
				.Where(name => universeM.universe == null || name != universeM.universe.name)
				.Where(name => planetM.planet == null || name != planetM.planet.name)
				.Where(name => colonyM.colony == null || name != colonyM.colony.Name)
				.Where(name => caravanM.caravans.Find(c => c.location.Name == name) == null)
				.ToArray();

			return filteredLocationNames.RandomElement();
		}
	}
}
