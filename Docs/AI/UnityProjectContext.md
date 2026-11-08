# Unity project context

Focused inspection: 2026-11-08, baseline commit dbf66b74.

- Confirmed root: `/Users/admin/Downloads/Lumberjack`; Unity 2022.3.62f2; active build target WebGL.
- Built-in renderer (no SRP package); legacy Input Manager (`activeInputHandler: 0`). Player movement uses NavMeshAgent and KeyboardInput/Mover.
- First-party runtime code: Assets/Game/Scripts; authoring and validation: Assets/Editor; level data: Assets/Game/Levels; scenes: Assets/Game/Scenes.
- MonoBehaviour components with serialized references and C# events. LevelObjectivesTracker owns objective state; LevelObjectiveTarget reports arrival and advances marker chains on actual objective completion; TutorialController owns arrow steps.
- Build scenes: MainMenu then Level01 through Level06. Startup menu flow and unrelated systems were not audited.
- Relevant dependencies: AI Navigation 1.1.7, TMP 3.0.7, uGUI 1.0.0, UniTask, DOTween in project. No networking package identified in manifest.
- Unity MCP is connected and supports live component inspection, in-memory C# execution, compilation and Play Mode checks. Existing Editor validation scripts exist; no first-party dedicated test assembly found in the inspected directories.
- Preserve existing work: Stone.asset already had loot-count changes before this investigation. No changes to synced ChatGPT project sources.

Sources: Packages/manifest.json, ProjectSettings/ProjectSettings.asset, EditorBuildSettings.asset, Level01.unity, TutorialController.cs, LevelObjectiveTarget.cs, LevelObjectivesTracker.cs, Mover.cs. Inspection limited to movement and tutorial guidance.
