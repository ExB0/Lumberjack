# Helper animation-event damage fix — 2026-11-08

The user clarified the intended behavior: helpers should apply damage from their swing animation event, followed by the tree's normal damage reaction; physical axe collision is unnecessary.

Final changes:
- Helper.AnimationHit validates the active harvest operation, target availability and a serialized 2-unit harvest range, then faces the selected target and calls Resource.TakeDamage once. This preserves the resource's ordinary health, hit visual, loot and destruction behavior.
- Removed helper hit windows, their coroutine and helper ToolDamageHitbox callback. The shared weapon hitbox now forwards contacts only to the player Harvester. Helper-owned tools remain valid visual tools without a missing-owner error.
- NavMeshAgent.updateRotation is disabled while harvesting and restored to its previous value in the async finally block.
- Corrected timeout text to say no animation hit was applied, rather than incorrectly claiming the event was absent.

Earlier contact-timing experiment (not retained): an isolated geometry sweep showed that small-tree contact occurred at about 0.83–0.87 seconds, while the original collision window opened at 0.9046 seconds. A helper-only adjusted clip was created and tested, but was removed following the user's clarification. LumberJack.controller was restored exactly; Harvest.fbx and its events are unchanged. No distance/scene edits were needed.

Final validation in Level06 Play Mode: 13 actual IslandLumberjack prefab instances; normal navigation, Animator, event relay and Resource.TakeDamage; test tree health100/backpack capacity100; weapon colliders deliberately disabled. At approximately 30 FPS, all 143 observed animation event crossings corresponded to exactly one health decrement, with zero missed or doubled damage samples. Log: animation-damage.txt.

Controlled guard checks passed: an event 10 units from the tree caused no damage; a nearby event reduced health by exactly one; a stopped helper caused no damage. Navigation rotation was restored after async cancellation settled (it is not restored synchronously inside StopWork). No game Console errors. Compilation passed. No WebGL build or long-duration production save/upgrade test.

Stopped Play Mode and restored targetFrameRate60/runInBackgroundfalse. Level06 remains open with its pre-existing unsaved changes; the scene was not saved. Temporary helpers, trader, collider disabling and health changes were removed by exiting Play Mode. Existing scene, shader and level-definition edits by the user were preserved.

Changed runtime files: Assets/Game/Scripts/Helper/Helper.cs and Assets/Game/Scripts/Player/Toolkit/ToolDamageHitbox.cs. No animation assets retained. Backups contain the original helper source and controller.
