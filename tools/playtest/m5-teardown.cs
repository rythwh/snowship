// Entity M5 teardown (FLOW-2): plans one more wall, then leaves the colony for the menu through StateManager. Expect 0
// entities, views, build jobs and containers after. Ends the colony: restart Play mode to go on.
var registry = Snowship.GameManager.Get<Snowship.NEntity.EntityRegistry>();
var jobM = Snowship.GameManager.Get<Snowship.NJob.JobManager>();
var sel = Snowship.GameManager.Get<Snowship.NSelection.SelectionManager>();
var map = Snowship.GameManager.Get<Snowship.NMap.IMapQuery>().Map;
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
string Report() {
	return "entities=" + registry.Entities.Count
		+ " built=" + Snowship.GameManager.Get<Snowship.NEntity.IEntityQuery>().BuiltEntities.Count
		+ " containers=" + System.Linq.Enumerable.Count(Snowship.GameManager.Get<Snowship.NResource.IWorldObjectQuery>().GetContainers())
		+ " lights=" + System.Linq.Enumerable.Count(Snowship.GameManager.Get<Snowship.NResource.IWorldObjectQuery>().GetLightSources())
		+ " jobs=" + jobM.Jobs.Count
		+ " tracked views=" + ((System.Collections.IDictionary)typeof(Snowship.NEntity.EntityViewManager).GetField("entityToView", flags).GetValue(UnityEngine.Object.FindFirstObjectByType<Snowship.NEntity.EntityViewManager>())).Count;
}
var p = new Snowship.NJob.EntityBuildJobParams(Snowship.GameManager.Get<Snowship.NEntity.JsonEntityRegistry>().Get("wall"));
foreach (var t in map.tiles) {
	if (!p.SelectionConditions[0](t, 100)) continue;
	sel.SetSelectedJob<Snowship.NJob.EntityBuildJob, Snowship.NJob.EntityBuildJobDefinition>(p);
	typeof(Snowship.NSelection.SelectionManager).GetField("selectionArea", flags).SetValue(sel, new System.Collections.Generic.HashSet<Snowship.NMap.NTile.Tile> { t });
	typeof(Snowship.NSelection.SelectionManager).GetMethod("OnSelectCanceled", flags).Invoke(sel, new object[] { default(UnityEngine.InputSystem.InputAction.CallbackContext) });
	sel.ClearSelectedJob();
	break;
}
string before = Report();
Cysharp.Threading.Tasks.UniTaskExtensions.Forget(Snowship.GameManager.Get<Snowship.NState.StateManager>().TransitionToState(Snowship.NState.EState.QuitToMenu, Snowship.NState.ETransitionUIAction.Nothing));
return "before: " + before + "\nafter:  " + Report() + "\nstate=" + Snowship.GameManager.Get<Snowship.NState.IStateQuery>().State;
