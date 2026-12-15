using System;
using System.Collections.Generic;
using System.Linq;
using Snowship.NMap.NTile;
using Snowship.NMap;
using Snowship.NResource;
using Snowship.NTime;
using Snowship.NUtilities;
using UnityEngine;

namespace Snowship.NJob
{
	[RegisterJob("Terraform", "Plants", "Plant")]
	public class PlantJobDefinition : JobDefinition<PlantJob>
	{
		public override Func<Tile, int, bool>[] SelectionConditions { get; protected set; } = {
			NSelection.SelectionConditions.Walkable,
			NSelection.SelectionConditions.Buildable,
			NSelection.SelectionConditions.NoObjects,
			NSelection.SelectionConditions.NoRoof,
			NSelection.SelectionConditions.NoPlant,
			NSelection.SelectionConditions.NoSameLayerJobs
		};

		public PlantJobDefinition(IGroupItem group, IGroupItem subGroup, string name) : base(group, subGroup, name) {
		}
	}

	// What the Plant job can plant: the seed it uses up, and the plants it can become (each with the resource it bears,
	// if any), of which the tile's biome picks one
	public class Planting
	{
		public string Name { get; }
		public EResource Seed { get; }
		public IReadOnlyDictionary<Plant.PlantEnum, EResource?> Plants { get; }

		private Planting(string name, EResource seed, Dictionary<Plant.PlantEnum, EResource?> plants) {
			Name = name;
			Seed = seed;
			Plants = plants;
		}

		public static readonly IReadOnlyList<Planting> All = new List<Planting> {
			new("Tree", EResource.TreeSeed, new Dictionary<Plant.PlantEnum, EResource?> {
				{ Plant.PlantEnum.WideTree, null },
				{ Plant.PlantEnum.ThinTree, null },
				{ Plant.PlantEnum.PalmTree, null }
			}),
			new("Bush", EResource.BushSeed, new Dictionary<Plant.PlantEnum, EResource?> { { Plant.PlantEnum.Bush, null } }),
			new("Cactus", EResource.CactusSeed, new Dictionary<Plant.PlantEnum, EResource?> { { Plant.PlantEnum.Cactus, null } }),
			new("Apple Tree", EResource.AppleSeed, new Dictionary<Plant.PlantEnum, EResource?> { { Plant.PlantEnum.WideTree, EResource.Apple } }),
			new("Blueberry Bush", EResource.Blueberry, new Dictionary<Plant.PlantEnum, EResource?> { { Plant.PlantEnum.Bush, EResource.Blueberry } })
		};

		public bool GrowsOn(Tile tile) {
			return tile.biome != null && Plants.Keys.Any(tile.biome.plantChances.ContainsKey);
		}

		public Sprite GetSprite() {
			(Plant.PlantEnum plant, EResource? harvest) = Plants.First();
			PlantPrefab prefab = PlantPrefab.GetPlantPrefabByEnum(plant);
			return harvest.HasValue
				? prefab.harvestResourceSprites[GameManager.Get<IResourceQuery>().GetResourceByEnum(harvest.Value)][false].First()
				: prefab.fullSprites.First();
		}
	}

	public class PlantJobParams : IJobParams
	{
		public List<Func<Tile, int, bool>> SelectionConditions { get; }
		public Sprite JobPreviewSprite => Planting.GetSprite();

		public Planting Planting { get; set; } = Planting.All[0];

		public PlantJobParams() {
			SelectionConditions = new List<Func<Tile, int, bool>> { (tile, _) => Planting.GrowsOn(tile) };
		}
	}

	public class PlantJob : Job<PlantJobDefinition>
	{
		private readonly Planting planting;

		public PlantJob(Tile tile, PlantJobParams args) : base(tile) {
			planting = args.Planting;

			TargetName = planting.Name;
			Description = $"Planting a {planting.Name}.";

			RequiredResources.Add(new ResourceAmount(GameManager.Get<IResourceQuery>().GetResourceByEnum(planting.Seed), 1));
		}

		protected override void OnJobFinished() {
			base.OnJobFinished();

			Dictionary<Plant.PlantEnum, float> plantChances = Tile.biome.plantChances
				.Where(plantChance => planting.Plants.ContainsKey(plantChance.Key))
				.ToDictionary(p => p.Key, p => p.Value);
			if (plantChances.Count == 0) {
				return;
			}

			float totalPlantChanceWeight = plantChances.Sum(plantChance => plantChance.Value);
			float randomRangeValue = Random.Range(0, totalPlantChanceWeight);
			float iterativeTotal = 0;
			Plant.PlantEnum chosenPlantEnum = plantChances.First().Key;
			foreach ((Plant.PlantEnum plant, float chance) in plantChances) {
				if (randomRangeValue >= iterativeTotal && randomRangeValue <= iterativeTotal + chance) {
					chosenPlantEnum = plant;
					break;
				}
				iterativeTotal += chance;
			}

			EResource? harvest = planting.Plants[chosenPlantEnum];
			Tile.SetPlant(
				false,
				new Plant(
					PlantPrefab.GetPlantPrefabByEnum(chosenPlantEnum),
					Tile,
					true,
					false,
					harvest.HasValue ? GameManager.Get<IResourceQuery>().GetResourceByEnum(harvest.Value) : null
				)
			);
			GameManager.Get<IMapQuery>().Map.UpdateGlobalLighting(GameManager.Get<TimeManager>().Time.DecimalHour, true);
		}
	}
}
