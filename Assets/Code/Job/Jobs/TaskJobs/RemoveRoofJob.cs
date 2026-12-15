using System;
using Snowship.NEntity;
using Snowship.NMap.NTile;
using Snowship.NUtilities;

namespace Snowship.NJob
{
	[RegisterJob("Remove", "Remove", "RemoveRoof")]
	public class RemoveRoofJobDefinition : JobDefinition<RemoveRoofJob>
	{
		public override Func<Tile, int, bool>[] SelectionConditions { get; protected set; } = {
			NSelection.SelectionConditions.Roof,
			NSelection.SelectionConditions.NoSameLayerJobs
		};

		public RemoveRoofJobDefinition(IGroupItem group, IGroupItem subGroup, string name) : base(group, subGroup, name) {
			Layer = BuildingComponent.RoofLayer;
		}
	}

	public class RemoveRoofJob : Job<RemoveRoofJobDefinition>
	{
		public RemoveRoofJob(Tile tile) : base(tile) {
			TargetName = "Roof";
			Description = "Removing a roof.";
		}

		protected override void OnJobTaken() {
			base.OnJobTaken();

			if (!Tile.HasRoof()) {
				ShouldBeCancelled = true;
				// TODO Check after calling the OnJobTaken method in JobManager to know whether it should be cancelled
			}
		}

		protected override void OnJobFinished() {
			base.OnJobFinished();

			// A built roof gives its cost back; the rock over a mountain tile gives nothing
			Entity roof = Tile.GetBuiltEntityAtLayer(BuildingComponent.RoofLayer);
			if (roof != null) {
				RemoveJob.Deconstruct(roof, Worker);
			} else {
				Tile.SetRoof(false);
			}
		}
	}
}
