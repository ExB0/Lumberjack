# Level 01 objectives setup

The Level01 definition now contains three objectives: reach the marked point, collect 10 wood, and sell 10 wood. Runtime progress resets when the scene is reloaded, matching the current level state behavior.

## Scene wiring

1. On the GameObject that already has LevelCompletionTracker (currently Buildings), add LevelObjectivesTracker.
2. Assign Level01 as Level Definition and the player's Collector as Player Collector. Add the prebuilt Trader to Traders. Build zones can be left empty when they are children of this GameObject.
3. Assign the new tracker to LevelCompletionTracker's Objectives Tracker field.
4. Place a trigger collider at the movement waypoint, enable Is Trigger, add LevelObjectiveTarget, and set Objective Id to reach_island. Assign the same LevelObjectivesTracker.
5. Add LevelObjectivesView to an always-active Canvas object. Assign the tracker, open/close buttons, window panel, ScrollRect, Content transform, row prefab, and completion counter. Keep the header and close button outside the ScrollRect viewport. Use a vertical scrollbar and a VerticalLayoutGroup on Content.
6. For the tutorial's trader step, set Wait For Sale, Sale Loot Type to Wood, Required Sale Amount to 10, and use the Trader transform as Target.

The tracker counts only committed player pickups and sales. Helper sales are ignored. The existing win flow fires after all configured objectives are complete; scenes without an objective tracker keep the previous build-count behavior.
