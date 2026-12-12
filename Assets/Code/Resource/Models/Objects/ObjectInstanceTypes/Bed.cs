using System.Collections.Generic;
using Snowship.NMap.NTile;
using Snowship.NHuman;

namespace Snowship.NResource
{
	public class Bed : ObjectInstance, IBed
	{
		public static readonly List<Bed> Beds = new();

		public Human Occupant { get; private set; }
		public Tile Tile => tile;
		public float ComfortAmount => prefab.restComfortAmount;

		public Bed(
			ObjectPrefab prefab,
			Variation variation,
			Tile tile,
			int rotationIndex
		) : base(
			prefab,
			variation,
			tile,
			rotationIndex
		) {

		}

		public void StartSleeping(Human human) {
			Occupant = human;
		}

		public void StopSleeping() {
			Occupant = null;
		}
	}
}