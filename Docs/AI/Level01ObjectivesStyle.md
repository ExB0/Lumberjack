# Level01 objectives appearance — 2026-10-25

The existing objectives window now uses the wooden/green UI artwork, a graphic close button, three illustrated task cards, bound progress bars and the existing completion count. The HUD objectives button and gameplay logic are unchanged.

Changed assets: Level01.unity, LevelObjectiveRow.prefab, Level01.asset. Dedicated image copies and sprite import settings are under Assets/Game/UI/Objectives; shared source textures are unchanged. The sale task uses the existing coin icon.

The Editor-only Level01ObjectivesStyle tool provides Apply Forest Style, Preview Forest Style and Close Style Preview under Tools/Lumberjack/Level01 Objectives. Preview rows have DontSave flags and are removed on domain reload or before Play Mode. The saved window is initially hidden and the existing LevelObjectivesView opens it at runtime.

Validation: Unity compiled the Editor tool; required UI references and masked scrolling hierarchy passed; row bindings passed with zero, partial and complete progress. The window was visually inspected at narrow and wide Game views. No new runtime script was added. A full gameplay or WebGL build test was not performed for this appearance change.

Pre-change scene, row and level-data backups plus validation results are in Backups/ObjectivesRestyle-20261025. Existing unrelated project changes were preserved.
