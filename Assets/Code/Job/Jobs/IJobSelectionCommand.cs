using System.Collections.Generic;
using Snowship.NMap.NTile;

namespace Snowship.NJob
{
	// A job definition that acts on the selected tiles directly instead of creating a job per tile (e.g. Cancel)
	public interface IJobSelectionCommand
	{
		void Execute(IReadOnlyCollection<Tile> tiles);
	}
}
