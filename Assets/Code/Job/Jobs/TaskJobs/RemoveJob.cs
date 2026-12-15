using System;
using System.Collections.Generic;
using System.Linq;
using Snowship.NEntity;
using Snowship.NHuman;
using Snowship.NMap.NTile;
using Snowship.NResource;
using Snowship.NResource.NInventory;
using Snowship.NUtilities;

namespace Snowship.NJob
{
	[RegisterJob("Remove", "Remove", "Remove")]
	public class RemoveJobDefinition : JobDefinition<RemoveJob>
	{
		public override Func<Tile, int, bool>[] SelectionConditions { get; protected set; } = {
			NSelection.SelectionConditions.RemovableEntity,
			NSelection.SelectionConditions.NotBeingRemoved
		};

		public RemoveJobDefinition(IGroupItem group, IGroupItem subGroup, string name) : base(group, subGroup, name) {
		}
	}

	// Takes down the topmost built entity on the tile and gives the worker its full cost back
	public class RemoveJob : Job<RemoveJobDefinition>
	{
		private readonly Entity target;

		public RemoveJob(Tile tile) : base(tile) {
			target = GetTarget(tile);
			if (target == null) {
				return;
			}
			Layer = target.Get<BuildingComponent>().Layer;
			TargetName = GameManager.Get<JsonEntityRegistry>().Get(target.DefinitionId).Name;
			Description = $"Removing a {TargetName}.";
		}

		// Objects before the floor under them. Roofs have their own job (RemoveRoofJob).
		public static Entity GetTarget(Tile tile) {
			return tile.GetBuiltEntityAtLayer(BuildingComponent.ObjectLayer)
				?? tile.GetBuiltEntityAtLayer(BuildingComponent.FloorLayer);
		}

		protected override void OnJobFinished() {
			base.OnJobFinished();

			// It may have gone in the meantime
			if (target != null && GameManager.Get<IEntityQuery>().IsBuilt(target)) {
				Deconstruct(target, Worker);
			}
		}

		// Also used by RemoveRoofJob, and by the debug console with no worker (then nothing is given back)
		public static void Deconstruct(Entity entity, Human worker) {
			List<ResourceAmount> refund = GameManager.Get<EntityCostBridge>().ToResourceAmounts(GameManager.Get<CostService>().ComputeFinalCost(entity));
			foreach (ResourceAmount resourceAmount in refund) {
				worker?.Inventory.ChangeResourceAmount(resourceAmount.Resource, resourceAmount.Amount, false);
			}

			if (entity.TryGet(out ContainerComponent container)) {
				EmptyContainer(container.Inventory, worker);
			}
			if (entity.TryGet(out BedComponent bed)) {
				bed.StopSleeping();
			}

			// Crafting and farm jobs on the entity are cancelled by their services (IEntityEvents.OnEntityUnbuilt)
			GameManager.Get<BlueprintBuilder>().RemoveEntity(GameManager.Get<EntityRegistry>(), entity);
		}

		private static void EmptyContainer(Inventory inventory, Human worker) {
			// Anyone on their way to collect something from it gives up the job, which becomes available again
			foreach (Human reserver in inventory.reservedResources.Select(rr => rr.human).Distinct().ToList()) {
				inventory.ReleaseReservedResources(reserver);
				if (reserver != worker) {
					reserver.Jobs.ReturnJob();
				}
			}
			foreach (ResourceAmount resourceAmount in inventory.resources.Select(ra => ra.Clone()).ToList()) {
				inventory.ChangeResourceAmount(resourceAmount.Resource, -resourceAmount.Amount, false);
				worker?.Inventory.ChangeResourceAmount(resourceAmount.Resource, resourceAmount.Amount, false);
			}
		}
	}
}
