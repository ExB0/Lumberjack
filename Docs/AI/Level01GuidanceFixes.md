# Objective feedback and guidance fixes — 2026-10-25

Observed: completed progress bars retained black ends; the waypoint ring remained after arrival; collection guidance kept its original tree after destruction.

Causes and fixes:
- Filled UI used UISprite with transparent margins. The row now uses an opaque white sprite tinted green, with fill bounds matching the track. The authoring tool uses the same sprite so restyling does not restore the defect.
- LevelObjectiveTarget only reported arrival. It now subscribes to objective progress, updates the assigned marker visual on completion and re-enable, and unsubscribes on disable. Level01 explicitly references Waypoint Ring; the tutorial host stays active.
- TutorialController assigned the collection target once. Collection steps now retain an available resource and find the nearest available resource of the objective's loot type in the same scene when it becomes unavailable. If none exists, guidance hides and searches at 0.25-second intervals. A resource returning during that interval cannot leave stale cached guidance.
- ArrowLine.Hide now clears its target; inactive or destroyed targets clear the line instead of leaving it visible.

Verification: Unity compiled. Tools/Lumberjack/Level01 Objectives/Test Guidance Regression passed in a temporary additive Editor scene using the real components: marker completion/re-enable; TakeDamage destroying two resources and retargeting; no resources; resource reappearance; persistent arrow hiding; collection completion; progress at 0/50/100%; opaque sprite pixels and zero fill offsets. The temporary scene is closed afterward and the original scene restored. Report: Backups/ObjectivesRestyle-20261025/guidance-regression.txt.

This is controlled Editor regression coverage, not a full gameplay/physics or WebGL build test. Existing scene and row backups precede the serialized repair. No save data was modified by the regression checks.
