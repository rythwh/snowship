using System;
using System.Linq;
using JetBrains.Annotations;
using Snowship.NJob;
using Snowship.NState;
using VContainer.Unity;

namespace Snowship.NEntity
{
	// Clears the colony's entities, their views and their jobs when the player leaves it for the menu, so the next colony
	// in the same session starts without them (FLOW-2). The old map's tiles keep their layers and go with the map.
	[UsedImplicitly]
	public class EntityTeardownService : IInitializable, IDisposable
	{
		private readonly IStateEvents stateEvents;
		private readonly JobManager jobM;
		private readonly EntityRegistry entityRegistry;
		private readonly EntityProvider entityProvider;

		public EntityTeardownService(IStateEvents stateEvents, JobManager jobM, EntityRegistry entityRegistry, EntityProvider entityProvider)
		{
			this.stateEvents = stateEvents;
			this.jobM = jobM;
			this.entityRegistry = entityRegistry;
			this.entityProvider = entityProvider;
		}

		public void Initialize()
		{
			stateEvents.OnStateChanged += OnStateChanged;
		}

		public void Dispose()
		{
			stateEvents.OnStateChanged -= OnStateChanged;
		}

		private void OnStateChanged((EState previousState, EState newState) state)
		{
			if (state.newState == EState.QuitToMenu) {
				RemoveAllEntities();
			}
		}

		private void RemoveAllEntities()
		{
			// Cancelling a build job removes its blueprint
			foreach (IJob job in jobM.Jobs.Where(j => j is EntityBuildJob or RemoveJob or RemoveRoofJob).ToList()) {
				job.Cancel();
			}
			foreach (Entity entity in entityRegistry.Entities.ToList()) {
				// The crafting, farm, light and door services let go of the entity here, and cancel its jobs
				entityProvider.UpdateBuiltState(entity, false);
				entityRegistry.Remove(entity);
			}
		}
	}
}
