// Entity M4 farm check, after m4-farm-place.cs is built. Reports each field (state, growth, sprite, queued job, ground)
// and the colony's Wheat and Straw. Growing takes days, so set ripen to 1 or 2 to finish growing that many fields at
// once (the internal PlantComponent.Grow, by reflection) before reporting.
int ripen = 0;
var query = Snowship.GameManager.Get<Snowship.NEntity.IEntityQuery>();
var crafting = Snowship.GameManager.Get<Snowship.NEntity.EntityCraftingService>();
var grow = typeof(Snowship.NEntity.PlantComponent).GetMethod("Grow", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
var sb = new System.Text.StringBuilder();
int n = 0;
foreach (var entity in query.BuiltEntities) {
	if (!entity.TryGet(out Snowship.NEntity.PlantComponent plant)) continue;
	query.TryGetTile(entity, out var tile);
	if (ripen > 0 && plant.State == Snowship.NEntity.EPlantState.Growing) {
		grow.Invoke(plant, new object[] { plant.GrowthTarget });
		ripen--;
	}
	var sprite = Snowship.NEntity.EntitySprites.GetSprite(entity);
	var job = plant.CurrentJob;
	sb.AppendLine(entity.DefinitionId + " at " + tile.PositionGrid + " " + plant.State + " growth=" + plant.Growth.ToString("0.0") + "/" + plant.GrowthTarget
		+ " (" + (plant.Progress * 100).ToString("0") + "%) rate=" + Snowship.NEntity.EntityFarmService.CalculateGrowthRate(tile).ToString("0.00")
		+ " sprite=" + (sprite != null ? sprite.name : "none") + " ground=" + tile.tileType.type
		+ " job=" + (job != null ? job.GetType().Name + ":" + job.JobState + (job.Worker != null ? " by " + job.Worker.Name : "") : "none"));
	n++;
}
if (n == 0) sb.AppendLine("no built field yet");
sb.AppendLine("colony: Wheat=" + crafting.GetColonyAmount("wheat") + " Straw=" + crafting.GetColonyAmount("straw"));
return sb.ToString();
