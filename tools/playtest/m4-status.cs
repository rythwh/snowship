// Entity M4 status: each entity (built or blueprint), what IWorldObjectQuery sees, the torch's light, beds and colony totals.
var entityQuery = Snowship.GameManager.Get<Snowship.NEntity.IEntityQuery>();
var world = Snowship.GameManager.Get<Snowship.NResource.IWorldObjectQuery>();
var registry = Snowship.GameManager.Get<Snowship.NEntity.EntityRegistry>();
var resources = Snowship.GameManager.Get<Snowship.NResource.IResourceQuery>();
var time = Snowship.GameManager.Get<Snowship.NTime.TimeManager>().Time;
var sb = new System.Text.StringBuilder("hour=" + time.DecimalHour.ToString("0.0") + " isDay=" + time.IsDay + "\n");
foreach (var e in registry.Entities) {
	Snowship.NMap.NTile.Tile tile; entityQuery.TryGetTile(e, out tile);
	sb.Append(e.DefinitionId + "#" + e.Id + " at " + (tile == null ? "-" : tile.PositionGrid.ToString()) + " built=" + entityQuery.IsBuilt(e));
	Snowship.NEntity.ContainerComponent cc;
	if (e.TryGet(out cc)) {
		var parts = new System.Collections.Generic.List<string>();
		foreach (var ra in cc.Inventory.resources) parts.Add(ra.Resource.type + "x" + ra.Amount);
		sb.Append(" inv=[" + string.Join(",", parts) + "] reserved=" + cc.Inventory.reservedResources.Count);
	}
	Snowship.NEntity.BedComponent bc;
	if (e.TryGet(out bc)) sb.Append(" comfort=" + bc.ComfortAmount + " occupant=" + (bc.Occupant == null ? "-" : bc.Occupant.Name));
	Snowship.NEntity.LightComponent lc;
	if (e.TryGet(out lc)) {
		sb.Append(" lit=" + lc.LitTiles.Count + " radius=" + lc.LightRadius);
		if (tile != null) {
			sb.Append(" own=" + tile.lightSourceBrightness.ToString("0.00") + " primaryIsThis=" + (tile.primaryLightSource == (Snowship.NResource.ILightSource)lc));
			var near = Snowship.GameManager.Get<Snowship.NMap.IMapQuery>().Map.GetTileFromPosition(tile.PositionGrid.x + 3, tile.PositionGrid.y);
			sb.Append(" at+3=" + near.lightSourceBrightness.ToString("0.00") + " colour+3=" + near.sr.color);
		}
	}
	sb.AppendLine();
}
int cs = 0, bs = 0, ls = 0;
foreach (var c in world.GetContainers()) cs++;
foreach (var b in world.GetBeds()) bs++;
foreach (var l in world.GetLightSources()) ls++;
sb.AppendLine("world: containers=" + cs + " beds=" + bs + " lights=" + ls + " builtEntities=" + entityQuery.BuiltEntities.Count);
foreach (var r in new[] { Snowship.NResource.EResource.Wood, Snowship.NResource.EResource.Cloth }) {
	var res = resources.GetResourceByEnum(r);
	sb.AppendLine(r + ": world=" + res.GetWorldTotalAmount() + " containers=" + res.GetContainerTotalAmount() + " unreservedContainers=" + res.GetUnreservedContainerTotalAmount());
}
foreach (var c in Snowship.GameManager.Get<Snowship.NColonist.IColonistQuery>().Colonists)
	sb.Append(c.Name + ":" + (c.Jobs.ActiveJob == null ? "-" : c.Jobs.ActiveJob.GetType().Name.Replace("Job", "") + "/" + c.Jobs.ActiveJob.JobState) + " rest=" + c.Needs.Get(Snowship.NColonist.ENeed.Rest).GetValue().ToString("0") + " @" + c.Tile.PositionGrid + "  ");
return sb.ToString();
