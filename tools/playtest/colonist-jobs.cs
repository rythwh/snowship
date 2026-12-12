// The in-game hour and each colonist's active job and state. Good for soak runs.
var sb = new System.Text.StringBuilder("hour=" + Snowship.GameManager.Get<Snowship.NTime.TimeManager>().Time.DecimalHour.ToString("0.0") + " ");
foreach (var c in Snowship.GameManager.Get<Snowship.NColonist.IColonistQuery>().Colonists)
	sb.Append(c.Name + ":" + (c.Jobs.ActiveJob == null ? "-" : c.Jobs.ActiveJob.GetType().Name.Replace("Job", "") + "/" + c.Jobs.ActiveJob.JobState) + " ");
return sb.ToString();
