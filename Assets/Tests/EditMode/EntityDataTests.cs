using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Snowship.NEntity;
using Snowship.NJob;
using Snowship.NMaterial;
using Snowship.NResource;
using UnityEngine;
using Material = Snowship.NMaterial.Material;

namespace Snowship.Tests
{
	// The real data files through the real loaders, without a map or the DI container (TEST-1).
	// The factory list mirrors EntityServiceInstaller; EveryComponentTypeHasAFactory catches one that is missing here.
	public class EntityDataTests
	{
		private ResourceProvider resources;
		private JsonEntityRegistry definitions;
		private MaterialRegistry materials;
		private JsonComponentFactoryRegistry factories;
		private JsonEntityLoader loader;
		private EntityCostBridge costBridge;
		private readonly CostService costService = new();
		private readonly StatService statService = new();

		[OneTimeSetUp]
		public void LoadData()
		{
			// The loader fills these legacy statics. Leaving Play mode doesn't reload the domain, so after a Play session
			// they are still full and the loader would add the same keys again.
			ResourceGroup.resourceGroups.Clear();
			ClothingPrefab.clothingPrefabs.Clear();
			resources = new ResourceProvider();
			_ = new ResourceLoader(resources);
			costBridge = new EntityCostBridge(resources);

			definitions = new JsonEntityService().Registry;

			ItemTraitFactoryRegistry traitFactories = new(new IItemTraitFactory[] { new FuelFactory(), new CraftableFactory() });
			JsonMaterialLoader materialLoader = new(traitFactories);
			string materialsJson = File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "BaseGame/Data/materials.json"));
			materials = new MaterialRegistry(JsonConvert.DeserializeObject<List<JsonMaterial>>(materialsJson).Select(materialLoader.JsonToMaterial));

			factories = new JsonComponentFactoryRegistry(new IJsonComponentFactory[] {
				new BaseStatsFactory(),
				new BaseRecipeFactory(),
				new MaterialOptionsFactory(),
				new QualityFactory(),
				new ContainerFactory(),
				new BedFactory(),
				new CraftingFactory(),
				new PlantFactory(resources),
				new BuildingFactory(),
				new RenderingFactory(),
				new LightFactory(),
				new DoorFactory(),
				new TradingPostFactory()
			});
			loader = new JsonEntityLoader(factories, null);
		}

		[Test]
		public void EveryComponentTypeHasAFactory()
		{
			foreach (EEntityComponent type in Enum.GetValues(typeof(EEntityComponent))) {
				Assert.That(factories.TryGet(type, out _), Is.True, $"No factory for {type}; add it here and in EntityServiceInstaller");
			}
		}

		// Every buildable definition builds, every material it offers resolves and gives a cost the legacy inventory
		// can pay (EntityCostBridge), and every sprite sheet it names loads. Was the optional M1 validator.
		[Test]
		public void EveryBuildableDefinitionBuildsWithACostAndSprites()
		{
			List<string> problems = new();
			List<JsonEntity> buildable = definitions.AllEntities.Where(definition => !definition.IsAbstract).ToList();
			// Guards against the file not loading at all (20 definitions on 2026-12-12)
			Assert.That(buildable.Count, Is.GreaterThan(10));

			foreach (JsonEntity definition in buildable) {
				EntityBuildJobParams buildParams = new(definition);
				List<string> materialIds = buildParams.GetMaterialIds(materials);
				foreach (string materialId in materialIds.DefaultIfEmpty(null)) {
					string label = materialId == null ? definition.Id : $"{definition.Id} ({materialId})";
					try {
						Entity entity = loader.BuildFromDef(definition);
						if (materialId != null) {
							Assert.That(materials.TryGet(materialId, out Material material), Is.True, $"unknown material {materialId}");
							entity.AddComponent(new MaterialComponent(material));
						}
						List<Ingredient> cost = costService.ComputeFinalCost(entity);
						// Farm fields are planted for free (the user's choice 2026-12-12)
						if (cost.Count == 0 && definition.Category != "Farm") {
							problems.Add($"{label}: no cost");
						}
						costBridge.ToResourceAmounts(cost);

						if (entity.TryGet(out RenderingComponent rendering)) {
							string path = rendering.GetSpritePath(materialId);
							if (string.IsNullOrEmpty(path) || EntitySpriteLoader.LoadSheet(path).Count == 0) {
								problems.Add($"{label}: sprite sheet '{path}' doesn't load");
							}
						} else {
							problems.Add($"{label}: no Rendering component");
						}
					} catch (Exception e) {
						problems.Add($"{label}: {e.GetType().Name}: {e.Message}");
					}
				}
			}
			Assert.That(problems, Is.Empty, string.Join("\n", problems));
		}

		[Test]
		public void WallMaterialsAreOfferedInTheListedOrder()
		{
			EntityBuildJobParams wall = new(definitions.Get("wall"));
			Assert.That(wall.GetMaterialIds(materials), Is.EqualTo(new[] { "wood", "mudbrick", "brick", "granite", "basalt", "sandstone", "compacted_snow" }));
		}

		[Test]
		public void MaterialModifiersApplyToBuildingStats()
		{
			// Wall base: BuildTime 5, Integrity 1000, Flammability 0. Wood: BuildTime x0.95, Flammability +1. Granite: Integrity x4.
			Entity woodWall = BuildWithMaterial("wall", "wood");
			Assert.That(statService.TryGet(woodWall, EStat.BuildTime, out float buildTime), Is.True);
			Assert.That(buildTime, Is.EqualTo(4.75f).Within(0.0001f));
			statService.TryGet(woodWall, EStat.Flammability, out float flammability);
			Assert.That(flammability, Is.EqualTo(1f).Within(0.0001f));

			Entity graniteWall = BuildWithMaterial("wall", "granite");
			statService.TryGet(graniteWall, EStat.Integrity, out float integrity);
			Assert.That(integrity, Is.EqualTo(4000f).Within(0.0001f));
		}

		[Test]
		public void MaterialCostOverrideReplacesTheRecipe()
		{
			List<ResourceAmount> cost = costBridge.ToResourceAmounts(costService.ComputeFinalCost(BuildWithMaterial("wall", "granite")));
			Assert.That(cost.Count, Is.EqualTo(1));
			Assert.That(cost[0].Resource.type, Is.EqualTo(EResource.Granite));
			Assert.That(cost[0].Amount, Is.EqualTo(5));
		}

		[Test]
		public void TorchAndLampHaveLights()
		{
			Assert.That(loader.BuildFromDef(definitions.Get("torch")).Get<LightComponent>().LightRadius, Is.EqualTo(10));
			Assert.That(loader.BuildFromDef(definitions.Get("wooden_lamp")).Get<LightComponent>().LightRadius, Is.EqualTo(7));
		}

		[Test]
		public void FarmsGrowTheirLegacyCrops()
		{
			// The harvests and days to grow of the farms before entities
			AssertFarm("wheat_farm", 4, ("Wheat", 2, 6), ("Straw", 4, 6));
			AssertFarm("potato_farm", 2, ("Potato", 2, 3));
			AssertFarm("cotton_farm", 4, ("Cotton", 4, 8));
		}

		private void AssertFarm(string id, float days, params (string resource, int min, int max)[] harvest)
		{
			Entity farm = loader.BuildFromDef(definitions.Get(id));
			PlantComponent plant = farm.Get<PlantComponent>();
			Assert.That(plant.GrowthTimeDays, Is.EqualTo(days), id);
			Assert.That(plant.SowCost, Is.Empty, $"{id}: planting is free");
			Assert.That(plant.Harvest.Select(h => (h.Resource.type.ToString(), h.Min, h.Max)), Is.EqualTo(harvest), id);
			RenderingComponent rendering = farm.Get<RenderingComponent>();
			Assert.That(rendering.Mode, Is.EqualTo(ESpriteMode.Growth), id);
			Assert.That(EntitySpriteLoader.LoadSheet(rendering.GetSpritePath(null)).Count, Is.GreaterThan(1), $"{id}: growth stages");
		}

		// Building rules that used to be objects.txt selection modifiers (ENT-17)
		[Test]
		public void PlacementRulesMatchTheOldBuildMenu()
		{
			Dictionary<string, EPlacementRule[]> expected = new() {
				["wooden_dock"] = new[] { EPlacementRule.OnWater, EPlacementRule.NoFarm },
				["wooden_floor"] = new[] { EPlacementRule.NoFarm },
				["brick_floor"] = new[] { EPlacementRule.NoFarm },
				["roof"] = new[] { EPlacementRule.NoRoof, EPlacementRule.NearSupport },
				["wheat_farm"] = new[] { EPlacementRule.NoObjects, EPlacementRule.NoRoof },
				["potato_farm"] = new[] { EPlacementRule.NoObjects, EPlacementRule.NoRoof },
				["cotton_farm"] = new[] { EPlacementRule.NoObjects, EPlacementRule.NoRoof }
			};
			foreach (JsonEntity definition in definitions.AllEntities.Where(definition => !definition.IsAbstract)) {
				BuildingComponent building = loader.BuildFromDef(definition).Get<BuildingComponent>();
				Assert.That(building.PlacementRules, Is.EquivalentTo(expected.GetValueOrDefault(definition.Id, Array.Empty<EPlacementRule>())), definition.Id);
				Assert.That(building.DragOutline, Is.EqualTo(definition.Id is "wall" or "fence"), definition.Id);
				Assert.That(building.FloorUnder, Is.EqualTo(definition.Id == "fence"), definition.Id);
			}
		}

		// The 2x1 gin is drawn centred on its two tiles, whichever way it is turned
		[Test]
		public void SpritesAreCentredOnTheFootprint()
		{
			Entity gin = loader.BuildFromDef(definitions.Get("gin"));
			BuildingComponent building = gin.Get<BuildingComponent>();
			for (int rotation = 0; rotation < 4; rotation++) {
				List<Vector2Int> footprint = building.GetFootprint(rotation).ToList();
				Assert.That(footprint.Count, Is.EqualTo(2));
				Vector2 centre = new(footprint.Average(p => (float)p.x), footprint.Average(p => (float)p.y));
				Assert.That(building.GetCentreOffset(rotation), Is.EqualTo(centre), $"rotation {rotation}");
			}
			List<Sprite> sheet = EntitySpriteLoader.LoadSheet(gin.Get<RenderingComponent>().GetSpritePath(null)).ToList();
			Assert.That(sheet.Select(s => s.rect.width > s.rect.height), Is.EqualTo(new[] { true, false, true, false }));
			Assert.That(loader.BuildFromDef(definitions.Get("wall")).Get<BuildingComponent>().GetCentreOffset(0), Is.EqualTo(Vector2.zero));
		}

		// EatJob asks for these sub-categories by name
		[Test]
		public void ChairsAndTablesHaveTheirSubCategories()
		{
			Assert.That(definitions.Get("wooden_chair").SubCategory, Is.EqualTo("Chairs"));
			Assert.That(definitions.Get("wooden_table").SubCategory, Is.EqualTo("Tables"));
		}

		[Test]
		public void PlantingSeedsAndCropsAreResources()
		{
			foreach (Planting planting in Planting.All) {
				Assert.That(resources.GetResourceByEnum(planting.Seed), Is.Not.Null, planting.Name);
				Assert.That(planting.Plants, Is.Not.Empty, planting.Name);
			}
		}

		[Test]
		public void TradingPostIsOnlyAMarker()
		{
			// Caravans walk to it; it stores and makes nothing (trade gets its own plan)
			Entity post = loader.BuildFromDef(definitions.Get("trading_post"));
			Assert.That(post.TryGet(out TradingPostComponent _), Is.True);
			Assert.That(post.TryGet(out ContainerComponent _), Is.False);
			Assert.That(post.TryGet(out CraftingComponent _), Is.False);
		}

		[Test]
		public void DoorOpenSheetMatchesItsClosedSheet()
		{
			Entity door = loader.BuildFromDef(definitions.Get("wooden_door"));
			string openPath = door.Get<DoorComponent>().OpenSpritePath;
			Assert.That(openPath, Is.Not.Null);
			int closed = Resources.LoadAll<Sprite>(door.Get<RenderingComponent>().GetSpritePath(null)).Length;
			Assert.That(closed, Is.GreaterThan(0));
			// One open sprite per rotation, or a rotated door would draw the wrong one when it opens
			Assert.That(Resources.LoadAll<Sprite>(openPath).Length, Is.EqualTo(closed));
		}

		[Test]
		public void ContainerWithoutALimitAcceptsAnyAmount()
		{
			// entities.json writes 0 for the legacy "Max" weight
			ContainerComponent chest = loader.BuildFromDef(definitions.Get("wooden_chest")).Get<ContainerComponent>();
			Assert.That(chest.Inventory.maxWeight, Is.EqualTo(int.MaxValue));
			Assert.That(chest.Inventory.maxVolume, Is.EqualTo(25000));
		}

		// ENT-18: written by name, and the old integers still read
		[Test]
		public void ComponentTypesAreSavedByNameAndOldIntegersStillLoad()
		{
			string written = JsonConvert.SerializeObject(new JsonEntityComponent { Type = EEntityComponent.Rendering, Data = new JObject() });
			Assert.That(written, Does.Contain("\"Rendering\""));
			Assert.That(JsonConvert.DeserializeObject<JsonEntityComponent>("{\"type\": 9, \"data\": {}}").Type, Is.EqualTo(EEntityComponent.Rendering));
			Assert.That(JsonConvert.DeserializeObject<JsonEntityComponent>("{\"type\": \"Light\", \"data\": {}}").Type, Is.EqualTo(EEntityComponent.Light));
		}

		[Test]
		public void EntitySaveDataSurvivesJson()
		{
			EntitiesSaveData data = new();
			data.Entities.Add(new EntitySaveData {
				Id = 7, DefinitionId = "wooden_chest", X = 3, Y = 4, Rotation = 1, Built = true,
				Components = new Dictionary<string, JObject> { ["Container"] = new JObject { ["resources"] = new JObject { ["Wood"] = 11 } } }
			});
			data.Entities.Add(new EntitySaveData { Id = 8, DefinitionId = "wall", MaterialId = "granite", X = 5, Y = 6 });

			string json = data.ToJson();
			EntitiesSaveData read = EntitiesSaveData.FromJson(json);

			Assert.That(read.ToJson(), Is.EqualTo(json));
			Assert.That(read.Version, Is.EqualTo(EntitiesSaveData.CurrentVersion));
			Assert.That(read.Entities[0].Components["Container"]["resources"]["Wood"].Value<int>(), Is.EqualTo(11));
			Assert.That(read.Entities[1].Built, Is.False);
			// No material and no saved state are left out of the file
			Assert.That(JObject.Parse(json)["entities"][0]["material"], Is.Null);
			Assert.That(JObject.Parse(json)["entities"][1]["components"], Is.Null);
		}

		// Every recipe in materials.json is made at a station a player can build, and everything it takes or makes is a
		// legacy resource the inventories can hold (MaterialResourceBridge)
		[Test]
		public void EveryRecipeIsMadeAtABuildableStationFromLegacyResources()
		{
			CraftingRecipeBook book = new(materials);
			// 22 recipes on 2026-12-12
			Assert.That(book.Recipes.Count, Is.GreaterThan(15));

			List<string> problems = new();
			void CheckMaterial(string recipe, string materialId, int amount)
			{
				if (!materials.TryGet(materialId, out _)) {
					problems.Add($"{recipe}: unknown material {materialId}");
				}
				if (!MaterialResourceBridge.TryGetResourceType(materialId, out _)) {
					problems.Add($"{recipe}: {materialId} isn't a legacy resource");
				}
				if (amount <= 0) {
					problems.Add($"{recipe}: {materialId} amount {amount}");
				}
			}
			foreach (CraftingRecipe recipe in book.Recipes) {
				CheckMaterial(recipe.OutputId, recipe.OutputId, recipe.OutputAmount);
				foreach (CraftingAmount input in recipe.Inputs) {
					CheckMaterial(recipe.OutputId, input.MaterialId, input.Amount);
				}
				if (recipe.Inputs.Count == 0 || recipe.Time <= 0) {
					problems.Add($"{recipe.OutputId}: {recipe.Inputs.Count} inputs, time {recipe.Time}");
				}
				if (recipe.StationIds.Count == 0) {
					problems.Add($"{recipe.OutputId}: no station");
				}
				foreach (string stationId in recipe.StationIds) {
					JsonEntity station = definitions.AllEntities.FirstOrDefault(definition => definition.Id == stationId);
					if (station == null || station.IsAbstract || !station.Components.Any(component => component.Type == EEntityComponent.Crafting)) {
						problems.Add($"{recipe.OutputId}: station {stationId} isn't a buildable definition with a Crafting component");
					}
				}
			}
			foreach (CraftingFuel fuel in book.Fuels) {
				CheckMaterial("fuel", fuel.MaterialId, 1);
			}
			Assert.That(problems, Is.Empty, string.Join("\n", problems));
		}

		[Test]
		public void EveryStationOffersARecipe()
		{
			CraftingRecipeBook book = new(materials);
			List<string> stations = definitions.AllEntities
				.Where(definition => !definition.IsAbstract && definition.Components.Any(component => component.Type == EEntityComponent.Crafting))
				.Select(definition => definition.Id)
				.ToList();
			Assert.That(stations, Is.EquivalentTo(new[] { "furnace", "anvil", "brick_former", "gin", "loom", "splitting_block", "splitting_log" }));
			Assert.That(stations.Where(station => book.GetRecipesFor(station).Count == 0), Is.Empty);
		}

		[Test]
		public void FurnaceSmeltsIronFromOre()
		{
			CraftingRecipe iron = new CraftingRecipeBook(materials).GetRecipesFor("furnace").Single(recipe => recipe.OutputId == "iron");
			Assert.That(iron.Inputs.Select(input => input.ToString()), Is.EqualTo(new[] { "iron_ore:1" }));
			Assert.That(iron.OutputAmount, Is.EqualTo(2));
			Assert.That(iron.Energy, Is.EqualTo(50));
			Assert.That(iron.Time, Is.EqualTo(10));
		}

		private Entity BuildWithMaterial(string definitionId, string materialId)
		{
			Entity entity = loader.BuildFromDef(definitions.Get(definitionId));
			Assert.That(materials.TryGet(materialId, out Material material), Is.True);
			entity.AddComponent(new MaterialComponent(material));
			return entity;
		}
	}
}
