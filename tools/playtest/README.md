# Play-mode test snippets

C# for `tools/unity.sh command eval_file --file <windows path>` while the game is in Play mode (Quick Start). They're
outside `Assets/`, so Unity never compiles them. `eval` wraps the code in a method body, so they use fully qualified names
and no `using` directives, and they `return` a string.

```bash
f() { tools/unity.sh command eval_file --file "$(cygpath -w "tools/playtest/$1.cs")" --json | python -c "import json,sys; d=json.load(sys.stdin); print(d['data']['result']['result'] if d.get('data') else d['errors'][0]['message'])"; }
tools/unity.sh command editor_play --json   # then wait for the Simulation state
f spawn-wood-chest; f place-torches; f unpause; f entity-status
```

| Snippet | Does |
|---|---|
| `spawn-wood-chest.cs` | Legacy wooden chest with 10 Wood near the first colonist (Quick Start has no containers) |
| `place-torches.cs` | 4 torch blueprints through the real placement code (needs *Use Entity System for Buildings*) |
| `unpause.cs` | Unpause and speed up 3 steps |
| `entity-status.cs` | Chest, colonists and entities at a glance |
| `colonist-jobs.cs` | Hour and each colonist's job (for soak runs) |
| `cancel-mid-haul.cs` | In a single frame: adds 2 Wood, runs one `AssignJobs` pass, cancels the assigned job with the Cancel tool, and reports chest reservations before and after. Also checks `NoBuiltEntity` on a built tile |

Written for the entity M2 check ([devlog](../../docs/devlog/2026-09-29-entity-m2.md)). They reach private members by reflection, so they may need updating when the code changes.
