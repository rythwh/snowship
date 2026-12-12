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
| `cancel-mid-haul.cs` | In a single frame: adds 2 Wood, runs one `AssignJobs` pass, cancels the assigned job with the Cancel tool, and reports chest reservations before and after. Also checks `NoSameLayerEntity` on a built tile |
| `spawn-wall-chest.cs` | Legacy wooden chest with 60 Wood and 30 Granite (enough for one wall ring) |
| `place-wall-ring.cs` | 5×5 ring of wall blueprints (bottom side granite, rest wood) through the real placement code, on a square with walkable ground all round. Clears plants in the square first |
| `open-wall-ring.cs` | After a ring is built: removes one wall the way a deconstruct would and mines one stone tile beside the colony, then reports the region merges, visibility and a path out of the ring |
| `pick-wall-material.cs` | Clicks Granite in the Wall item's material row, then the Wall item, through their own click handlers; reports the label and the material `SelectionManager` will place |
| `wall-status.cs` | Each wall (built/blueprint, material, integrity, tile flags, sprite) and whether the ring's inside is its own region |

Written for the entity M2 ([devlog](../../docs/devlog/2026-09-29-entity-m2.md)) and M3 ([devlog](../../docs/devlog/2026-12-12-entity-m3-walls.md)) checks. They reach private members by reflection, so they may need updating when the code changes.
