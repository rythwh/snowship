# Selection (placing jobs on tiles)

## Key files
| File | Role |
|---|---|
| `Assets/Code/Selection/SelectionManager.cs` | Selected job type, definition and params; mouse-drag area; indicators; creates the jobs on release; rotation |
| `Assets/Code/Selection/SelectionConditions.cs` | Static `Func<Tile, int layer, bool>` predicates (Walkable, Buildable, NoPlant, NoSameLayerObject, NoSameLayerJobs, NoBuiltEntity, HasJob, …) used by job definitions |
| `Assets/Code/Selection/SelectionType.cs` | Full / Outline / Single area shapes |
| `Assets/Code/Selection/ISelectable.cs` | A stack of selectables for Deselect (barely used) |
| `Assets/Code/Job/SelectionModifiers.cs` | Legacy modifier names referenced by `objects.txt` `<SelectionModifiers>` |

## Flow
1. An action-panel button calls `SelectionManager.SetSelectedJob<TJob, TDef>(params?)` or `SetSelectedJob(definition)`.
2. Every tick while a job is selected, `UpdateSelectedJobPreview` puts the preview sprite (`SharedReferences.SelectedJobPreview`) under the mouse. Entity builds apply the `RenderingComponent` pivot.
3. **Select** pressed: record `firstTile`, set `selecting = true`.
4. While `selecting`, the `secondTile` follows the mouse. `GetSelectionArea` filters the rectangle by `SelectionType` and the definition's `SelectionConditions`.
   - Note: `IJobParams.SelectionConditions` is ignored because `UpdateSelectionArea` doesn't pass the params.
5. **Select** released (`OnSelectCanceled`):
   - If the selected definition is an `IJobSelectionCommand` (e.g. **Cancel**), it runs `Execute(selectionArea)` and creates no jobs.
   - Otherwise `CreateJobAtTile` runs for each tile:
     1. For entity builds, it creates the blueprint (`BlueprintBuilder.CreateBlueprint`, with a null material, so the default is used).
     2. It creates the job with `Activator.CreateInstance(jobType, tile[, params])`, and calls `EntityBuildJob.InitializeEntity` for entity builds.
     3. It calls `JobManager.AddJob`.
   - If any step throws, the exception is logged, and the job and blueprint are cleaned up.
6. **Deselect** released: clears the selected job, or pops the selectable stack.
7. **Rotate**: calls `params.SetRotation(rotation + 1)`.

## Open issues
ENT-12 (placement ignores entity layers), INPUT-1 (`Input.mousePosition`), CORE-3. See [issues.md](../issues.md).
