# 2026-12-12: Entity M3: walls, layers, region splitting and the material picker

## Goal
Continue the entity roadmap ([plan](../plans/entity-system.md)) with M3: walls that connect, block light and colonists,
and split regions, plus entities sharing a tile by layer. M2 was committed first as its own commit (`db2155d`).
The user chose to let wall blueprints connect visually (to each other and to built walls).

## Changes
- **Regions (MAP-9)**, `Assets/Code/Map/Runtime/MapRuntime.Regions.cs`:
  - `Map.UpdateRegionsAtTile` replaces the unfinished `RecalculateRegionsAtTile`.
  - *Split:* the tile leaves its region. Flood fills grow from each walkable 4-way neighbour in turn and join when they meet (union-find). A fill that stops on its own is a cut-off part and gets a new `Region`, so the cost is proportional to the smaller side, not the map.
  - *Merge:* the tile joins its neighbours' regions, which merge into the largest. Hidden neighbour regions are revealed.
  - Visibility is read from tiles, because `Region.Visible` is never initialised (MAP-13).
- `Assets/Code/Map/Tile/Tile.cs`:
  - `PostChangeObject` keeps the old `walkable`/`blocksLight`, folds objects in layer order (MAP-8), and updates regions or lighting only when they actually change, in either direction. Removing a wall used to leave its region and shadow behind.
  - `RedetermineRegion` (terrain changes) goes through the same region code. Its 140-line commented-out predecessor was deleted.
  - Entities: one per layer (`SortedDictionary<int, Entity>`), blueprints included. `GetEntityAtLayer`, `AddEntity(entity, layer)`. Only built entities affect walkable, buildable, light and walk speed.
- **Layers (ENT-12):**
  - `BuildingComponent` gained `Layer` (legacy numbering 0/1/2) and `Buildable`; `Integrity`/`Flammability` were removed (ENT-16).
  - `EntityTileService` is now `Place`/`Remove`/`Refresh` plus an `OnTilesChanged` event. `LocationService` calls it on every move or despawn.
  - `EntityBuildJobParams` reads the definition's Building and Rendering data. Its one selection condition checks the whole footprint (with an explicit map-bounds check, since `GetTileFromPosition` clamps) on the entity's layer.
  - `EntityBuildJobDefinition.SelectionConditions` is now empty, and `EntityBuildJob.Layer` is the entity's layer.
  - `SelectionConditions.NoBuiltEntity` became `NoSameLayerEntity`.
  - `SelectionManager` now passes the params to `GetSelectionArea` (params' conditions were never evaluated before). It re-checks them in `CreateJobAtTile`, so multi-tile blueprints in one drag can't overlap, and it passes `MaterialId` to `CreateBlueprint`.
- **Rendering (ENT-13):**
  - `RenderingComponent`/`RenderingFactory` gained `sprite_mode` (`ESpriteMode`) and `material_sprite_paths`.
  - New `EntitySprites` picks single, rotation or connected sprites. Connected uses the legacy bitmask rule with `Map.bitmaskMap`/`diagonalCheckMap`, matched by the new `Entity.DefinitionId`.
  - `EntitySpriteLoader` caches whole sheets.
  - `EntityView` sorts by layer and follows its tile's light colour (it was drawn at full brightness at night).
  - `EntityViewManager` redraws the neighbours on `OnTilesChanged`.
- **Data:**
  - `entities.json`:
    - The wall is buildable (`is_abstract: false`, `BaseStats` BuildTime 5 / Integrity 1000, per-material sheets, `connected`).
    - Every Building has a `layer`, and integrity/flammability moved to `BaseStats`.
    - All cost overrides use `EResource` names with the `objects.txt` amounts (ENT-6).
    - The wall, fence, furnace and splitting-block variations were dropped (D3).
    - Every Rendering has a `sprite_mode`, taken from legacy `Bitmasking` / `-bitmask` sheets.
  - `materials.json`:
    - Added `mudbrick`, `brick`, `compacted_snow` (class `refined`, legacy weight/volume/value).
    - The legacy wall variation values became modifiers (see ENT-16 in issues). Granite Integrity went from ×2 to ×4 to match the legacy 4000.
  - The `roof` entity is now walkable (`walkable: false` didn't match the legacy Roof; on layer 0 it would have blocked tiles under it).
  - `JsonEntitiesEditorComponents`: the Building inspector edits `layer`/`buildable` instead of `integrity`/`flammability`. The Rendering inspector gained a `sprite_mode` dropdown and edits existing `material_sprite_paths` (the field helpers write into the existing `JObject`, so unknown keys survive a save).
- `tools/playtest/`:
  - new `spawn-wall-chest.cs`, `place-wall-ring.cs`, `wall-status.cs`, `open-wall-ring.cs`
  - `cancel-mid-haul.cs` uses `NoSameLayerEntity`; `place-torches.cs` picks tiles with the params' conditions (the definition's are now empty)

- **Material picker** (after M3 part 1 was committed as `ad07a96`). The user chose the legacy variation row over a row that opens on left-click.
  - `UIActionItemButtonElement` has `AddVariation(name, sprite)` and `SetVariation(name, sprite, button)`; the legacy `ObjectPrefab` overloads call them. `UIActionItemButtonElementComponent.AddVariation` takes a name and sprite.
  - `UIActionsPanelPresenter` injects `IMaterialProvider` and waits for it before building the entity menu. `SetupIndividualEntityBuildButton` adds one sub-button per material from `EntityBuildJobParams.GetMaterialIds`, each with `GetPreviewSprite(material)`; a pick calls `SetMaterial` and renames the item "<Material> <Name>".
  - `tools/playtest/pick-wall-material.cs`.

## Verification
- `tools/unity.sh recompile`: 0 errors, 0 warnings after each step.
- Play mode, Quick Start, *Use Entity System for Buildings* on:
  - `spawn-wall-chest` (60 Wood, 30 Granite), then `place-wall-ring`: a 5×5 ring, bottom side granite (set with `SetMaterial`), the rest wood, placed through `SelectionManager.OnSelectCanceled`.
  - Then `unpause` and poll `wall-status`.
  - Result:
    - all 16 built
    - chest Wood 60 → 5 (11 × 5)
    - granite integrity 4000, wood 1000
    - every wall tile unwalkable, blocking light, region null
    - the 3×3 inside a separate 9-tile region, still visible
    - sprites connected across materials (granite corner index 3 = north + east)
    - 0 console errors
  - A game-view capture showed one continuous ring.
- Merge path, with `open-wall-ring.cs` on a third map:
  - Removing one built wall (as a deconstruct would) took the regions from 2 back to 1. The gap became walkable and stopped blocking light, all 9 inside tiles stayed visible, and a path from inside to outside went from none to 10 tiles.
  - Mining a stone tile beside the colony (`SetTileType` with `redetermineRegion`) joined it to the colony region (2469 → 2470 tiles) with no new region, and it stayed visible.
  - 0 console errors.
- Material picker, Play mode: the Wall item read "Wood Wall" with a row of Wood, Mudbrick, Brick, Granite, Basalt, Sandstone, Compacted Snow. Clicking Granite through the button's own handler renamed it "Granite Wall" and closed the row, and selecting Wall gave `material=granite` with the granite preview sprite. A screen capture with the row open showed each material's wall sprite. 0 console errors. Real mouse clicks weren't used.
- No map-generation step calls `SetTileType` with `redetermineRegion: true`, so generation never runs the new region code.
- **First run found two problems:**
  - The split copied `Region.Visible` (always false, MAP-13), which hid the enclosed tiles. Fixed: a split leaves tile visibility alone.
  - A corner whose outer neighbours were stone was sealed by its two neighbouring walls before it was built, so its job could never be reached (JOB-13). The snippet now needs walkable ground around the ring.
- **Not verified:**
  - Rotation sprites in Play mode (beds, chairs, doors).
  - Multi-tile footprints (only gin is 2×1, and it's single-sprite).
  - Layer stacking, e.g. a chair on a built floor.
  - Tile-colour following was seen in a second capture on a new map, which also passed the ring check. Changes over a full day/night cycle weren't watched.

## Issues
- Fixed: MAP-8, MAP-9, ENT-6, ENT-12, ENT-13, ENT-16 (moved to Resolved in ../issues.md)
- New: ENT-17 (one placement rule set; dock, fence, roof and gin cases), JOB-13 (jobs cut off by walls), MAP-13 (`Region.Visible` never set), MAP-14 [S] (region blocks not updated), FLOW-10 (concurrent UI open throws; seen once on Quick Start, unrelated to this work)
- ENT-5 updated: only `plant` has variations now.

## Follow-ups / notes for next time
- The item button's required-resources area is still unused (legacy TODO), so the picker shows no cost.
- `GetSelectionArea` passes the *definition's* layer to every condition. Per-item layers must live in the params.
- Material modifiers are global: a granite furnace also gets ×4 integrity. That's intended by D3, but worth knowing when tuning.
- Compacted snow keeps the legacy `Flammability 1`, which looks like a data slip.
