// One-line status: chest Wood and reservations, colonist Wood and jobs, each entity (blueprint/built) and its tile walk speed.
var sb = new System.Text.StringBuilder();
var wood = Snowship.GameManager.Get<Snowship.NResource.IResourceQuery>().GetResourceByEnum(Snowship.NResource.EResource.Wood);
foreach (var ct in Snowship.GameManager.Get<Snowship.NResource.IWorldObjectQuery>().GetContainers()) {
	int reserved = 0; foreach (var rr in ct.Inventory.reservedResources) foreach (var ra in rr.resources) reserved += ra.Amount;
	sb.Append("chest wood=" + (ct.Inventory.ContainsResource(wood)?.Amount ?? 0) + " reserved=" + reserved + " | ");
}
foreach (var c in Snowship.GameManager.Get<Snowship.NColonist.IColonistQuery>().Colonists) {
	int reservedSelf = 0; foreach (var rr in c.Inventory.reservedResources) foreach (var ra in rr.resources) reservedSelf += ra.Amount;
	sb.Append(c.Name + " wood=" + (c.Inventory.ContainsResource(wood)?.Amount ?? 0) + "+r" + reservedSelf + " job=" + (c.Jobs.ActiveJob == null ? "-" : c.Jobs.ActiveJob.GetType().Name.Replace("Job", "") + ":" + c.Jobs.ActiveJob.JobState) + " | ");
}
foreach (Snowship.NEntity.Entity e in Snowship.GameManager.Get<Snowship.NEntity.EntityRegistry>().Entities) {
	var loc = e.Get<Snowship.NEntity.WorldLocationComponent>();
	sb.Append("#" + e.Id + (e.TryGet(out Snowship.NEntity.BlueprintMarkerComponent _) ? " bp" : " BUILT") + " tileEntities=" + loc.Tile.Entities.Count + " walkSpeed=" + loc.Tile.walkSpeed + " | ");
}
sb.Append("jobs=" + Snowship.GameManager.Get<Snowship.NJob.JobManager>().Jobs.Count);
return sb.ToString();
