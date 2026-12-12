using System.Collections.Generic;
using System.Linq;
using Snowship.NMap.Models.Structure;
using Snowship.NMap.NTile;

namespace Snowship.NMap
{
	public partial class Map
	{
		// Regions are 4-way connected areas of walkable tiles; unwalkable tiles have no region (as left by
		// MapGenerator.SetTileRegions). Call this after a tile's walkability changes at runtime (MAP-9).
		public void UpdateRegionsAtTile(Tile tile) {
			if (regions.Count == 0) {
				return; // Still generating: SetTileRegions builds every region at the end
			}
			if (tile.walkable) {
				MergeRegionsAtTile(tile);
			} else {
				SplitRegionAtTile(tile);
			}
		}

		// The tile became walkable: it joins its neighbours' regions, which merge into the largest one.
		// Merging a hidden region into a visible one reveals it (e.g. mining or opening a wall into a cave).
		private void MergeRegionsAtTile(Tile tile) {
			tile.region?.tiles.Remove(tile);

			// Region.Visible isn't kept up to date (MAP-13), so visibility is read from each region's tile beside this one
			Dictionary<Region, bool> neighbourRegionsVisible = new();
			foreach (Tile neighbour in tile.SurroundingTiles[EGridConnectivity.FourWay]) {
				if (neighbour is { walkable: true, region: not null }) {
					neighbourRegionsVisible[neighbour.region] = neighbourRegionsVisible.GetValueOrDefault(neighbour.region) || neighbour.visible;
				}
			}

			if (neighbourRegionsVisible.Count == 0) {
				tile.ChangeRegion(new Region(tile.tileType), false, false);
				return;
			}

			bool anyVisible = neighbourRegionsVisible.Values.Any(visible => visible);
			Region largestRegion = neighbourRegionsVisible.Keys.OrderByDescending(r => r.tiles.Count).First();
			foreach ((Region neighbourRegion, bool visible) in neighbourRegionsVisible) {
				if (visible != anyVisible) {
					neighbourRegion.SetVisible(anyVisible, true, true);
				}
				if (neighbourRegion == largestRegion) {
					continue;
				}
				foreach (Tile regionTile in neighbourRegion.tiles) {
					regionTile.ChangeRegion(largestRegion, false, false);
				}
				neighbourRegion.tiles.Clear();
				regions.Remove(neighbourRegion);
			}
			tile.ChangeRegion(largestRegion, false, false);

			List<Tile> redrawTiles = new() { tile };
			redrawTiles.AddRange(tile.SurroundingTiles[EGridConnectivity.EightWay]);
			RedrawTiles(redrawTiles, true, false);
		}

		// The tile became unwalkable: it leaves its region, and any part of the region it cut off gets a new region.
		private void SplitRegionAtTile(Tile tile) {
			Region oldRegion = tile.region;
			if (oldRegion == null) {
				return;
			}
			oldRegion.tiles.Remove(tile);
			tile.ChangeRegion(null, false, false);

			if (oldRegion.tiles.Count == 0) {
				regions.Remove(oldRegion);
				return;
			}

			List<Tile> startTiles = new();
			foreach (Tile neighbour in tile.SurroundingTiles[EGridConnectivity.FourWay]) {
				if (neighbour != null && neighbour.region == oldRegion) {
					startTiles.Add(neighbour);
				}
			}
			if (startTiles.Count < 2) {
				return;
			}

			foreach (HashSet<Tile> separatedTiles in FindSeparatedParts(oldRegion, startTiles)) {
				Region newRegion = new(oldRegion.tileType);
				foreach (Tile separatedTile in separatedTiles) {
					separatedTile.ChangeRegion(newRegion, false, false);
				}
				// Tiles keep their own visible state: a split doesn't change what anyone can see
				oldRegion.tiles.RemoveAll(separatedTiles.Contains);
			}
		}

		// Grows one flood fill per start tile, a tile at a time each in turn, joining fills that meet. Stops once
		// at most one fill is still growing: every fill that stopped on its own is a part cut off from the rest.
		// The cost is proportional to the cut-off parts, not to the whole region.
		// Returns the cut-off parts; the part left out keeps the original region.
		private static List<HashSet<Tile>> FindSeparatedParts(Region region, List<Tile> startTiles) {
			int count = startTiles.Count;
			int[] parent = new int[count];
			Queue<Tile>[] frontiers = new Queue<Tile>[count];
			Dictionary<Tile, int> fillOfTile = new();
			for (int i = 0; i < count; i++) {
				parent[i] = i;
				frontiers[i] = new Queue<Tile>();
				frontiers[i].Enqueue(startTiles[i]);
				fillOfTile[startTiles[i]] = i;
			}

			int Find(int i) {
				while (parent[i] != i) {
					i = parent[i] = parent[parent[i]];
				}
				return i;
			}

			while (true) {
				int groups = 0;
				int growingGroups = 0;
				for (int i = 0; i < count; i++) {
					if (Find(i) != i) {
						continue;
					}
					groups += 1;
					for (int j = 0; j < count; j++) {
						if (Find(j) == i && frontiers[j].Count > 0) {
							growingGroups += 1;
							break;
						}
					}
				}
				if (groups == 1) {
					return new List<HashSet<Tile>>(); // Still one connected region
				}
				if (growingGroups <= 1) {
					break;
				}

				for (int i = 0; i < count; i++) {
					if (frontiers[i].Count == 0) {
						continue;
					}
					Tile current = frontiers[i].Dequeue();
					foreach (Tile neighbour in current.SurroundingTiles[EGridConnectivity.FourWay]) {
						if (neighbour == null || neighbour.region != region) {
							continue;
						}
						if (fillOfTile.TryGetValue(neighbour, out int otherFill)) {
							int a = Find(i);
							int b = Find(otherFill);
							if (a != b) {
								parent[a] = b;
							}
						} else {
							fillOfTile[neighbour] = i;
							frontiers[i].Enqueue(neighbour);
						}
					}
				}
			}

			Dictionary<int, HashSet<Tile>> tilesByGroup = new();
			HashSet<int> growingRoots = new();
			for (int i = 0; i < count; i++) {
				if (frontiers[i].Count > 0) {
					growingRoots.Add(Find(i));
				}
			}
			foreach ((Tile fillTile, int fill) in fillOfTile) {
				int root = Find(fill);
				if (growingRoots.Contains(root)) {
					continue;
				}
				if (!tilesByGroup.TryGetValue(root, out HashSet<Tile> groupTiles)) {
					groupTiles = new HashSet<Tile>();
					tilesByGroup[root] = groupTiles;
				}
				groupTiles.Add(fillTile);
			}

			List<HashSet<Tile>> separatedParts = tilesByGroup.Values.ToList();
			if (growingRoots.Count == 0) {
				// Every fill finished: the largest part keeps the original region
				separatedParts.Remove(separatedParts.OrderByDescending(part => part.Count).First());
			}
			return separatedParts;
		}
	}
}
