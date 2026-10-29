# Level1 house construction

Scene: Assets/Game/Scenes/Level1.unity. This is a separate scene from Level01. Removed the wood merchant and TableWood stand; installed House Unload Zone at the former stand's X/Z, snapped to NavMesh ground + 0.03. Existing UnloadingArea prefab provides the visuals; scene overrides add ListNecessarySupplies with exactly 10 Wood, a kinematic trigger, and the CottageSmall 1 AppearEffect.

Level1.asset is a separate LevelDefinition: reach_island, collect_wood (10), build_house (1 house, costs 10 wood). Tracker references the zone and no merchants. The final tutorial arrow targets the zone and waits for build_house. Existing main-menu catalog/Build Settings and Level01 are untouched.

UnloadZone now reports Built(GameObject) after the appearance animation, including construction prefabs which are themselves buildings (no UnitSwitcher child unit). Existing Loaded(Trader) is preserved for merchant consumers. LevelObjectivesTracker uses Built for construction progress and Loaded for newly built merchant subscriptions.

Editor commands under Tools/Lumberjack/Level1:
- Replace Trader With House (Cmd+Shift+F2): edits only Level1, creates its definition, configures guidance.
- Validate House Construction (Cmd+Shift+F1): fresh Play session; uses actual Collector and trigger transfers with 9 then 1 Wood, checks no premature construction, exact resource consumption, one built event, all objectives completed, no merchant, zone hidden. Disables LevelCompletionTracker during the test to avoid writing player progress. Exit Play Mode after testing.

Validation: Unity Play Mode test passed. Reports/screenshots in ignored Temp/Level1HouseValidation. Real harvesting was not simulated; the test creates loot and feeds the real collection/transfer path. No platform build run.

## Placement / front-edge fix (2026-10-29)

The visible label strip extends to local y=-0.85, outside the former BoxCollider y range [-0.6, 0.6]. Expanded the Level1 trigger to size (1.4, 1.9, 3), center (0, -0.2, 0), preserving the user's current rotated marker transform. Construction now derives upright ground-plane orientation from the marker's right axis and passes it into AppearEffect.Play. The appearance spin is relative to that placement and ends on its exact rotation. UnitSwitcher also preserves parent orientation for separately spawned units.

The screenshot's DOTween warning named LevelProgressService.IsCompleted(int). Level1 lacked SaveManager, so direct scene launch could not read saved progression. Added a dedicated Save Manager root in Level1; its existing singleton behavior discards it when a manager already persists from the menu.

Validated in fresh Editor Play Mode with real collectible wood and physical zone trigger: the front-left label corner accepted nine wood, no early construction, tenth wood built one cottage, build event once, all objective states completed. Final house rotation matches marker within 0.1 degree and remains upright. LevelProgressService.IsCompleted(1) reads successfully. No errors or DOTween callback warnings during this test. LevelCompletionTracker was disabled only in Play Mode to preserve player save data; progression writes and full win flow were not exercised. Reports/screenshots: Temp/Level1HouseValidation and Temp/house-placement-runtime.txt.
