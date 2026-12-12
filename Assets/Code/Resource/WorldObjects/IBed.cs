using Snowship.NHuman;
using Snowship.NMap.NTile;

namespace Snowship.NResource
{
	// A legacy Bed or an entity's BedComponent, for SleepJob (ENT-15)
	public interface IBed
	{
		Tile Tile { get; }
		Human Occupant { get; }
		// Legacy RestComfortAmount: shortens the sleep, and 10 or more gives "Well Rested"
		float ComfortAmount { get; }

		void StartSleeping(Human human);
		void StopSleeping();
	}
}
