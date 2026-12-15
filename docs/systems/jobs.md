# Jobs

## Key files
| File | Role |
|---|---|
| `Assets/Code/Job/JobUtilities/JobRegistry/JobRegistry.cs` | At `Start`, reflects over types with `[RegisterJob(group, subGroup, jobName)]`, creates each **definition** (constructor `(IGroupItem group, IGroupItem subGroup, string name)`), builds the `JobGroup` tree and loads the `ui_icon_job_<jobName>` icon (or `ui_icon_job_<IconName>` if the attribute sets `IconName`, e.g. `EntityBuild` uses `Build`'s icon) |
| `Assets/Code/Job/Jobs/JobDefinition.cs`, `Assets/Code/Job/Jobs/IJobDefinition.cs` | Static per-type config: `SelectionConditions`, `BaseRequiredResources`, `TimeToWork`, `Returnable`, `Layer`, `SelectionType` (Full/Outline/Single), `HasPreviewObject` |
| `Assets/Code/Job/Jobs/Job.cs`, `Assets/Code/Job/Jobs/IJob.cs` | Job instance base class `Job<TJobDefinition>`: tile, state machine, progress, worker, required resources, preview GameObject |
| `Assets/Code/Job/Jobs/IJobParams.cs` | Optional per-selection parameters (e.g. which `ObjectPrefab` to build, rotation, preview sprite) |
| `Assets/Code/Job/JobManager.cs` | Job sets indexed by type and tile; `AssignJobs()` each game minute; `AddJob`/`RemoveJob`; lookups |
| `Assets/Code/Human/Jobs/JobComponent.cs` | The worker side (see [life-humans.md](life-humans.md)) |
| `Assets/Code/Job/EJobState.cs` | Ready → Taken → WorkerMoving → Started → InProgress → Finished; Returned |

## Registered jobs (`Assets/Code/Job/Jobs/`)
| Group / SubGroup | Jobs |
|---|---|
| Build / Build | `BuildJob` (legacy `ObjectPrefab`), `EntityBuildJob` (new entities; registered under group "EntityBuild") |
| Terraform / Terrain | `MineJob`, `DigJob`, `FillJob` |
| Terraform / Plants | `PlantJob`, `ChopPlantJob` |
| Farm | `PlantFarmJob`, `HarvestFarmJob` (legacy farms; hidden from the menu with the entity flag on) |
| EntityFarm | `EntitySowJob`, `EntityHarvestJob` (entity fields, queued by `EntityFarmService`; harvest before sowing per region; use the `PlantFarm`/`HarvestFarm` icons). Their own group, because the Farm group's jobs appear as menu buttons |
| Remove | `RemoveJob`, `RemoveRoofJob`; Remove / Cancel: `CancelJobDefinition`, a selection command that cancels the jobs on the selected tiles (`CancelJob` itself is never instantiated) |
| Task / Craft | `EntityCraftJob` (one craft at an entity station, queued by `EntityCraftingService`; uses the `CreateResource` icon). `CreateResourceJob` (legacy `CraftingObject`; no live UI reaches it, and it consumes nothing, JOB-14) |
| Hauling | `CollectResourcesJob`, `PickupResourcesJob`, `EmptyInventoryJob`, `TransferResourcesJob` |
| Needs | `SleepJob`, `EatJob`, `CollectFoodJob`, `WearClothesJob` |
| Trade | `TradeJob` |

## Lifecycle
1. **Creation.** `SelectionManager`, a system, or a need creates the job with `new XJob(tile[, params])`, then calls `JobManager.AddJob`.
   - The base constructor looks up its definition, copies `BaseRequiredResources`, subscribes to `OnTimeChanged` and spawns a preview sprite.
   - Helper jobs (`CollectResourcesJob`, with `ParentJob` set) are never added to `JobManager`; they only live in a worker's backlog.
2. **Assignment.** Every game minute, `JobManager.AssignJobs` walks colonists that `CanTakeNewJob()`.
   - It filters jobs by region and by resource availability.
   - Each job is scored by distance minus skill, and each colonist gets its best job where it is the cheapest colonist for that job.
3. **Starting.** `JobComponent.AssignJob` reserves resources: the worker's own carried resources are reserved in their own inventory, and the rest in containers.
   - For each container it queues a `CollectResourcesJob`, and then the job itself, in the worker's backlog.
   - Every queued job gets `QueuedWorker` set, so `CanBeAssigned()` is false and no other colonist takes it in the meantime.
   - `StartJob` then calls `AssignWorker(human)`, which puts the job in **Taken**, then **WorkerMoving**. If the worker is already on the tile, it goes straight on to **Started**. Otherwise the worker paths there.
   - **Trap:** that all happens inside `base.OnJobTaken()`. A subclass that picks its real tile in `OnJobTaken` (e.g. `SleepJob` choosing a bed) must call `ChangeTile` *before* `base.OnJobTaken()`. Otherwise a job created on the worker's own tile has already run `OnJobStarted` (LIFE-10).
4. **Work.** On arrival (the worker's `TileChanged` event), the job goes to **Started**, then **InProgress**. Each minute, `Progress -= 1`.
   - At 0 the job goes to **Finished**: `OnJobFinished()` (the subclass effect, `ConsumeRequiredResources()`, XP), then `Close()`.
   - `ConsumeRequiredResources` first releases the worker's own reservation back into their inventory, then subtracts `RequiredResources`. Hauling jobs override it to do nothing, because their `RequiredResources` is what they carry, not a cost.
   - A `CollectResourcesJob` moves its container reservation into the worker's inventory with `Inventory.TakeReservedResources`.
5. **Close.** `Close()` runs once (guarded):
   - it unsubscribes from `OnTimeChanged`, destroys the preview, and calls `JobManager.RemoveJob`, which does nothing for untracked helper jobs
   - it calls `Worker.Jobs.OnJobClosed(job, finished)`
     - finished: the worker starts the next backlog job, e.g. the build job after its collect jobs
     - not finished: reservations are released and the job's backlog entries are dropped
6. **Return.** `JobComponent.ReturnJob` (the worker gives up the job, e.g. a need interrupts it, or the path is invalid):
   - releases reservations and removes the job's backlog entries. Helper jobs are closed, and the parent loses its `QueuedWorker`.
   - A `Returnable` top-level job goes back to **Ready** in `JobManager`; helper and non-returnable jobs are closed.
7. **Cancel.** `IJob.Cancel()` (from `JobManager.CancelJobsAtTiles`, i.e. the Cancel tool):
   - `worker.Jobs.AbandonJob(job)` releases reservations and closes any helper job in progress
   - `OnJobCancelled()` is the subclass hook, e.g. `EntityBuildJob` removes its blueprint entity
   - then `Close()`
   - Resources already picked up stay in the worker's inventory.

Remaining gaps: JOB-6 (region filter), JOB-7 (professions/priorities), JOB-8.

## Adding a job
1. Create `XJobDefinition : JobDefinition<XJob>` with `[RegisterJob("Group", "SubGroup", "JobName")]` and a constructor `(IGroupItem group, IGroupItem subGroup, string name)`.
   - Override `SelectionConditions`, `Layer` and so on as needed.
2. Create `XJob : Job<XJobDefinition>` with constructor `(Tile tile)` or `(Tile tile, XJobParams p)`. `SelectionManager` creates it with `Activator` using exactly those signatures.
   - Override `OnJobFinished()` (call `base`), and optionally `OnJobStarted`, `OnJobCancelled` etc.
   - If the job's `RequiredResources` aren't a cost (e.g. it carries them somewhere), override `ConsumeRequiredResources()` to do nothing.
   - A definition that should act on the selected tiles instead of creating jobs implements `IJobSelectionCommand` (see `CancelJobDefinition`).
3. Add the icon Addressable `ui_icon_job_JobName` (group UI-Icons-Jobs), or reuse another job's icon with `[RegisterJob(..., IconName = "Other")]`.
4. Menu wiring: jobs in the "Terraform", "Farm" and "Remove" groups appear automatically in the actions panel. Other groups need code in `UIActionsPanelPresenter`.

## Open issues
JOB-6, JOB-7, JOB-8, JOB-13. Fixed on 2026-09-29: JOB-1 to JOB-5, JOB-9 to JOB-12, LIFE-6 to LIFE-8 ([devlog](../devlog/2026-09-29-entity-m2.md)). Fixed 2026-12-12: LIFE-10, LIFE-11 ([devlog](../devlog/2026-12-12-entity-m4-consumers-saving.md)). Hauling, food and clothing jobs take an `IContainer` (legacy or entity). See [issues.md](../issues.md).
