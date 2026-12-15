using System;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Snowship.NEntity;
using UnityEngine;
using UnityEngine.TestTools;

namespace Snowship.Tests
{
	// Farm field growth (PlantComponent) and the legacy growth formulas EntityFarmService uses
	public class FarmTests
	{
		private static PlantComponent Plant(float days = 2) => new(days, Array.Empty<Snowship.NResource.ResourceAmount>(), Array.Empty<PlantHarvest>());

		[Test]
		public void APlantGrowsThenWaitsForItsHarvestThenForSowing()
		{
			PlantComponent plant = Plant(2);
			// Built fields start sown
			Assert.That(plant.State, Is.EqualTo(EPlantState.Growing));
			Assert.That(plant.GrowthTarget, Is.EqualTo(2 * 24 * 60));

			Assert.That(plant.Grow(1440), Is.False);
			Assert.That(plant.Progress, Is.EqualTo(0.5f).Within(0.0001f));
			Assert.That(plant.Grow(2000), Is.True, "becomes Grown");
			Assert.That(plant.State, Is.EqualTo(EPlantState.Grown));
			Assert.That(plant.Grow(10), Is.False, "a grown plant doesn't grow");

			plant.Harvested();
			Assert.That(plant.State, Is.EqualTo(EPlantState.Empty));
			Assert.That(plant.Progress, Is.EqualTo(0));
			plant.Sow();
			Assert.That(plant.State, Is.EqualTo(EPlantState.Growing));
			Assert.That(plant.Growth, Is.EqualTo(0));
		}

		[Test]
		public void GrowthSpritesSpreadOverTheGrowth()
		{
			PlantComponent plant = Plant(1);
			Assert.That(plant.GetSpriteIndex(10), Is.EqualTo(0));
			plant.Grow(1440 * 0.55f);
			Assert.That(plant.GetSpriteIndex(10), Is.EqualTo(5));
			plant.Grow(1440);
			Assert.That(plant.GetSpriteIndex(10), Is.EqualTo(9), "grown shows the last stage");
			plant.Harvested();
			Assert.That(plant.GetSpriteIndex(10), Is.EqualTo(0));
			Assert.That(plant.GetSpriteIndex(1), Is.EqualTo(0));
		}

		[Test]
		public void PlantStateSurvivesSaving()
		{
			PlantComponent plant = Plant(2);
			Assert.That(plant.SaveState(), Is.Null, "a freshly sown field saves nothing");

			plant.Grow(100.5f);
			PlantComponent growing = Plant(2);
			growing.LoadState(plant.SaveState(), new EntityLoadContext(null, null));
			Assert.That(growing.State, Is.EqualTo(EPlantState.Growing));
			Assert.That(growing.Growth, Is.EqualTo(100.5f).Within(0.0001f));

			plant.Grow(9999);
			PlantComponent grown = Plant(2);
			grown.LoadState(plant.SaveState(), new EntityLoadContext(null, null));
			Assert.That(grown.State, Is.EqualTo(EPlantState.Grown));

			plant.Harvested();
			PlantComponent empty = Plant(2);
			empty.LoadState(plant.SaveState(), new EntityLoadContext(null, null));
			Assert.That(empty.State, Is.EqualTo(EPlantState.Empty));
		}

		[Test]
		public void AnUnknownSavedStateStartsGrowing()
		{
			PlantComponent plant = Plant(2);
			LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("unknown state 'Wilted'"));
			plant.LoadState(new JObject { ["state"] = "Wilted" }, new EntityLoadContext(null, null));
			Assert.That(plant.State, Is.EqualTo(EPlantState.Growing));
		}

		[Test]
		public void GrowthIsBestInWarmRainyWeather()
		{
			Assert.That(EntityFarmService.CalculatePrecipitationMultiplier(0.7f), Is.EqualTo(1f).Within(0.0001f));
			Assert.That(EntityFarmService.CalculatePrecipitationMultiplier(0.2f), Is.EqualTo(0.5f).Within(0.0001f));
			Assert.That(EntityFarmService.CalculatePrecipitationMultiplier(0f), Is.EqualTo(0.02f).Within(0.0001f));
			Assert.That(EntityFarmService.CalculatePrecipitationMultiplier(1f), Is.EqualTo(0.19f).Within(0.0001f));

			Assert.That(EntityFarmService.CalculateTemperatureMultiplier(20), Is.EqualTo(1f));
			Assert.That(EntityFarmService.CalculateTemperatureMultiplier(2.5f), Is.EqualTo(0.5f).Within(0.0001f));
			Assert.That(EntityFarmService.CalculateTemperatureMultiplier(-10), Is.EqualTo(0f));
			Assert.That(EntityFarmService.CalculateTemperatureMultiplier(40), Is.EqualTo(0.5f).Within(0.0001f));
			Assert.That(EntityFarmService.CalculateTemperatureMultiplier(60), Is.EqualTo(0f));
		}
	}
}
