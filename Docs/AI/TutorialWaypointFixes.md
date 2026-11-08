# Level01 Tutorial Waypoint repair — 2026-11-08

## Confirmed defects

- TutorialController._startOnAwake was false. Awake deactivated the tutorial host and no caller restarted it, so guidance never began.
- Distance steps advanced before marker triggers could activate the next target. Bonfire and tent steps also completed merely on approach.
- LevelObjectiveTarget advanced collection and bonfire chains on contact even though ReportReached rejects their non-arrival objective types. It did not reconcile completion while inactive.
- The tent marker referenced nonexistent build_tent; the level definition and UnloadZone use build_house.

## Changes

Level01's seven steps: CompleteObjective(reach_island), CompleteObjective(approach_building), HaveResource(Wood,4), LightBonfire(light_bonfire), CompleteObjective(pickup_axe), HaveResource(Wood,4), BuildStructure(House Unload Zone 1). Auto-start enabled. Inventory conditions deliberately accept already collected wood and require actual backpack contents after bonfire consumption.

LevelObjectiveTarget retains its one-time Reached notification on arrival, but activates the next marker/hides itself only when its matching objective completes. OnEnable reconciles already completed state. Unrelated Stone.asset changes preserved.

## Validation

Unity compiled without script errors. Live Level01 Play Mode verified:
- Game View visibly renders blue arrows from the player to the initial circle.
- Real physics triggers complete the first and second markers and advance the arrow.
- Two test WoodLoot prefab instances, each initialized with 4 wood, were collected through Collector.TryCollect and the normal collection animation.
- First collection advances to the active bonfire; contact alone does not enable the axe.
- Actual bonfire unloading consumes the first 4 wood; IsLit then enables the axe and advances guidance.
- Actual axe trigger advances to the second inventory step, which waits with an empty backpack.
- Second collection advances to BuildStructure. Contact alone does not complete it.
- Actual unloading/construction creates the tent, finishes the tutorial and hides the arrow. The building collider is offset from the root Transform, so the test entered its actual bounds center.
- A completed arrival marker stays hidden after re-enable.
- Controlled resource unavailability retargets guidance to another available resource.

LevelCompletionTracker was disabled only in Play Mode before construction to prevent the test from awarding/saving level completion. As a consequence, ObjectiveCompletionToast.Finished had no subscriber and its existing unconditional Invoke produced a test-only NullReferenceException at line 106; this unrelated UI code was not changed. No tutorial-related runtime errors occurred. Background frames were temporarily enabled for automation and restored. Play Mode was stopped; Level01 remains open with Tutorial Waypoint selected.

No WebGL build or full manual movement/harvesting playthrough was run. Existing level objective collection counters are outside this repair; both Wood collection goals currently count the same collection events globally, whereas the tutorial inventory steps require actual available wood at each phase.

Backups: Backups/TutorialWaypoint-20261108/Level01-before.unity and LevelObjectiveTarget-before.cs.
