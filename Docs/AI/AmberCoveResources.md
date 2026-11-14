# Amber Cove resources

Level11 contains five harvestable birches and five amber deposits. Resource points
remain children of ResourceRoot, so the existing ResourceSpawner and
ResourceRegistry manage discovery, loot dependencies and respawning.

- BirchPoint and BirchTwinPoint reuse Resource, TreeVisual and ResourceRespawnPoint.
  Birch uses the wood hit sound, axe animation and wood tool.
  Both contain the existing ForgePulse Tree prefab with autumn foliage and light
  bark material overrides; the source tree geometry is unchanged.
- AmberPoint reuses Resource, RockVisual and ResourceRespawnPoint. Amber uses the
  stone hit sound, pickaxe animation and stone tool, with AmberRubble for destruction.
  Its visible model is the existing RockMedium cluster with a honey-colored material.
- Both configs use three health, three to five drops on destruction, and one unit
  per drop, matching Wood and Stone. Scene points respawn after 30 seconds.
- Hit particles and shard prefabs use birch/amber colors. Loot uses the standard
  pickup mesh, collider, collection animation and billboard icon dimensions.
- Configs, point prefabs and effects are in Assets/Game/Resources. Loot prefabs are
  in Assets/Game/Prefabs/LootModels. Reuse the shared LootFactory for new scenes.
- Icons and TMP sprite assets are in Assets/Game/UI/Resourse. The shared Resourses
  sprite asset resolves Birch and Amber through its fallback list. HUD cells remain
  150 x 150, with transparent icon padding and a 512px WebGL import limit.

## Verification

In Level11 Play Mode, apply one damage to a birch and an amber deposit: both remain
available. Apply lethal damage: the birch falls, amber fractures, loot appears, and
both resources sink and deactivate. Collect each drop using Collector.TryCollect;
BackpackStacks and the matching HUD counter must increase. After 30 seconds plus
the emergence animation, both points must be available again. Repeat to verify
reset and fragment reuse. Run the same destruction check on ordinary stone.

The destruction path also supports rubble without a ParticleSystem. Keep Unity
null checks in RockFractureAnimation: null-conditional calls on a missing Unity
component can throw MissingComponentException and prevent sinking and respawning.

Checked in Unity 2022.3.62f2: first-hit survival, destruction/drop creation, collection,
30-second respawn, a second destruction, ordinary stone, both inline TMP sprites,
and HUD appearance. No player build was produced for this asset update.
