using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using Snowship.NMap.NTile;
using Snowship.NHuman;
using Snowship.NJob;
using Snowship.NResource;
using UnityEngine;

namespace Snowship.NColonist
{
	public class JobComponent
	{
		private readonly Human human;

		public IJob ActiveJob { get; private set; }
		private readonly List<QueuedJob> backlog = new();

		[CanBeNull] private List<ContainerPickup> currentContainerPickups;

		public event Action<IJob> OnJobChanged;

		public JobComponent(Human human) {
			this.human = human;

			human.TileChanged += OnHumanTileChanged;
		}

		private void OnHumanTileChanged(Tile tile) {
			if (ActiveJob == null) {
				return;
			}
			if (tile != ActiveJob.Tile) {
				return;
			}

			HumanArrivedAtJob();
		}

		public void ForceJob(IJob job) {
			AssignJob(job, true);
		}

		public void AssignJob(IJob job, bool skipBacklog = false) {
			// Return any current job if one exists
			ReturnJob();

			if (job != null) {
				// Create any CollectResource jobs and add them to the backlog
				if (!CreateCollectResourceJobs(job)) {
					return;
				}

				if (skipBacklog) {
					StartJob(job);
					return;
				}
			}

			// If there are jobs in the backlog, start the first one, otherwise start the job directly
			if (backlog.Count > 0) {
				if (job != null && backlog.Find(qj => qj.Job == job) == null) {
					AddToBacklog(new QueuedJob(job, job));
				}

				IJob backlogJob = backlog[0].Job;
				backlog.RemoveAt(0);
				StartJob(backlogJob);
			} else {
				StartJob(job);
			}
		}

		private bool CreateCollectResourceJobs(IJob job) {

			if (job.RequiredResources == null || job.RequiredResources.Count == 0) {
				return true;
			}

			bool reservedAllResources = ReserveRequiredResources(job);
			if (reservedAllResources) {
				if (currentContainerPickups != null) {
					foreach (ContainerPickup containerPickup in currentContainerPickups) {
						CollectResourcesJob collectResourcesJob = new(containerPickup.container, containerPickup.resourcesToPickup, job);
						EnqueueJob(collectResourcesJob, job);
					}
				}
				if (currentContainerPickups == null || currentContainerPickups.Count == 0) {
					EnqueueJob(job); // Only necessary if there are collect resource jobs to do before the job itself
				}
			}
			return reservedAllResources;
		}

		private void EnqueueJob(IJob job, IJob parentJob = null) {
			AddToBacklog(new QueuedJob(parentJob ?? job, job));
		}

		private void AddToBacklog(QueuedJob queuedJob) {
			backlog.Add(queuedJob);
			// Stop JobManager handing the same job to another colonist while this one is still collecting resources for it
			queuedJob.Job.SetQueuedWorker(human);
		}

		// Remove every backlog entry belonging to rootJob. Helper jobs (e.g. CollectResources) only exist in the backlog, so they are closed;
		// the root job itself stays in JobManager and becomes assignable again
		private void RemoveBacklogFor(IJob rootJob) {
			foreach (QueuedJob queuedJob in backlog.Where(qj => qj.ParentJob == rootJob).ToList()) {
				backlog.Remove(queuedJob);
				if (queuedJob.Job == queuedJob.ParentJob) {
					queuedJob.Job.SetQueuedWorker(null);
				} else {
					queuedJob.Job.Close();
				}
			}
		}

		private void ReleaseReservedResources() {
			human.Inventory.ReleaseReservedResources(human);
			if (currentContainerPickups != null) {
				foreach (ContainerPickup containerPickup in currentContainerPickups) {
					containerPickup.container.Inventory.ReleaseReservedResources(human);
				}
				currentContainerPickups.Clear();
				currentContainerPickups = null;
			}
		}

		private void StartNextBacklogJob() {
			if (backlog.Count == 0) {
				OnJobChanged?.Invoke(null);
				return;
			}
			IJob backlogJob = backlog[0].Job;
			backlog.RemoveAt(0);
			StartJob(backlogJob);
		}

		// Called by Job.Close() once the job has been removed from JobManager
		public void OnJobClosed(IJob job, bool finished) {
			backlog.RemoveAll(qj => qj.Job == job);
			if (ActiveJob != job) {
				return;
			}
			ActiveJob = null;

			if (!finished) {
				ReleaseReservedResources();
				RemoveBacklogFor(job.ParentJob ?? job);
				OnJobChanged?.Invoke(null);
				return;
			}

			if (job.ParentJob == null) {
				// Container reservations were taken by the CollectResources jobs; nothing is left to release
				currentContainerPickups = null;
			}
			StartNextBacklogJob();
		}

		// Called when a job this human is doing, or has queued, is cancelled
		public void AbandonJob(IJob job) {
			bool isActive = ActiveJob != null && (ActiveJob == job || ActiveJob.ParentJob == job);
			if (!isActive) {
				RemoveBacklogFor(job);
				return;
			}

			IJob activeJob = ActiveJob;
			ActiveJob = null;
			ReleaseReservedResources();
			RemoveBacklogFor(job);
			if (activeJob != job) {
				activeJob.Close();
			}
			OnJobChanged?.Invoke(null);
		}

		private void StartJob(IJob job) {
			ActiveJob = job;

			if (ActiveJob != null) {
				ActiveJob.AssignWorker(human);
				// AssignWorker already moves the job on to Started if the worker is standing on the job's tile
				// (and a very short job can even finish and close inside it, changing ActiveJob)
				if (ActiveJob == job && job.JobState == EJobState.WorkerMoving) {
					bool pathValid = ActiveJob.Worker.MoveToTile(ActiveJob.Tile, !ActiveJob.Tile.walkable);
					if (!pathValid) {
						Debug.LogWarning($"Path invalid when trying to move {ActiveJob.Worker.Name} {ActiveJob.Worker.Tile.PositionGrid} to Job {ActiveJob.Definition.Name} at {ActiveJob.Tile.PositionGrid}");
						ReturnJob();
					}
				}
			}

			OnJobChanged?.Invoke(ActiveJob);
		}

		private void HumanArrivedAtJob() {
			// Job.OnJobWorkerMoving may already have started it on this tick
			if (ActiveJob.JobState != EJobState.WorkerMoving) {
				return;
			}
			ActiveJob.ChangeJobState(EJobState.Started);
		}

		private bool ReserveRequiredResources(IJob job) {
			List<ResourceAmount> requiredResources = new();

			if (job.RequiredResources == null || job.RequiredResources.Count == 0) {
				return true;
			}

			// Clone RequiredResources so they can be modified to keep track of how much we still need to reserve
			foreach (ResourceAmount resourceAmount in job.RequiredResources) {
				requiredResources.Add(resourceAmount.Clone());
			}

			List<ResourceAmount> resourcesToReserve = new();

			// Make a shallow copy of requiredResources with ToList() so we can remove empty entries within the loop
			foreach (ResourceAmount requiredResourceAmount in requiredResources.ToList()) {
				ResourceAmount foundResourceAmount = human.Inventory.ContainsResource(requiredResourceAmount.Resource);
				if (foundResourceAmount == null) {
					continue;
				}
				// If the Worker has enough of the resource already, reserve it all
				if (foundResourceAmount.Amount >= requiredResourceAmount.Amount) {
					resourcesToReserve.Add(requiredResourceAmount.Clone());
					requiredResources.Remove(requiredResourceAmount);
				} else { // Otherwise reserve the amount we have, the rest needs to be found in containers(TODO /other colonists)
					resourcesToReserve.Add(foundResourceAmount.Clone());
					requiredResourceAmount.Amount -= foundResourceAmount.Amount;
				}
			}
			human.Inventory.ReserveResources(resourcesToReserve, human);

			// Return early if the Worker had all the required resources in their inventory
			if (requiredResources.Count == 0) {
				return true;
			}

			// Find containers that have any remaining required resources
			List<ContainerPickup> containerPickups = job.CalculateWorkerResourcePickups(human, requiredResources);
			if (containerPickups != null) {
				foreach (ContainerPickup containerPickup in containerPickups) {
					containerPickup.container.Inventory.ReserveResources(containerPickup.resourcesToPickup, human);
				}
			}

			currentContainerPickups = containerPickups;

			// Return true if we have no more required resources to find
			return requiredResources.Count == 0;
		}

		public void ReturnJob() {
			if (ActiveJob == null) {
				return;
			}

			// Clear ActiveJob first so that Close() -> OnJobClosed() doesn't handle this job a second time
			IJob job = ActiveJob;
			ActiveJob = null;

			// A job that is finishing can start the next one itself (e.g. CollectFoodJob forces an EatJob); it closes on its own afterwards
			if (job.JobState == EJobState.Finished) {
				return;
			}

			ReleaseReservedResources();
			RemoveBacklogFor(job.ParentJob ?? job);

			// Helper jobs (e.g. CollectResources) and non-returnable jobs are closed; others go back to JobManager as Ready
			if (job.ParentJob != null || !job.Definition.Returnable) {
				job.Close();
				return;
			}

			job.AssignWorker(null);
		}

		public bool CanTakeNewJob() {
			if (human.IsDead) {
				return false;
			}
			if (ActiveJob != null) {
				return false;
			}
			if (backlog.Count > 0) {
				return false;
			}
			if (human is Colonist { playerMoved: true }) {
				return false;
			}
			return true;
		}
	}
}
