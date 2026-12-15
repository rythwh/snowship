# Debug Console, Editor Tools & Agent Tooling

## In-game debug console
- `Assets/Code/Debug/DebugManager.cs` (global namespace) is toggled by the **DebugMenu** input action, which opens `UIDebugConsole`.
- `ParseCommandInput` maps the first word to the `Commands` enum.
- `help` lists everything. Examples:
  - `spawncolonists`, `spawncaravans`, `sethealth`, `setneed`, `setmood`, `changeinvamt`
  - tile inspect/edit (`selecttiles`, `changetiletype`, `changetileplant`), and entities on the selected tiles: `changetileobj <id> (rotation) (material)` builds one for free, `removetileobj (layer)`, `listtileobjs`
  - `campos`/`camzoom`, `settime`, `pause`, `togglesuncycle`
  - map overlays (`viewregions`, `viewheightmap`, `viewtemperature`, `viewprecipitation`, `viewbiomes`, `viewrivers`, `viewregionblocks`, shadow views, `viewroofs`, `viewhidden`)
  - `listjobs`, `growfarms`, `opentrademenu`
- The **QuickStart** path in `DebugManager.PostStart` is editor only. With the flag on, it auto-creates a planet and a 50×50 colony named "Lumia".

## Editor windows (menu **Snowship/…**, `Assets/Editor/`)
| Menu item | File | Purpose |
|---|---|---|
| Snowship Debug Settings | `Assets/Editor/DebugSettingsWindow.cs` | Toggles stored in `PlayerPrefs` as `DebugSettings/<name>`: **Quick Start** |
| Entities JSON Editor | `Assets/Editor/JsonEditors/Editors/EntitiesEditor/` | Edit `entities.json`: component inspectors, material options, variations, validation |
| Materials JSON Editor | `Assets/Editor/JsonEditors/Editors/MaterialsEditor/` | Edit `materials.json` |
| Recent Assets Tracker | `Assets/Editor/RecentAssetsWindow.cs` | Quick access to recently used assets |
| Replace Fonts / Text To TextMeshPro | `Assets/Editor/FontReplacer.cs`, `Assets/Editor/TextToTextMeshPro.cs` | One-off UI migration helpers |

Shared helpers are in `Assets/Editor/JsonEditors/Utilities/` (`JsonIO`, `JsonEditorStyles`, `JsonEditorUtilities`).

## Agent / CLI tooling (`tools/`)
Run these from Git Bash.
| Script | Purpose |
|---|---|
| `tools/unity.sh recompile --json` | Makes the live Editor recompile and return errors and warnings. **Use it after every C# change.** |
| `tools/unity.sh command <name> --json` | Runs any Editor command, e.g. `console_status`, `console --tail 50 --level error`, `editor_play`, `capture_game_view`. List them with `tools/unity.sh command` |
| `tools/unity.sh status --json` / `pipeline list --json` | Connection check, Pipeline package state, Safe Mode |
| `tools/unity-log.sh errors` | Fallback when the Editor isn't reachable: de-duplicated compile errors from `Logs/Editor.log`, split into project vs packages (the log accumulates, so older errors stay in it) |
| `tools/unity-log.sh exceptions` / `tail [N]` / `warnings` | Runtime exceptions, the log tail, project warnings |
| `tools/check-docs.sh` | Fails if any path referenced from `docs/` or `CLAUDE.md` no longer exists |
| `tools/playtest/*.cs` | Snippets for `command eval_file` in Play mode (spawn a Wood chest, place torches, unpause, status, cancel mid-haul, the M4 bed/chest/light checks, the entity save round-trip, and the M5 placement, deconstructing and teardown checks). See `tools/playtest/README.md` |
| `tools/unity.sh command run_tests --mode EditMode --json` | Runs the EditMode tests in `Assets/Tests/EditMode/` (data and pure logic, TEST-1). `list_tests --mode EditMode` lists them |

About `tools/unity.sh`:
- It wraps the `unity` CLI (on PATH, installed in `%LOCALAPPDATA%\Unity\bin`).
- It adds `--project-path` in the Windows backslash form. The CLI matches no Editor for `/c/...` or `C:/...` paths.
- `pipeline` and `job` don't accept `--project-path`, so it passes those through unchanged.

Play-mode testing from the CLI (worked out 2026-09-28; see [the M1 devlog](../devlog/2026-09-28-entity-m1.md)):
- **`eval` / `eval_file`** run C# inside the Editor.
  - The code is wrapped in a method body, so `using` directives fail with "Identifier expected". Write fully qualified names instead (`Snowship.GameManager.Get<Snowship.NEntity.EntityRegistry>()`).
  - `return` a string to get output back.
  - Private members can be reached with reflection. That's how `SelectionManager.OnSelectCanceled` was driven, with a filled `selectionArea`, to simulate a mouse drag.
- **Quick Start begins with the clock paused** (`TimeManager.Time.TimeModifier` = 0). Jobs aren't picked up until you unpause, from the UI or by calling the private `TimeManager.ChangeTimeModifier(1)` through reflection.
- **`capture_game_view` without `--save_path` saves nothing**: it returns the PNG as base64 in the JSON (`data.result.base64`). Write the JSON to the scratchpad and decode it there.
- **`capture_game_view --save_path` resolves paths against `Assets/`** (the authoring root) and refuses paths outside the project. A save path of Temp/x.png therefore lands in an Assets/Temp folder, and Unity imports it. Move the file out, then delete that folder, its .meta, and the .png.meta Unity generated.
- **Leaving Play mode doesn't reload the domain**, so statics filled during Play (legacy registries such as `ResourceGroup.resourceGroups`) are still full in Edit mode. An EditMode test that runs a legacy loader must clear them first (`EntityDataTests` does).
- A failed Pipeline command logs a console **error** (`Command '…' failed`). Don't mistake these for game errors when reading `console --level error`.

Driving the live Editor needs two things:
- the `com.unity.pipeline` package (installed: 0.8.0-exp.1)
- a project that compiles; otherwise the Editor is in Safe Mode and the package can't load

The package also ships a more detailed `unity-pipeline` agent skill. Mirror it next to the project with `unity skill install <client> --local` (not done yet).
