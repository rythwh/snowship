using Snowship.NHuman;
using Snowship.NMap.NTile;

namespace Snowship.NResource
{
	// Somewhere to sleep (BedComponent), for SleepJob
	public interface IBed
	{
		Tile Tile { get; }
		Human Occupant { get; }
		// Shortens the sleep, and 10 or more gives "Well Rested"
		float ComfortAmount { get; }

		void StartSleeping(Human human);
		void StopSleeping();
	}
}
