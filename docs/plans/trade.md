# Trade redesign

Written 2026-12-12. **Status: not started; entity-system M4 and M5 are done, so it can start any time.** The user's direction (2026-12-12), from the M4 trading post discussion:
- Anything the colony owns can be offered, not only what sits in a trading post.
- When a trade is agreed, colonists fetch the colony's side, hand it to the trader, and carry back what the colony bought.
- Coins as well as barter.
- The trading post becomes an optional marker (a plain wooden post) for where traders go when they arrive. It may get other uses later.

M4 did the marker part: the entity `trading_post` has only a `TradingPostComponent`, and `CaravanManager.SpawnCaravan` sends caravans to one in the spawn region through `IWorldObjectQuery.GetTradingPostTilesInRegion`. Everything else here is open. Tick tasks off as they land; issue details go in [../issues.md](../issues.md).

## Where it stands (legacy, CAR-1)
- `CaravanManager` spawns a foot caravan after 7–27 days at a walkable map edge. Traders walk to the target tile and wander there until the caravan leaves (2 days). Boat caravans are a TODO.
- The colony's side of a trade is what is in its containers in the traders' region (`Caravan.GetAvailableResourcesInContainers`). That is an interim port from the entity cutover (2026-12-15), when legacy trading posts went; it happens to be T-D1 (a), but that decision is still open.
- `Caravan.ConfirmTrade` reserves the colony's side in those containers and gives the primary trader the list (`Trader.containersToCollectFrom`). The trader walks to each one, takes the reserved goods, and the caravan's side is put into the last one for a `CollectResourcesJob`.
- No trade can be agreed today: `TradeResourceAmount.SetTradeAmount` never stores the amount (CAR-1, from reading the code).
- Prices are `Resource.price` from `resources.txt`; `DetermineImportanceForResource` is a stub. There is no money: the menu balances values.
- Until 2026-12-12, `Trader.caravan` was never set, so every trader threw once it stopped walking (CAR-2). Caravans can also spawn in a pocket cut off from the colony (CAR-3).
- Nothing of this was checked in Play mode beyond traders reaching the post. The trade menu (`UITradeMenu`, opened by `CaravanManager.SetSelectedCaravan`) is untested since the DI refactor.

## Decisions (open, to settle before T1)
| # | Decision | Options | Notes |
|---|---|---|---|
| T-D1 | What the colony can offer | **(a)** Everything in its containers in the traders' region. **(b)** (a) plus what colonists carry. **(c)** Only what the player marks for trade. | (a) matches "anything the colony owns" and reuses the resource totals. Carried goods make the fetch step harder. |
| T-D2 | How goods change hands | **(a)** A colonist fetches the colony's side from containers to the trader (`CollectResourcesJob`-style), hands it over, and hauls the bought goods to storage. **(b)** Goods change hands at once and only the bought goods are hauled. | (a) is the user's picture. It needs the trader to wait, and a rule for a caravan leaving mid-trade. |
| T-D3 | Coins | **(a)** Coins are resources (the existing `gold_coin`, `silver_coin`, `bronze_coin` materials; legacy `GoldCoin` and so on) with a fixed value each. **(b)** An abstract colony balance. | (a) keeps them physical and haulable. Trap: values must add up. In `materials.json` a gold bar is worth 300 and the anvil makes 10 gold coins from it at 100 each (1000), so minting creates money from nothing; silver (200 → 10 × 75) and bronze (100 → 10 × 50) too. Coin value should be the metal's value divided by coins per bar, plus at most a small minting margin. |
| T-D4 | What the post does besides being the meeting point | Ideas raised: the trade menu opens from it; the colony's side is gathered there before traders arrive; it shows when a caravan is coming; trade preferences (what never to sell). | Optional. Without a post, traders go to a random tile in the region, as now. |
| T-D5 | Prices | `Resource.price` as now; or per-location prices from `Location` (wealth, resource richness), with `DetermineImportanceForResource` filled in. | Per-location prices can wait for a later milestone. |

## Milestones
### T1: The colony trades from storage
- [ ] Offer the colony's goods by T-D1 (the interim port already offers container contents).
- [ ] Agreed trades become jobs by T-D2.
- [ ] Check the trade menu works after the DI refactor (CAR-1); show a concept before changing its look.
- **Done when:** a caravan arrives at an entity trading post, the player sells Wood and buys something with the menu, a colonist carries the Wood from a chest to the trader and brings the bought goods back, and the colony totals match.

### T2: Coins
- [ ] Coins by T-D3, with values that don't create money when minted.
- [ ] The menu can balance a trade with coins.
- **Done when:** the player buys goods with coins alone, and coins minted from a bar are worth no more than the bar.

### T3: The post's other uses (T-D4), prices (T-D5), boat caravans
To be broken down when T1 and T2 are done.

## Not in this plan
- Moving trade to `Material` (MAT-2): trade keeps legacy `Resource`s until the material migration.
- CAR-3 (spawn pockets) can be fixed in T1 or earlier, whichever comes first.
