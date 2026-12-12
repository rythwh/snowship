// Crafting panel check, step 1: selects the first built station the way a click on its tile does (the private
// FindStation on the tile, then Select), so UISimulationPresenter opens UIStationPanel. Run station-panel-status.cs next.
var service = Snowship.GameManager.Get<Snowship.NSelection.StationSelectionService>();
var query = Snowship.GameManager.Get<Snowship.NEntity.IEntityQuery>();
Snowship.NEntity.CraftingComponent first = null;
foreach (var s in query.GetBuiltComponents<Snowship.NEntity.CraftingComponent>()) { first = s; break; }
if (first == null) return "no built station";
var find = typeof(Snowship.NSelection.StationSelectionService).GetMethod("FindStation", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
var found = (Snowship.NEntity.CraftingComponent)find.Invoke(service, new object[] { first.Tile });
service.Select(found);
return "tile " + first.Tile.PositionGrid + " found=" + (found != null ? found.DefinitionId : "none") + " selected=" + (service.SelectedStation != null ? service.SelectedStation.DefinitionId : "none");
