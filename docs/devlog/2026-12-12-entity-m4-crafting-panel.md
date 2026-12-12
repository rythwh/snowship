# 2026-12-12: Entity M4 crafting panel

## Goal
Give the player a way to order crafts at an entity station with the mouse ([plan](../plans/entity-system.md), M4 "Crafting panel"). Concept v3 was approved after two rounds of feedback. The user chose to show the per-order settings button now, greyed out until settings exist.

## Changes
- New `Selection/StationSelectionService.cs` (`IStationSelectionEvents`): a left click on a tile with a built station that has recipes selects it, unless a job is selected, a human is selected or near the click, the pointer is over UI, or the player is typing. It pushes onto `SelectionManager`'s selectable stack, so right-click deselects, and it shows the selection indicator on the station's tile. Unbuilding the station clears it. `SelectionManager.HasSelectedJob` added.
- `UISimulationPresenter` opens `UIStationPanel` for the selected station and closes it on deselect.
- New `UI/Simulation/MVPE/UIStationPanel/`: config, view and presenter, plus three elements:
  - recipe: output, inputs by name, fuel energy, Add
  - order: drag handle, progress, "No <input>" tag, Make/Keep/Always, amount (Shift for ±10), explanation line, greyed settings, red remove
  - fuel: tile with name, burn order badge
- The presenter keeps the order rows in step with `CraftingComponent.OnChanged`, and refreshes progress and missing inputs each game minute. Drag and drop moves the row live and calls `MoveOrder` on release.
- New `UI/Generic/Components/UIDragHandle.cs`.
- New `Assets/Editor/UIBuilders/StationPanelPrefabBuilder.cs` (*Snowship → Build Station Panel Prefabs*). It builds the 4 prefabs under `Assets/Prefabs/UI/Simulation/UIStationPanel/` and wires their fields, and it sets the new icons (`flame-symbol`, `gear-symbol`, `grip-symbol` in `Resources/UI`) to single sprites.
- FLOW-5 fixed: `UIElementComponent`'s RectTransform cache was static, so it was shared by every element component.
- `GameLifetimeScope`: `StationSelectionService` was registered with `RegisterEntryPoint(...).AsImplementedInterfaces()`. That registers the interfaces twice, and VContainer threw "Conflict implementation type" at startup, so the game never left loading. Fixed, and the trap is noted in CLAUDE.md.
- `EntityDataTests` clears `ResourceGroup.resourceGroups` and `ClothingPrefab.clothingPrefabs` before it runs the legacy `ResourceLoader`. Leaving Play mode doesn't reload the domain, so after a Play session those statics were still full, and 12 tests failed in setup ("same key has already been added. Key: None").
- `tools/playtest/station-panel-preview.cs`: shows the panel with sample rows in Play mode (no presenter, no Addressables). `station-panel-open.cs` selects a station the way a click does, `station-panel-click.cs` presses one control through its real handler, and `station-panel-status.cs` reports what the panel shows next to the station's state.

## Verification
- `tools/unity.sh recompile`: 0 errors, 0 warnings.
- EditMode: 22/22 pass, both right after a recompile and after a Play session.
- Play mode (Quick Start): reached Simulation with 0 console errors. The preview snippet showed the panel, and the capture matched concept v3: round step circles and badges after the corner-radius fix (`white-round-corners` is 256 pixels per unit).
- After the user added the 4 Addressables entries, a granite furnace was built from a legacy chest (`m4-craft-place`) and the panel was driven with the snippets:
  - Selecting the station (the click path's `FindStation` on its tile, then `Select`) opened the panel with 11 recipes, inputs by name and energy, and 8 fuels. Deselecting through `SelectionManager` closed it, and reselecting showed the same state.
  - Add made `MakeCount` orders with the recipe's output amount. Make/Keep/Always, +/- (stops at 1), remove, On/Off and the fuel tiles each changed `CraftingComponent` to match, and the rows followed. Fuel badges renumbered when Coal was turned off and on again (Wood 1, Coal 2).
  - Dragging the bottom row above the top one moved it during the drag and reordered the station's orders on release.
  - Missing inputs showed "No Sand", "No Clay", "No Gold Ore". During a Baked Potato craft the progress bar read 0.20, then 0.80, and the row went when the craft was done.
  - Crafts ran from the orders: Iron 0 → 4 and 3 Baked Potatoes, with the coal used matching the energy.
  - Console: 0 errors, 0 warnings. A capture of the live panel matched the preview.
- Not verified: a real mouse click on the map (the click handler's hit test was called directly), Shift for ±10, and a drag with the real mouse.

## Issues
- Fixed: FLOW-5
- Not new, but relevant: FLOW-10 (opening a view twice at once) could hit `UIStationPanel` if two station clicks land while its prefab is still loading.

## Follow-ups / notes for next time
- The Addressables entries (group UI-Prefabs) are `UI/UIStationPanel`, `UI/Element/UIStationRecipeElement`, `UI/Element/UIStationOrderElement` and `UI/Element/UIStationFuelElement`, added by the user.
- At 3× speed a short craft finishes between two status polls, so an order can vanish mid-script. Pause before scripted clicks, or expect it.
- Change the panel's look in the builder, not by hand in the prefabs: re-running the builder overwrites them.
