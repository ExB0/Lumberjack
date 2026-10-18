# Tropical island — TerrainFourIslands

Scene: `Assets/Game/Scenes/TerrainFourIslands.unity`.
Hierarchy: `Terrain/Tropical Island`. Center (50, 146) in world XZ, radii approximately 36 × 34 m, plateau near Y=11.5. Plants and harvestable resources intentionally left for manual placement.

- Own mesh and matching ground collider, pale sand coast and green plateau.
- Decorative rock prefabs reuse existing game geometry.
- Turquoise lagoon at Y=10.35; navigation excludes its water and the ocean.
- Waterfall and small impact foam use animated shaders, static meshes, no runtime scripts, particles, refraction or extra cameras.
- Northern meadow bank (50, 9.2, 82), tropical bank (50, 9.2, 116). 34 m span, flat approach width 7.2 m. Markers under `Terrain/Tropical Bridge Approaches - No Bridge`. No bridge created.
- Scene-specific copies of meadow mesh, ocean material/depth map and navigation preserve shared assets used by previous scenes. Only northern meadow landing and obstructing decorative rocks adjusted.

Assets: `Assets/Game/Scenes/TerrainFourIslands/Tropical`.
Editor tools: `Tools/Lumberjack/Four Islands`. Build rejects existing island to avoid overwriting manual edits. Preview/Validate can be repeated. Polish Waterfall regenerates only its owned ribbon and should not be used after manual waterfall mesh edits.
Backup: `Backups/TerrainFourIslands-Before-Tropical/LiveScene-*.unity`.

Validation: Unity C# and ground/waterfall shader compilation succeeded; no missing scripts. Navigation passes from meadow to north landing, tropical landing to plateau, around lagoon; water and sea gap blocked; previous east/west meadow approaches still connected. A temporary test deck connected the new banks, then was destroyed and original final navigation restored. Actual Unity renders in `Logs/Tropical`. WebGL build/browser performance and player-controlled traversal were not tested.

## Tropical atmosphere revision
Added 7 decorative existing palm prefabs and 18 shared-mesh broadleaf clusters around the rear lagoon and cliffs, leaving front placement areas open. These are scenery, not harvestable resource points. Added mossy cliff material and a rock overhang with side pieces covering the waterfall source; checked from overview and side (`Logs/Tropical/WaterfallSide.png`). Lagoon color shifted toward turquoise. Navigation rebaked to a new scene-specific asset; all existing route checks pass. Backup before revision in `Backups/Tropical-Atmosphere`. No new runtime scripts or particle systems.

## Harvestable palms
The 7 palms are now resource points under `LevelSystems/ResourceRegistry/ResourceRoot/Palm Resources`. Prefabs in `Assets/Game/Prefabs/PalmResources` reuse the existing `Wood.asset`, Tree Resource/TreeVisual/Outline, WoodPoint respawn behavior, and Wood loot/factory/UI. No new loot enum, config or icon. Each palm has a trunk-centered pivot and resource collider; palm 3 moved clear of the cliff, all trunks fitted to ground. Navigation and approach points checked for all 7 instances.

Isolated Play Mode validation of PalmPoint1 passed: 3-hit health, shake, fall, 3–5 Wood items, collection into Wood backpack counter, stump, respawn and restored health/pose. Other variants share identical logic; scene approach checks in `Logs/Palms/validation.txt`, lifecycle report in `Logs/Palms/play-validation.txt`. Test used Resource.TakeDamage and actual Collector, not player-controlled axe contact or browser build. Backup in `Backups/Before-Harvestable-Palms`.

## Palm outline and hit FX repair
Reported warning: Outline cannot process unreadable Palm_Tree_6. Baseline confirmed all three palm source meshes were unreadable. Created readable copies used only by the 7 harvestable palm prefabs; source FBX importer settings restored. Outline code unchanged. New pooled `PalmHitFX` emits 7 green leaf fragments and 5 wood chips, lifetime 0.5–0.9 seconds, no collision/shadows. Removed the old palm ShardSpawner and replaced the old hit ParticleSpawner references; pool starts at 1, capped at 3. TreeVisual now has a serialized local hit position (default 0,3,0), fitted per palm to its slanted trunk.
Play Mode regression checks passed: all 7 prefab meshes readable, outline fill applied, particle emission, shake/fall, Wood loot collection, HUD and respawn. Runtime screenshot: `Logs/Palms/OutlineAndHit.png`. No WebGL browser test. Backups: `Backups/PalmEffects`.

## Waterfall base finish
Submerged the ribbon's lower edge 0.85 m, extended it toward the lagoon, added irregular alpha fade including a surface-height fade at lagoon Y=10.35, and replaced concentric-ring-only foam with a denser irregular white core. Added low-poly spray at 16 particles/second, maximum 18 live particles, no collision or shadows. Verified shader compilation and close-up Unity render with simulated particles (`Logs/Tropical/WaterfallBase.png`). No navigation/collider changes. Backup in `Backups/WaterfallBase`. No browser performance measurement.

## Waterfall safety and tropical ambience
`Waterfall Safety Barrier` adds eight low mossy rocks across the shore entrances and a solid Default-layer box filling the cliff interior (center 50,15,165; size 24,20,18). A matching NotWalkable volume excludes the trapped area; navigation saved to its own asset. Static validation found zero walkable samples behind the falls, maintained lagoon and landing routes, and found all tropical resource extraction points on navigation.

`Tropical Weather - Near Player` reuses Weather.BiomeAmbientParticles for island-local emission with edge fade/gusts: 28-leaf cap, 16 small firefly cap, 4 wind-trail cap. Wind uses the existing CFXR4 Wind Trails prefab; removed its effect lifecycle script on this scene instance so the biome controller owns stopping/restarting. `Waterfall Mist - Nearby Only` adds 6 softly fading particles capped, enabled only close to the falls. No new runtime scripts; no particle lights/collision for the added custom layers. Source wind prefab unchanged. Backup: Backups/TropicalSafety. WebGL browser performance unmeasured.
Isolated Play Mode validation passed using copies of the saved ambience/barrier and the actual MovementCollisionChecker with player agent dimensions: collision blocks all four approaches; all four particle layers emit within their caps, stop outside the biome, resume on re-entry and clear on disable. Peak counts during test: mist 4, leaves 13, fireflies 6, wind 2. Report: Logs/Tropical/WeatherPlayValidation.txt. Test scene removed and TerrainFourIslands reopened.
