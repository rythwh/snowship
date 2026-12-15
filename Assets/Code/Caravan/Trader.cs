using System.Collections.Generic;
using System.Linq;
using Snowship.NMap.NTile;
using Snowship.NHuman;
using Snowship.NJob;
using Snowship.NResource;
using Snowship.NUtilities;

namespace Snowship.NCaravan {
	public class Trader : Human
	{
		public Caravan caravan;

		public Tile leaveTile;

		// Where the colony's side of a confirmed trade is reserved, nearest first
		public List<IContainer> containersToCollectFrom;

		public override string Title { get; } = "Trader";
		public override ILocation OriginLocation => caravan.location;

		public Trader(int id, Tile spawnTile, HumanData data) : base(id, spawnTile, data) {
			MoveSpeedMultiplier = 0.5f;
		}

		public override void Update() {
			base.Update();

			// One may have been removed before the trader got there
			containersToCollectFrom?.RemoveAll(c => c.Tile == null);

			if (containersToCollectFrom is { Count: > 0 }) {
				IContainer container = containersToCollectFrom[0];
				if (!IsMoving) {
					MoveToTile(container.Tile, false);
				}

				if (Tile == container.Tile) {
					foreach (ReservedResources rr in container.Inventory.TakeReservedResourcesWithoutTransfer(this)) {
						foreach (ResourceAmount ra in rr.resources) {
							caravan.Inventory.ChangeResourceAmount(ra.Resource, ra.Amount, false);

							ConfirmedTradeResourceAmount confirmedTradeResourceAmount = caravan.confirmedResourcesToTrade.Find(crtt => crtt.resource == ra.Resource);
							if (confirmedTradeResourceAmount != null) {
								confirmedTradeResourceAmount.amountRemaining += ra.Amount;
							}
						}
					}

					containersToCollectFrom.RemoveAt(0);
				}

				if (containersToCollectFrom.Count <= 0) {
					List<ResourceAmount> transferResources = caravan.confirmedResourcesToTrade
						.Where(ctra => ctra.tradeAmount > 0)
						.Select(ctra => {
								container.Inventory.ChangeResourceAmount(ctra.resource, ctra.tradeAmount, false);
								ctra.amountRemaining = 0;
								return new ResourceAmount(ctra.resource, ctra.tradeAmount);
							}
						)
						.ToList();
					CollectResourcesJob job = new(container, transferResources, null);

					caravan.confirmedResourcesToTrade.Clear();
					GameManager.Get<JobManager>().AddJob(job);
				}
			} else {
				if (!IsMoving) {
					Wander((caravan.targetTile.PositionGrid, 4));
				} else {
					WanderTimer = Random.Range(10f, 20f);
				}
			}
		}

		public override void Remove() {
			base.Remove();

			if (GameManager.Get<HumanManager>().selectedHuman == this) {
				GameManager.Get<HumanManager>().SetSelectedHuman(null);
			}
		}
	}
}
