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
| `spawn-wood-chest.cs` | Wooden chest with 10 Wood near the first colonist (Quick Start has no containers) |
| `place-torches.cs` | 4 torch blueprints through the real placement code |
| `unpause.cs` | Unpause and speed up 3 steps |
| `entity-status.cs` | Chest, colonists and entities at a glance |
| `colonist-jobs.cs` | Hour and each colonist's job (for soak runs) |
| `cancel-mid-haul.cs` | In a single frame: adds 2 Wood, runs one `AssignJobs` pass, cancels the assigned job with the Cancel tool, and reports chest reservations before and after. Also checks `NoSameLayerEntity` on a built tile |
| `spawn-wall-chest.cs` | Wooden chest with 60 Wood and 30 Granite (enough for one wall ring) |
| `place-wall-ring.cs` | 5×5 ring of wall blueprints (bottom side granite, rest wood) through the real placement code, on a square with walkable ground all round. Clears plants in the square first |
| `open-wall-ring.cs` | After a ring is built: removes one wall the way a deconstruct would and mines one stone tile beside the colony, then reports the region merges, visibility and a path out of the ring |
| `pick-wall-material.cs` | Clicks Granite in the Wall item's material row, then the Wall item, through their own click handlers; reports the label and the material `SelectionManager` will place |
| `wall-status.cs` | Each wall (built/blueprint, material, integrity, tile flags, sprite) and whether the ring's inside is its own region |
| `m4-place.cs` | Supply chest (20 Wood, 4 Cloth), then a wooden_chest, wooden_bed and torch blueprint through the real placement code |
| `m4-status.cs` | Each entity (built or not, chest contents, bed occupant, torch light), what `IWorldObjectQuery` sees, colony totals, colonists' jobs and Rest |
| `m4-haul.cs` | Moves the supply chest's Wood to the colonist nearest the built chest (that can reach it) and runs `EmptyInventory`; the Wood should land in a chest |
| `m4-wall-by-torch.cs` | A wall 2 tiles east of the built torch and a second torch; once built, the tile behind the wall goes dark |
| `m4-sleep.cs` | Each colonist's sleep job (chosen bed, progress) and every bed's occupant. Uncomment `SET_REST` in a copy to make everyone tired |
| `m4-roundtrip.cs` | Saves every entity, removes them all, loads them from the JSON and compares the second save and the world with the first (stations' orders and fuels included) |
| `m4-craft-place.cs` | Supply chest (10 Granite, 4 Iron Ore, 10 Coal), then a granite furnace blueprint through the real placement code |
| `m4-craft.cs` | First run: orders 4 Iron at each built furnace and allows Coal. Later runs: each station's orders and craft, the colony's Iron, Iron Ore and Coal, and what colonists carry |
| `station-panel-open.cs` | Selects the first built station the way a click on its tile does, so the station panel opens |
| `station-panel-click.cs` | Presses one panel control through its real handler. Replace `ACTION` first (`add:Iron x2`, `fuel:Coal`, `active`, `mode:0:Keep`, `amount:0:+`, `remove:0`, `drag:2:0`) |
| `station-panel-status.cs` | What the open panel shows (recipes, orders with mode, amount, progress and missing input, fuels with burn order) next to the station's state |
| `m4-door-ring.cs` | A 5×5 ring of wall blueprints (bottom side granite, the rest wood) with a wooden door in the middle of the top side, through the real placement code (needs `spawn-wall-chest`) |
| `m4-door.cs` | Each door (built, open, its tile's walkable and blocks-light, sprite) and whether inside and outside share a region. Set `walk = true` to send the first colonist inside |
| `m4-farm-place.cs` | Two wheat fields side by side near the first colonist, through the real placement code (free) |
| `m4-farm.cs` | Each field (state, growth, job, ground, sprite) and the colony's Wheat and Straw. Set `ripen = N` to grow N fields to full |
| `m4-trading-post.cs` | First run: a trading post blueprint (needs `spawn-wall-chest`). Once built: calls a foot caravan. Later runs: each caravan's target and how far its traders are from the post |
| `m5-rules.cs` | Builds for free near the first colonist and checks every placement rule, the outline drag, the gin's 4 rotations and the chair/table query in one frame. Needs a free 8×8 square; restart Play mode if the map has none |
| `m5-remove.cs` | After `m5-rules`: drags *Remove* over everything built and *Remove Roof* over the roof. Later runs: what is left, and what each colonist carries |
| `m5-remove-chest-mid-haul.cs` | After `m4-place` is built: deconstructs the supply chest while a colonist has Granite reserved in it |
| `m5-plant.cs` | First run: plants a Tree and an Apple Tree where the biome allows. Later runs: what grew and the seeds left |
| `m5-teardown.cs` | Leaves the colony for the menu and counts what is left (expect 0). Ends the colony |
| `station-panel-preview.cs` | Puts the station panel prefab on the canvas with sample recipes, orders and fuels (no presenter, no Addressables), to check its look in a capture. Run again to replace it |

Written for the entity M2 ([devlog](../../docs/devlog/2026-09-29-entity-m2.md)), M3 ([devlog](../../docs/devlog/2026-12-12-entity-m3-walls.md)) and M4 ([devlog](../../docs/devlog/2026-12-12-entity-m4-consumers-saving.md), [doors, farms, trading post](../../docs/devlog/2026-12-12-entity-m4-doors-farms-trading.md)) and M5 ([devlog](../../docs/devlog/2026-12-15-entity-m5-cutover.md)) checks. The supply chests are entity chests built for free. Eval code can't name `JsonConvert` (two assemblies define it); use `EntitiesSaveData.ToJson`/`FromJson`. They reach private members by reflection, so they may need updating when the code changes.
