# Device controls and movement introduction

MovementDevice selects keyboard for desktop and joystick for mobile/tablet. WebGL uses a local jslib device check (mobile UA, iPad desktop UA plus multitouch). Native builds use Application.isMobilePlatform. Optional EnvirData_yg integration uses YG device data once the SDK is ready; that module is not currently present, so browser detection is the active WebGL path. Touch-capable Windows laptops retain keyboard controls. Editor defaults to desktop; test-only EditorTouchOverride can simulate mobile.

Mover now selects the input reader automatically and refreshes after SDK initialization. Legacy serialized _isJoystick is retained but no longer determines runtime selection. Keyboard supports WASD and arrow keys. JoystickArea ignores desktop pointer events and disables its raycast target. Joystick resets on focus loss and recomputes its radius when touched.

Level01 contains Movement Introduction on the objectives canvas. The nonblocking prompt supports ru/en/tr through existing YG language selection. After 1.2 world units of actual movement with input it shows a success check for 1.15 seconds, then fades out over 0.4 seconds. It repeats on each fresh Level01 load; no persistent tutorial/save flag was introduced.

Validated: Unity compilation, visible desktop prompt, simulated mobile pointer input moving the real player, automatic prompt hiding, restoring desktop input and raycast state. Six JS detector cases passed: Windows, touch Windows laptop, Android, iPhone, desktop-UA iPad, Mac. Real mobile browser/WebGL build and physical keyboard input remain device validation steps.

## Animated card (2026-10-27)

Level01 now serializes a 760 × 272 movement card with a dedicated wood/gold/green background, positioned below the completion toast. Keyboard caps press and tint on a looping demonstration and actual WASD/arrow input. The touch variant animates a joystick knob, ivory finger, and ripple. Entry uses a 0.65-second eased overshoot, the frame glints periodically, and real travel fills a small progress track. Completion replaces controls with an animated check and localized ru/en/tr success text. All graphics and canvas groups are nonblocking. Animation uses unscaled time and allocates no objects per frame.

`MovementTutorialAuthoring` provides Style Movement Tutorial (Cmd+Shift+F5) in Edit Mode and Validate Animated Movement Tutorial (Cmd+Shift+F4) in a fresh Play session. The latter checks both input presentations, key and knob motion, actual movement completion, check visibility, auto-hide, and raycast safety, then restores desktop mode. Result and screenshots go to ignored `Temp/MovementTutorialValidation`. Validation passed in Unity 2022.3.62f2; phone mode was simulated in the Editor, not on hardware.

Artwork in `Assets/Game/UI/MovementTutorial`: Card.png and Finger.png, generated with built-in imagegen. Prompts: blank front-facing honey-oak tutorial card, fine gold trim, dark green interior, small leaf crest, transparent exterior, no text; isolated ivory touch-hand icon pointing upper-left, soft bevel, transparent exterior, no text. Dynamic text and controls remain separate Unity UI elements.

### Success badge visual repair
The original check used two independently rotated rectangular Images, leaving an uneven elbow; its rim enlarged Unity's small built-in Knob sprite. Replaced only the tutorial success artwork with `SuccessBadge.png`, a single seamless sprite. Existing success transform and animation are unchanged; old decorative children are inactive. Generated using built-in imagegen with the prompt: front-facing gold-rimmed emerald completion badge, one continuous beveled lime-green check, crisp at small sizes, transparent exterior, no text. Repair Tutorial Success Badge (Cmd+Shift+F3) updates only this scene element.

## Level1 reference repair (2026-10-29)

Level1 retained old RectTransform references in MovementIntroduction._success and _glint after these fields became SuccessPresentation and GlintPresentation. Its _progress was null and no TravelTrack existed, causing Update line 96 to throw each frame. Added the three presentation components to the existing visuals and connected their typed references. Moved MovementIntroduction from the objectives Canvas onto the Movement Introduction card, matching its GetComponent-based RectTransform/CanvasGroup ownership and preventing completion from disabling the entire objectives Canvas. Level01 was not edited.

Editor Play Mode regression check injected completed travel after two seconds, verified full progress, visible success state, and automatic dismissal. Passed with zero runtime errors during the check. This is a presentation/lifecycle check, not a hardware input test. Temporary test script removed from Assets; evidence retained in ignored Temp/MovementProgressRepair. Existing obsolete TextureImporter.spritesheet warning is unrelated.

## Level1 menu migration after pull (2026-10-29)

At HEAD 15664002, upstream MenuController/TaskButton/Settings/MovementIntroduction wiring existed in Level01 but not the local Level1 scene. Level1 therefore logged missing objectives/settings targets plus MovementIntroduction Awake line 73 / OnDisable line 99 exceptions from its unassigned _menuController.

Migrated Level1 in the Editor: UI root now owns MenuController and SmoothCanvas; settings root owns Configurater/SmoothCanvas; TaskButton and Settings have their proper scene targets; both Back buttons reference the menu with obsolete persistent callbacks removed. MovementIntroduction references the menu. Moved LevelObjectivesView and ObjectiveCompletionToast onto their own existing panels, matching upstream component ownership; objectives SmoothCanvas controls only its window. No upstream runtime scripts or Level01 scene were modified for this migration.

Play Mode regression passed: startup, simulated movement-tutorial completion, restored HUD, real Button.onClick events opening and closing objectives and settings, and exit from Play Mode, with zero errors/exceptions captured. House definition and BuildHouse icon preserved. Backup and test evidence: Temp/Level1MenuRepair. Temporary Editor diagnostics removed from Assets after validation.

### Task button pointer fix
Removed the legacy standalone `Open Objectives` button from Level1's objectives Canvas. It had an empty onClick and overlaid the working TaskButton in CanvasButtons, intercepting pointer events. The prefab TaskButton is retained. Regression now uses EventSystem.RaycastAll at the visible button center, asserts the first hit belongs to TaskButton, and dispatches a pointer click through ExecuteEvents before checking that objectives open. This passed along with window closing and settings navigation, with no runtime errors. Earlier direct onClick coverage had missed the overlay.
