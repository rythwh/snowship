// Entity M4 bed check: each colonist's sleep job (its chosen bed, state, progress) and every bed's occupant.
// Pass through `eval` once with SET_REST uncommented to make every colonist tired now.
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var bedField = typeof(Snowship.NJob.SleepJob).GetField("bed", flags);
var sb = new System.Text.StringBuilder("hour=" + Snowship.GameManager.Get<Snowship.NTime.TimeManager>().Time.DecimalHour.ToString("0.0") + "\n");
foreach (var c in Snowship.GameManager.Get<Snowship.NColonist.IColonistQuery>().Colonists) {
	var rest = c.Needs.Get(Snowship.NColonist.ENeed.Rest);
	// SET_REST rest.SetValue(80);
	var j = c.Jobs.ActiveJob as Snowship.NJob.SleepJob;
	sb.Append(c.Name + " rest=" + rest.GetValue().ToString("0.0") + " @" + c.Tile.PositionGrid);
	if (j != null) {
		var bed = (Snowship.NResource.IBed)bedField.GetValue(j);
		sb.Append(" sleep " + j.JobState + " progress=" + j.Progress + " bed=" + (bed == null ? "ground" : bed.GetType().Name + "@" + bed.Tile.PositionGrid));
	} else {
		sb.Append(" job=" + (c.Jobs.ActiveJob == null ? "-" : c.Jobs.ActiveJob.GetType().Name));
	}
	var moods = new System.Collections.Generic.List<string>();
	foreach (var m in c.Moods.MoodModifiers) moods.Add(m.Prefab.type.ToString());
	sb.AppendLine(" moods=[" + string.Join(",", moods) + "]");
}
foreach (var b in Snowship.GameManager.Get<Snowship.NResource.IWorldObjectQuery>().GetBeds())
	sb.AppendLine("bed " + b.GetType().Name + "@" + b.Tile.PositionGrid + " occupant=" + (b.Occupant == null ? "-" : b.Occupant.Name));
return sb.ToString();
