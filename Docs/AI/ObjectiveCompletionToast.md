# Objective completion notification

Level01 now has ObjectiveCompletionToast on Level Objectives Canvas, independent of the objectives window. It listens to LevelObjectivesTracker.ProgressChanged and queues each newly completed ID once. Already completed goals on enable are not replayed. Disable clears pending presentation and unsubscribes.

Presentation uses the existing Row sprite and objective icons: fade/slide in 0.3 s, animate the last observed progress to full over 0.8 s, reveal the existing geometric checkmark, hold 2 s, fade out 0.25 s. Uses unscaled time and does not intercept pointer input.

The redundant completion heading is hidden; completion is conveyed by the full bar and checkmark. Descriptions use the existing LevelObjectiveDefinition.Description, which is currently not localized by this feature.

Editor tool: Tools > Lumberjack > Level01 Objectives > Install Completion Toast. Test Completion Toast runs only in Play Mode and completes the reach objective through the real tracker. It verifies duplicate rejection, full fill/check visibility and automatic hiding. Test progress is runtime-only; restart Play Mode to reset it.

Validated in Unity 2022.3.62f2 Play Mode: real completion event, duplicate completion ignored, fill to 100%, graphical check visible, automatic disappearance. Queue/all-complete branch inspected but not exercised through full level gameplay. WebGL build not run.
