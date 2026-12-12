// Entity M4 crafting check. First run (no orders yet): gives every built furnace an order to make 4 Iron and lets it
// burn Coal, then starts the craft at once. Later runs: report each station, its craft, and the colony's Iron, Iron Ore
// and Coal. Each craft turns 1 Iron Ore and 2 Coal (50 energy at 30 each) into 2 Iron, so 4 Iron takes two crafts.
var crafting = Snowship.GameManager.Get<Snowship.NEntity.EntityCraftingService>();
var query = Snowship.GameManager.Get<Snowship.NEntity.IEntityQuery>();
var sb = new System.Text.StringBuilder();
int stations = 0;
foreach (var station in query.GetBuiltComponents<Snowship.NEntity.CraftingComponent>()) {
	stations++;
	if (station.DefinitionId == "furnace" && station.Orders.Count == 0 && station.FuelIds.Count == 0) {
		station.SetFuel("coal", true);
		station.AddOrder("iron", Snowship.NEntity.ECraftMode.MakeCount, 4);
		sb.AppendLine("ordered 4 iron at " + station.Tile.PositionGrid + ", started=" + crafting.TryStartCraft(station));
	}
	sb.Append(station.DefinitionId + " at " + station.Tile.PositionGrid + " active=" + station.Active + " recipes=" + crafting.GetRecipes(station).Count);
	sb.Append(" fuels=[" + string.Join(",", station.FuelIds) + "] orders=[");
	sb.Append(string.Join("; ", System.Linq.Enumerable.Select(station.Orders, o => o.OutputId + " " + o.Mode + " " + o.Amount)) + "]");
	var job = station.CurrentJob as Snowship.NJob.EntityCraftJob;
	if (job != null) {
		sb.Append(" job=" + job.JobState + " progress=" + job.Progress + " worker=" + (job.Worker != null ? job.Worker.Name : "-"));
		sb.Append(" needs=[" + string.Join(",", System.Linq.Enumerable.Select(job.RequiredResources, r => r.Resource.type + ":" + r.Amount)) + "]");
	} else {
		sb.Append(" job=none");
	}
	sb.AppendLine();
}
if (stations == 0) sb.AppendLine("no built station yet");
sb.AppendLine("colony: Iron=" + crafting.GetColonyAmount("iron") + " IronOre=" + crafting.GetColonyAmount("iron_ore") + " Coal=" + crafting.GetColonyAmount("coal"));
foreach (var c in Snowship.GameManager.Get<Snowship.NColonist.IColonistQuery>().Colonists) {
	var carried = System.Linq.Enumerable.Select(c.Inventory.resources, r => r.Resource.type + ":" + r.Amount);
	sb.AppendLine(c.Name + " at " + c.Tile.PositionGrid + " job=" + (c.Jobs.ActiveJob != null ? c.Jobs.ActiveJob.Name : "-") + " carries=[" + string.Join(",", carried) + "]");
}
var hour = Snowship.GameManager.Get<Snowship.NTime.TimeManager>().Time;
sb.AppendLine("time " + hour);
return sb.ToString();
