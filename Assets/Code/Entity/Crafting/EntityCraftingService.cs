using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using Snowship.NJob;
using Snowship.NMaterial;
using Snowship.NResource;
using Snowship.NTime;
using UnityEngine;
using VContainer.Unity;

namespace Snowship.NEntity
{
	// Every game minute, each built station that is on and idle starts its first order that wants more and whose inputs
	// and fuel the colony has. The entity side of CraftingObject.Update; one craft per station at a time.
	[UsedImplicitly]
	public class EntityCraftingService : IInitializable, IDisposable
	{
		private readonly IEntityQuery entityQuery;
		private readonly IEntityEvents entityEvents;
		private readonly TimeManager timeM;
		private readonly JobManager jobM;
		private readonly MaterialResourceBridge resourceBridge;
		private readonly IMaterialProvider materialProvider;

		private CraftingRecipeBook recipes;

		// materials.json loads asynchronously, so the book is built on first use
		public CraftingRecipeBook Recipes => recipes ??= new CraftingRecipeBook(materialProvider.Registry);

		public EntityCraftingService(
			IEntityQuery entityQuery,
			IEntityEvents entityEvents,
			TimeManager timeM,
			JobManager jobM,
			MaterialResourceBridge resourceBridge,
			IMaterialProvider materialProvider
		) {
			this.entityQuery = entityQuery;
			this.entityEvents = entityEvents;
			this.timeM = timeM;
			this.jobM = jobM;
			this.resourceBridge = resourceBridge;
			this.materialProvider = materialProvider;
		}

		public void Initialize()
		{
			timeM.OnTimeChanged += OnTimeChanged;
			entityEvents.OnEntityUnbuilt += OnEntityUnbuilt;
		}

		public void Dispose()
		{
			timeM.OnTimeChanged -= OnTimeChanged;
			entityEvents.OnEntityUnbuilt -= OnEntityUnbuilt;
		}

		// The recipes a station offers, in materials.json order
		public IReadOnlyList<CraftingRecipe> GetRecipes(CraftingComponent station)
		{
			return station.DefinitionId == null ? Array.Empty<CraftingRecipe>() : Recipes.GetRecipesFor(station.DefinitionId);
		}

		// How much of a material the colony has free to use, through the legacy resource totals
		public int GetColonyAmount(string materialId)
		{
			return resourceBridge.TryGetResource(materialId, out Resource resource) ? resource.GetAvailableAmount() : 0;
		}

		// Whether the colony has what one craft takes. If not, missingInputId is the first input it lacks, or null when it
		// is the fuel that is short (none allowed, or not enough of them).
		public bool CanSupply(CraftingComponent station, CraftingRecipe recipe, out string missingInputId)
		{
			missingInputId = null;
			foreach (CraftingAmount input in recipe.Inputs) {
				if (GetColonyAmount(input.MaterialId) < input.Amount) {
					missingInputId = input.MaterialId;
					return false;
				}
			}
			return CraftingPlanner.TryPlan(recipe, GetFuels(station), GetColonyAmount, out _);
		}

		private List<CraftingFuel> GetFuels(CraftingComponent station)
		{
			List<CraftingFuel> fuels = new();
			foreach (string fuelId in station.FuelIds) {
				if (Recipes.TryGetFuel(fuelId, out CraftingFuel fuel)) {
					fuels.Add(fuel);
				}
			}
			return fuels;
		}

		private void OnTimeChanged(SimulationDateTime _)
		{
			foreach (CraftingComponent station in entityQuery.GetBuiltComponents<CraftingComponent>().ToList()) {
				try {
					TryStartCraft(station);
				} catch (Exception e) {
					Debug.LogException(e);
				}
			}
		}

		// Public for the playtest snippets, which don't wait for the next minute
		public bool TryStartCraft(CraftingComponent station)
		{
			if (!station.Active || station.CurrentJob != null || station.Tile == null) {
				return false;
			}
			foreach (CraftingOrder order in station.Orders) {
				if (!Recipes.TryGetRecipe(order.OutputId, out CraftingRecipe recipe) || !recipe.IsMadeAt(station.DefinitionId)) {
					continue;
				}
				if (!resourceBridge.TryGetResource(recipe.OutputId, out Resource output) || !order.WantsMore(output.GetAvailableAmount())) {
					continue;
				}
				if (!CraftingPlanner.TryPlan(recipe, GetFuels(station), GetColonyAmount, out List<CraftingAmount> needed)) {
					continue;
				}
				List<ResourceAmount> required = needed.Select(amount => new ResourceAmount(resourceBridge.GetResource(amount.MaterialId), amount.Amount)).ToList();

				EntityCraftJob job = new(station, order, recipe, output, required);
				jobM.AddJob(job);
				station.StartCraft(order, job);
				return true;
			}
			return false;
		}

		private static void OnEntityUnbuilt(Entity entity)
		{
			if (entity.TryGet(out CraftingComponent station)) {
				station.CancelCurrentJob();
			}
		}
	}
}
