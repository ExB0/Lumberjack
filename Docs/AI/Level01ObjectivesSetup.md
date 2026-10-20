# Level01 objectives — integrated scene

Work is in the local `codex/level-objectives-20261019` branch, merged with the current main scene (544272ee). The older scene and deleted authoring tools from the original branch were not restored.

## Saved scene setup

- `LevelSystems/Buildings`: existing LevelCompletionTracker references LevelObjectivesTracker, Level01 data, the player's backpack Collector and the ready TraderWood instance.
- `Tutorial Trader - Ready`: existing wood trader prefab at (44, 11.27, 54), buys wood for 5 coins per unit. Mansion construction zone is retained inactive.
- `LevelSystems/Tutorial Waypoint`: trigger, visible ring and TutorialController. Steps reference reach_island, collect_wood and sell_wood. Sale step also has Wait For Sale, Wood and amount 10 configured.
- Tutorial steps use the existing objective state, so collecting 10 wood and previously committed sales are recognized. Other scenes can continue using the older distance/resource/build/sale conditions.
- Four wood points supply at least 12 wood before respawns. Existing island geometry and navigation are preserved.
- `Level Objectives Canvas`: open/close buttons, header and completion count outside the scrolling viewport, vertical ScrollRect, masked Viewport, Content layout and size fitter. Rows use `Assets/Game/Prefabs/UI/LevelObjectiveRow.prefab`. Completed rows retain their position and show a geometric checkmark.
- Player Collector, resource spawner, resource initial instances, camera, arrow, reward pool, wallet amount label and resource counters have explicit scene references.
- Corrected the stale Level01 GUID in the build scene list without changing scene order.

## Code corrections

The original branch contained literal backslash-n sequences in LevelDefinition, TutorialStep, TutorialController and Trader. These were corrected to real newlines. TutorialController now optionally shares objective progress and disposes/recreates conditions on disable/enable.

## Validation

Unity 2022.3.62f2 compiled the runtime and Editor assemblies. Scene validation checked missing scripts, required references, UI hierarchy, wood trader, tutorial steps and complete NavMesh paths from the player to the waypoint, four wood approaches and trader approach.

Runtime validation starts MainMenu and loads Level01. It exercises waypoint physics by moving the NavMeshAgent, applies damage to four trees, collects 10 real dropped wood items using Collector, sells them through Trader.SellAllAsync, verifies +50 coins and wallet text, completes the tutorial/win flow, checks button raycast visibility and open/close pointer events after rendering a frame, stable row identity and checkmarks, and tests scrolling with an overflowing viewport. User save.json is backed up and restored after the test.

The test drives gameplay APIs; it does not replace a full manual keyboard/joystick and axe-animation playthrough. WebGL player build and device tests were not run.

Existing warnings seen in MainMenu/Level01: missing CanvasGroup on SmoothCanvas/Buttons, and Nature/Soft Occlusion billboard shader warnings for SM_Env_Grass_Tuft_02, Desert_Pebbles_1 and Desert_Rock_1. They are outside the objective UI changes.

## Remaining setup

No required Inspector assignment remains for this scene's objectives. Objective icons and progress-fill images are optional and intentionally not used. Russian task labels are the configured content.

Start the normal game through MainMenu: it creates SaveManager, SoundManager and WinWindowController. Directly playing Level01 does not initialize those persistent services. A separate direct-scene bootstrap has not been introduced.

Editor commands under Tools/Lumberjack/Level01 Objectives allow inspection, scene validation and the isolated runtime check. Connect Scene refuses an already connected scene. Backups and detailed reports are in Backups/Level01-Before-Objectives (local artifacts, not runtime assets).

Final runtime check: PASS, no captured runtime errors. Play Mode exited and Level01 reopened. Four pre-existing warnings remain as listed above.
