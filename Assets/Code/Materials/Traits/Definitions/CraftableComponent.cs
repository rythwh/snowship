using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using Snowship.NEntity;
using VContainer;

namespace Snowship.NMaterial
{
	public class CraftableFactory : IItemTraitFactory
	{
		public ETrait Id => ETrait.Craftable;

		public IItemTraitBlueprint Parse(JsonArgs args)
		{
			JArray materialAmountArray = args.GetArrayOrDefault("materialsToCraft");
			List<JsonMaterialAmount> materialsToCraft = materialAmountArray != null
				? materialAmountArray.ToObject<List<JsonMaterialAmount>>()
				: new List<JsonMaterialAmount>();

			return new CraftableBlueprint(
				ParseStationIds(args.GetStringOrDefault("craftWithEntities", string.Empty)),
				args.GetIntOrDefault("energyRequired", 0),
				materialsToCraft,
				args.GetIntOrDefault("time", 0),
				args.GetIntOrDefault("output", 0),
				args.GetBoolOrDefault("activeCrafting", true)
			);
		}

		// "brick_former,furnace": the entity definition ids of the stations that make it
		public static IReadOnlyList<string> ParseStationIds(string craftWithEntities)
		{
			return craftWithEntities
				.Split(',', StringSplitOptions.RemoveEmptyEntries)
				.Select(id => id.Trim())
				.Where(id => id.Length > 0)
				.ToList();
		}
	}

	// A material's recipe. CraftingRecipeBook turns these into the recipes a station offers.
	public class CraftableBlueprint : IItemTraitBlueprint
	{
		// Entity definition ids, e.g. "furnace"
		public IReadOnlyList<string> CraftWithEntities { get; }
		public int EnergyRequired { get; }
		public List<JsonMaterialAmount> MaterialsToCraft { get; }
		// Game minutes of work
		public int Time { get; }
		// How many units one craft makes
		public int Output { get; }
		// False: the station would work unattended once loaded. Not implemented yet; every craft is worked (ENT-20).
		public bool ActiveCrafting { get; }

		public CraftableBlueprint(
			IReadOnlyList<string> craftWithEntities,
			int energyRequired,
			List<JsonMaterialAmount> materialsToCraft,
			int time,
			int output,
			bool activeCrafting
		) {
			CraftWithEntities = craftWithEntities;
			EnergyRequired = energyRequired;
			MaterialsToCraft = materialsToCraft;
			Time = time;
			Output = output;
			ActiveCrafting = activeCrafting;
		}

		public IComponent Create(IObjectResolver resolver)
		{
			MaterialRegistry materialRegistry = resolver.Resolve<IMaterialProvider>().Registry;

			return new CraftableComponent(
				CraftWithEntities,
				EnergyRequired,
				MaterialsToCraft.Select(jma => new MaterialAmount(materialRegistry.Get(jma.Id), jma.Amount)).ToList(),
				Time,
				Output,
				ActiveCrafting
			);
		}
	}

	public class CraftableComponent : IComponent
	{
		public IReadOnlyList<string> CraftWithEntities { get; }
		public int EnergyRequired { get; }
		public List<MaterialAmount> MaterialsToCraft { get; }
		public int Time { get; }
		public int Output { get; }
		public bool ActiveCrafting { get; }

		public CraftableComponent(
			IReadOnlyList<string> craftWithEntities,
			int energyRequired,
			List<MaterialAmount> materialsToCraft,
			int time,
			int output,
			bool activeCrafting
		) {
			CraftWithEntities = craftWithEntities;
			EnergyRequired = energyRequired;
			MaterialsToCraft = materialsToCraft;
			Time = time;
			Output = output;
			ActiveCrafting = activeCrafting;
		}

		public void OnAttach(Entity entity) { }
		public void OnDetach() { }
	}
}
