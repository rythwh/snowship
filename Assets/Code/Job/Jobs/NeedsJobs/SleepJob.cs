using System.Linq;
using Snowship.NMap.NTile;
using Snowship.NColonist;
using Snowship.NPath;
using Snowship.NResource;
using Snowship.NTime;
using Snowship.NUtilities;

namespace Snowship.NJob
{
	[RegisterJob("Needs", "Rest", "Sleep")]
	public class SleepJobDefinition : JobDefinition<SleepJob>
	{
		public SleepJobDefinition(IGroupItem group, IGroupItem subGroup, string name) : base(group, subGroup, name) {
			Returnable = false;
		}
	}

	public class SleepJob : Job<SleepJobDefinition>
	{
		private NeedInstance sleepNeed;
		private float startSleepNeedValue;
		private float sleepTime;
		private IBed bed;

		public SleepJob(Tile tile) : base(tile) {
			Description = "Sleeping.";
		}

		protected override void OnJobTaken() {
			// Choose the bed before base.OnJobTaken: the job starts on the worker's own tile, so the base goes straight on
			// to Started (OnJobStarted) when the tile isn't changed first, and the bed was never occupied (LIFE-10)

			// Most comfortable free bed, then the nearest
			bed = GameManager.Get<IWorldObjectQuery>()
				.GetBeds()
				.Where(b => b.Occupant == null && b.Tile.region == Worker.Tile.region)
				.OrderByDescending(b => b.ComfortAmount)
				.ThenBy(b => Path.RegionBlockDistance(Worker.Tile.regionBlock, b.Tile.regionBlock, true, true, false))
				.FirstOrDefault();

			if (bed != null) {
				ChangeTile(bed.Tile);
			}

			sleepNeed = Worker.Needs.Get(ENeed.Rest);
			startSleepNeedValue = sleepNeed.GetValue();
			// 8 in-game hours, in one-minute ticks, less the bed's comfort. The need drains to 0 over exactly this time (LIFE-11).
			sleepTime = SimulationDateTime.DayLengthSeconds * (8 / 24f) - (bed?.ComfortAmount).GetValueOrDefault(0);
			SetTimeToWork(sleepTime);

			base.OnJobTaken();
		}

		protected override void OnJobStarted() {
			base.OnJobStarted();

			// Another colonist may have taken the bed on the way; then this one sleeps on the ground
			if (bed != null && bed.Occupant != null && bed.Occupant != Worker) {
				bed = null;
			}
			// There may be no free bed, in which case the colonist sleeps on the ground
			bed?.StartSleeping(Worker);
		}

		protected override void OnJobInProgress() {
			base.OnJobInProgress();

			sleepNeed?.ChangeValue(-(startSleepNeedValue / sleepTime));
		}

		protected override void OnJobReturned() {
			base.OnJobReturned();

			// Only free the bed if this colonist got into it; another may be asleep there
			if (bed != null && bed.Occupant == Worker) {
				bed.StopSleeping();
			}
		}

		protected override void OnJobFinished() {
			base.OnJobFinished();

			if (bed != null) {
				if (bed.Occupant == Worker) {
					bed.StopSleeping();
				}
				Worker.Moods.AddMoodModifier(bed.ComfortAmount >= 10 ? MoodModifierEnum.WellRested : MoodModifierEnum.Rested);
			} else {
				Worker.Moods.AddMoodModifier(MoodModifierEnum.SleptOnTheGround);
			}
		}
	}
}
