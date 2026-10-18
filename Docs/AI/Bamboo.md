# Bamboo resource — 2026-10-19

Created in TerrainFourIslands, not TerrainThreeIslands. Three sample BambooPoint instances are under LevelSystems/ResourceRegistry/ResourceRoot/Bamboo Resources near the player at (49.5,11.50,41), (56.5,11.27,43), (60.5,11.08,40). The tropical island remains a separate next task.

Assets:
- Assets/Game/Resources/Points/BambooPoint.prefab — place under a configured ResourceSpawner.
- Assets/Game/Resources/Visuals/Bamboo.prefab — six-stalk model, existing Resource, TreeVisual, Outline and collision.
- Assets/Game/Resources/Configs/Bamboo.asset — 3 health, 3–5 loot on destruction, wood hit sound.
- Assets/Game/Prefabs/LootModels/BambooLoot.prefab — existing loot bag with bamboo emblem.
- Assets/Game/Prefabs/BambooAssets — static mesh (2,640 triangles), four shared materials, matching cut-stem respawn visual.
- Assets/Game/UI/Resourse/Bamboo.png — transparent icon, imported as single sprite, max 512, no mipmaps.

LootType.Bamboo appended as value 6; old values preserved. Bamboo uses the existing axe in ResourceToolSelector. LootFactory prefab has a Bamboo entry. TerrainFourIslands had no active factory and unbound ResourceSpawner/HUD references; instantiated the existing factory, wired registry and factory, and bound the existing counters plus new bamboo counter to the player's backpack. No capacity or economy changes. BambooPoint respawn is 30 seconds, inherited from WoodPoint. Trees shake and fall using the existing TreeVisual implementation; existing hit particles retained.

Validation: Unity compilation; materials and references; all three extraction approaches on existing NavMesh; visual inspection in Game view. Isolated Play Mode test passed registration, hit shake, destruction, 3–5 bamboo drops, actual Collector pickup, backpack count, HUD display, stump appearance, respawn/re-registration, restored pose and health. Test uses 1.5 seconds on an isolated instance to exercise respawn without changing the 30-second production prefab. Returns to TerrainFourIslands and removes temporary test scene. It invokes Resource.TakeDamage and Collector.TryCollect; full player movement/weapon-contact gameplay and WebGL performance were not tested. Existing terrain vegetation shader warnings appear on scene reopening.

Reports: Logs/Bamboo/validation.txt and play-validation.txt. Preview: Logs/Bamboo/Bamboo.png. Backups: Backups/TerrainFourIslands-Before-Bamboo (live pre-change scene and factory). Existing unrelated TerrainThreeIslands change preserved.

Icon generated using built-in imagegen. Prompt:
Create a single inventory resource icon for a low-poly stylized Unity lumberjack game: compact bundle of THREE freshly cut thick green bamboo poles, diagonally arranged lower-left to upper-right, slightly staggered lengths, clearly visible pale yellow hollow cut ends on the front, green segmented octagonal stems with chunky yellow-green raised nodes, one small pair of angular leaves. Match a game with simple faceted pine trees and low-poly ore icons. Clean flat polygon surfaces, medium green and lime green with dark green side shading, soft studio illumination, sharp readable silhouette at 64 pixels. Object fills 80% of square composition with margins. No ground, no base, no scenery, no drop shadow outside object, no rope, no text, no border, no frame, no badge. Actual transparent background.
