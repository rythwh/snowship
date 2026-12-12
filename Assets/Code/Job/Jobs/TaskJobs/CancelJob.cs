using System;
using System.Collections.Generic;
using Snowship.NMap.NTile;
using Snowship.NUtilities;

namespace Snowship.NJob
{
	[RegisterJob("Remove", "Cancel", "Cancel")]
	public class CancelJobDefinition : JobDefinition<CancelJob>, IJobSelectionCommand
	{
		public override Func<Tile, int, bool>[] SelectionConditions { get; protected set; } = {
			NSelection.SelectionConditions.HasJob
		};

		public CancelJobDefinition(IGroupItem group, IGroupItem subGroup, string name) : base(group, subGroup, name) {
		}

		public void Execute(IReadOnlyCollection<Tile> tiles) {
			GameManager.Get<JobManager>().CancelJobsAtTiles(tiles);
		}
	}

	// Never instantiated: releasing a Cancel selection runs CancelJobDefinition.Execute instead of creating jobs
	public class CancelJob : Job<CancelJobDefinition>
	{
		private CancelJob(Tile tile) : base(tile) {
		}
	}
}
