# TerrainTwoIslands

The existing meadow island is retained. A separate mineral island is under
`Terrain/Mineral Island`, with its own ground mesh, collider, materials, six
angular ridges and decorative boulders. Place harvestable resources in
`Resources - Place Gold and Crystals Here`.

## Bridge connection

`Terrain/Bridge Connection - Ready to Build` contains the project's existing
`Paths.PathSpawner`, configured with `BridgeSection`, `BridgeThreshold`, fitted
span, sequential placement and the Terrain navigation surface.

- StartPoint - Meadow Bank: (88, 9.2, 55)
- EndPoint - Mineral Bank: (112, 9.2, 55)
- Span: 24 Unity units, 19 fitted sections and two thresholds
- Deck width: 5.2; level landing pads have additional side clearance

The bridge is intentionally unbuilt. Assign this PathSpawner to your existing
LandPurchaseData's Path field, and supply your intended purchase zone, wallet,
price and passage blockers. No purchase price or new purchase trigger was added.
The start and end points may be swapped for the opposite build direction.

Navigation was checked in the editor with the actual fitted bridge prefabs:
meadow-to-landing and landing-to-mineral-clearing routes succeed; before the
bridge there is no crossing; with the test deck both directions succeed. Test
segments were removed and the saved NavMesh contains two separated islands.
The PathSpawner configuration validator returns true. Purchase animation and
wallet spending were not exercised.

## Scene isolation

The meadow ground is cloned only to shape its narrow bridge approach. The
original TestTerrain assets are not changed. TwoIslandNavigation is a separate
asset. The scene-local ocean has a combined seabed map for both islands. The
extra overlapping root Ocean object is disabled, not deleted.

Backup: Backups/TerrainTwoIslands-Before-MineralIsland/TerrainTwoIslands.unity.
Authoring/preview/validation commands: Tools > Lumberjack > Two Islands.
