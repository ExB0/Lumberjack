# Device controls and movement introduction

MovementDevice selects keyboard for desktop and joystick for mobile/tablet. WebGL uses a local jslib device check (mobile UA, iPad desktop UA plus multitouch). Native builds use Application.isMobilePlatform. Optional EnvirData_yg integration uses YG device data once the SDK is ready; that module is not currently present, so browser detection is the active WebGL path. Touch-capable Windows laptops retain keyboard controls. Editor defaults to desktop; test-only EditorTouchOverride can simulate mobile.

Mover now selects the input reader automatically and refreshes after SDK initialization. Legacy serialized _isJoystick is retained but no longer determines runtime selection. Keyboard supports WASD and arrow keys. JoystickArea ignores desktop pointer events and disables its raycast target. Joystick resets on focus loss and recomputes its radius when touched.

Level01 contains Movement Introduction on the objectives canvas. The nonblocking prompt supports ru/en/tr through existing YG language selection. It fades after 1.2 world units of actual movement with input. It repeats on each fresh Level01 load; no persistent tutorial/save flag was introduced.

Validated: Unity compilation, visible desktop prompt, simulated mobile pointer input moving the real player, automatic prompt hiding, restoring desktop input and raycast state. Six JS detector cases passed: Windows, touch Windows laptop, Android, iPhone, desktop-UA iPad, Mac. Real mobile browser/WebGL build and physical keyboard input remain device validation steps.
