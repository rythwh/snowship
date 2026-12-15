# 2026-12-12: Entity M4 doors, farms and trading post

## Goal
The last M4 consumers ([plan](../plans/entity-system.md)): doors, farms and the trading post, each with its own Play-mode check. The user decided (AskUserQuestion):
- **Doors:** open and close. A door opens while a colonist passes and lets light through while open, with a placeholder open sprite.
- **Seeds:** free planting for now. Keep the design open for seeds, the crop as its own seed, and crops gated behind research or purchase.
- **Re-sow:** automatic, but below harvesting: colonists harvest while there is something to harvest, then re-sow the harvested fields.
- **Trading post:** a plain marker that caravans walk to, with no storage. The user's wider idea (anything the colony owns is up for trade, colonists fetch and hand over the goods and take back what was bought, coins as well as barter, the post as an optional marker with maybe other uses) became its own plan, [trade.md](../plans/trade.md), to start after M4.

## Changes
- **Doors.** New `DoorComponent` (`EEntityComponent.Door`, appended; `open_sprite_path`) and `EntityDoorService` (`ITickable`): a built door opens while any human is within 0.9 tiles and closes 0.5 real seconds after, refreshing its tiles. `Tile.PostChangeObject`: an open door doesn't block light. `EntitySprites` draws the open sheet while open. New placeholder sheet `Sprites/Objects/Wooden Door/wooden-door-open-bitmask.png` (2 frames, import settings copied from the closed sheet; ENT-22). `wooden_door` in `entities.json` has the Door component.
- **Farms.** `PlantComponent` rewritten: `EPlantState` (`Empty`, `Growing`, `Grown`; saved by name), growth in game minutes (`growth_time_days × 1440`), `sow_cost`, `harvest` ranges (max inclusive), the field's current job, and `ISaveableComponent` (`"Plant"`). `PlantFactory` reads the new data and logs unknown resources. New `ESpriteMode.Growth`. New `EntityFarmService` (every game minute: grow fields by the legacy brightness/precipitation/temperature formulas, queue harvests, then sowing per region only once nothing there is ripe) and the jobs `EntitySowJob` and `EntityHarvestJob` (group `EntityFarm`, so they don't show up as Farm menu buttons). `entities.json`: the three farms harvest the legacy ranges with the legacy days, cost nothing, and use `growth` sprites (ENT-19). With the entity flag on, the Farm menu lists the entity farms instead of the legacy farm jobs (`UIActionsPanelPresenter.CreateFarmButtons`).
- **Trading post.** New `TradingPostComponent` (`EEntityComponent.TradingPost`, appended), a marker; `trading_post` lost its Container and Crafting components. `IWorldObjectQuery.GetTradingPostTilesInRegion` merges legacy posts and entity posts, and `CaravanManager.SpawnCaravan` uses it (bridge change only, decision D6).
- **CAR-2 (legacy bug fix).** `Caravan.SpawnTrader` now sets `Trader.caravan`. It was never set, so every trader threw a `NullReferenceException` every frame once it stopped walking.
- Editor: inspectors for Door (`open_sprite_path`), TradingPost (none) and the new Plant data (`sow_cost` and `harvest` lists).
- Tests: `Assets/Code/AssemblyInfo.cs` (`InternalsVisibleTo` for the EditMode tests). New `FarmTests` (the state cycle, growth sprites, saved state, an unknown saved state, the growth formulas). `EntityDataTests`: the farms' harvests, the trading post is only a marker, the door's open sheet matches its closed sheet, and the buildable test now covers farms (free).
- Playtest: `tools/playtest/m4-door-ring.cs`, `m4-door.cs`, `m4-farm-place.cs`, `m4-farm.cs`, `m4-trading-post.cs`.

## Verification
- `tools/unity.sh recompile`: 0 errors, 0 warnings after each step.
- EditMode: 30/30 pass.
- Play mode (Quick Start, *Use Entity System for Buildings*), console 0 errors and 0 warnings for each run once CAR-2 was fixed:
  - **Doors:** a 15-wall ring with a door was built. Closed: the door tile is walkable and blocks light, and inside and outside are one region. When colonists walked through, the door read open, didn't block light and drew `wooden-door-open-bitmask_0`; it closed about 0.5 s after they left.
  - **Farms:** two wheat fields were built for free, turned the ground to mud and started growing (rate about 0.29 in that weather). After `m4-farm` grew them to full, two colonists harvested them (Wheat 6, Straw 9 in all) and they were re-sown (sprite back to the first frame). Gating: with field A empty and field B ripe, A had no sow job and B a harvest job; after B's harvest, both got sow jobs. `m4-roundtrip` matched (save and world identical); after the reload the sow jobs were queued again and done. The Farm menu showed Wheat Farm, Cotton Farm and Potato Farm, with no legacy farm jobs.
  - **Trading post:** a post was built and the bridge listed it. The first caravan headed for it and its traders arrived (1.0 and 1.4 tiles away), then the console filled with `NullReferenceException`s from `Trader.Update` (CAR-2, older than this work). After the fix, 6 more caravans all headed for the post and their 9 traders gathered 1 to 4 tiles from it with no errors. One caravan spawned in a 32-tile edge pocket cut off from the colony and never came near (CAR-3).
- Not verified: placing farms and doors with the mouse (the snippets use the real placement code), the open door by eye in a capture, cotton and potato fields, growth over real days, a farm's sprite stages by eye, the trade menu and a full trade.

## Issues
- Fixed: ENT-15 (every M4 consumer done), ENT-19 (farm harvests), CAR-2 (trader without a caravan)
- New: ENT-22 (placeholder open door sprite), RES-8 (legacy farms grow at half speed; legacy harvest max exclusive), CAR-3 (caravans spawning in unreachable pockets)
- Updated: ENT-5 (only the wild plants are left), JOB-7 (the farm service's harvest-first stand-in), CAR-1 (what was checked; the colony offers only legacy posts' goods; the trade plan)

## Follow-ups / notes for next time
- M4 is done. Next is M5, the cutover. It now also has to handle legacy farms, the unused starting seeds, and trade reading legacy trading posts (see the plan).
- Seeds were dropped from the farms (legacy cost 1 seed and gave 1–2 back per harvest). `sow_cost` can bring seeds or the crop back without a format change.
- Doors open for traders too (any `Human`). There's no locking or "colonists only" yet.
