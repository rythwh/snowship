# Selection (placing jobs on tiles)

## Key files
| File | Role |
|---|---|
| `Assets/Code/Selection/SelectionManager.cs` | Selected job type, definition and params; mouse-drag area; indicators; creates the jobs on release; rotation |
| `Assets/Code/Selection/SelectionConditions.cs` | Static `Func<Tile, int layer, bool>` predicates (Walkable, Buildable, NoPlant, NoSameLayerObject, NoSameLayerJobs, NoSameLayerEntity, HasJob, …) used by job definitions and params |
| `Assets/Code/Selection/SelectionType.cs` | Full / Outline / Single area shapes |
| `Assets/Code/Selection/ISelectable.cs` | A stack of selectables for Deselect (barely used) |
| `Assets/Code/Job/SelectionModifiers.cs` | Legacy modifier names referenced by `objects.txt` `<SelectionModifiers>` |

## Flow
1. An action-panel button calls `SelectionManager.SetSelectedJob<TJob, TDef>(params?)` or `SetSelectedJob(definition)`. Items with variations (legacy) or materials (entities) open a row of sub-buttons on right-click (`UIActionItemButtonElement.AddVariation`/`SetVariation`); the pick is stored in the params.
2. Every tick while a job is selected, `UpdateSelectedJobPreview` puts the preview sprite (`SharedReferences.SelectedJobPreview`) under the mouse. Entity builds apply the `RenderingComponent` pivot.
3. **Select** pressed: record `firstTile`, set `selecting = true`.
4. While `selecting`, the `secondTile` follows the mouse. `GetSelectionArea` filters the rectangle by `SelectionType`, the definition's `SelectionConditions`, and the params' `SelectionConditions`.
   - Both get the *definition's* `Layer` as their `int`. Checks that need a per-item layer live in the params instead: `EntityBuildJobParams` checks the whole footprint on the entity's own layer and ignores the argument.
5. **Select** released (`OnSelectCanceled`):
   - If the selected definition is an `IJobSelectionCommand` (e.g. **Cancel**), it runs `Execute(selectionArea)` and creates no jobs.
   - Otherwise `CreateJobAtTile` runs for each tile:
     1. It re-checks the params' conditions, because a job created earlier in the same drag (a multi-tile footprint) may now overlap this one.
     2. For entity builds, it creates the blueprint (`BlueprintBuilder.CreateBlueprint` with `EntityBuildJobParams.MaterialId`; null means the default material).
     3. It creates the job with `Activator.CreateInstance(jobType, tile[, params])`, and calls `EntityBuildJob.InitializeEntity` for entity builds.
     4. It calls `JobManager.AddJob`.
   - If any step throws, the exception is logged, and the job and blueprint are cleaned up.
6. **Deselect** released: clears the selected job, or pops the selectable stack.
7. **Rotate**: calls `params.SetRotation(rotation + 1)`. Entity params wrap at the number of rotation sprites (1 unless `sprite_mode` is `rotations`).

## Open issues
ENT-17 (entity placement rules), INPUT-1 (`Input.mousePosition`), CORE-3. See [issues.md](../issues.md).
