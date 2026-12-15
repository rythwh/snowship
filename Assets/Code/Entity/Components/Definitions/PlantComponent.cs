using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Snowship.NJob;
using Snowship.NResource;
using UnityEngine;

namespace Snowship.NEntity
{
	// Saved by name: never rename (see CLAUDE.md, JSON-serialised enums)
	public enum EPlantState
	{
		// Harvested and waiting to be sown again
		Empty,
		Growing,
		// Ready, waiting for a harvest
		Grown
	}

	// One harvested resource: a random amount from Min to Max (inclusive), as legacy ranges ("Wheat:2-6")
	public readonly struct PlantHarvest
	{
		public Resource Resource { get; }
		public int Min { get; }
		public int Max { get; }

		public PlantHarvest(Resource resource, int min, int max)
		{
			Resource = resource;
			Min = Math.Max(0, min);
			Max = Math.Max(Min, max);
		}
	}

	// A crop on a farm field. Building the field sows it; EntityFarmService grows it, then queues a harvest, then a
	// re-sow. SowCost is empty (free planting, the user's choice 2026-12-12); seeds, the crop itself or an unlock can be
	// added later without changing the flow.
	public class PlantComponent : ISaveableComponent
	{
		// Days of growth in full light at the best rain and temperature
		public float GrowthTimeDays { get; }
		public IReadOnlyList<ResourceAmount> SowCost { get; }
		public IReadOnlyList<PlantHarvest> Harvest { get; }

		public EPlantState State { get; private set; } = EPlantState.Growing;
		// Growth so far, in game minutes at full conditions
		public float Growth { get; private set; }
		// The sow or harvest job queued for this plant, if any
		public IJob CurrentJob { get; internal set; }

		private const float MinutesPerDay = 24 * 60;

		public float GrowthTarget => GrowthTimeDays * MinutesPerDay;
		public float Progress => State switch {
			EPlantState.Empty => 0,
			EPlantState.Grown => 1,
			_ => GrowthTarget > 0 ? Mathf.Clamp01(Growth / GrowthTarget) : 1
		};

		public PlantComponent(float growthTimeDays, IReadOnlyList<ResourceAmount> sowCost, IReadOnlyList<PlantHarvest> harvest)
		{
			GrowthTimeDays = Mathf.Max(0, growthTimeDays);
			SowCost = sowCost ?? Array.Empty<ResourceAmount>();
			Harvest = harvest ?? Array.Empty<PlantHarvest>();
		}

		// The growth sprite for a sheet of the given size: the sheet's stages spread over the growth
		public int GetSpriteIndex(int sheetCount)
		{
			if (sheetCount <= 1) {
				return 0;
			}
			return Mathf.Clamp(Mathf.FloorToInt(Progress * sheetCount), 0, sheetCount - 1);
		}

		// Adds growth; true when it just became Grown
		internal bool Grow(float minutes)
		{
			if (State != EPlantState.Growing || minutes <= 0) {
				return false;
			}
			Growth += minutes;
			if (Growth < GrowthTarget) {
				return false;
			}
			Growth = GrowthTarget;
			State = EPlantState.Grown;
			return true;
		}

		internal void Sow()
		{
			State = EPlantState.Growing;
			Growth = 0;
		}

		internal void Harvested()
		{
			State = EPlantState.Empty;
			Growth = 0;
		}

		public void OnDetach()
		{
			IJob job = CurrentJob;
			CurrentJob = null;
			job?.Cancel();
		}

		public string SaveKey => "Plant";

		// {"state": "Growing", "growth": 1234.5}. Null for a freshly sown plant (the state a built field starts in).
		public JObject SaveState()
		{
			if (State == EPlantState.Growing && Growth <= 0) {
				return null;
			}
			JObject state = new() { ["state"] = State.ToString() };
			if (State == EPlantState.Growing) {
				state["growth"] = Growth;
			}
			return state;
		}

		public void LoadState(JObject state, EntityLoadContext context)
		{
			if (!Enum.TryParse(state.Value<string>("state"), false, out EPlantState savedState)) {
				Debug.LogWarning($"Plant had unknown state '{state.Value<string>("state")}' in its save; starts growing again");
				savedState = EPlantState.Growing;
			}
			State = savedState;
			Growth = State == EPlantState.Growing ? Mathf.Clamp(state.Value<float?>("growth") ?? 0, 0, GrowthTarget) : 0;
		}
	}
}
