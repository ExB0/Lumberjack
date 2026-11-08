# Helper hit investigation — 2026-11-08

Requested scope: test intermittent helper swing without damage. No permanent game-code or scene changes were made.

## Reproduction and evidence

Tested the Level06 IslandLumberjack prefab, which is the prefab configured by that scene's HelperShop. The base Lumberjack prefab uses agent type 0 and cannot navigate the island mesh; this was a diagnostic prefab-selection error, not a defect in Level06's configured helper. Initial probing of Level03 was also unsuitable for the base prefab. Final measurements below were on Level06 with IslandLumberjack.

Spawned 13 helpers in Play Mode with real initialization, navigation, Animator event relay, tool MeshCollider and Resource.TakeDamage. Added a temporary trader for initialization; resource health and backpack capacity were increased to 100 only at runtime to keep repeated strikes observable. No purchase, delivery or save-completion flow was invoked. Dynamic Editor callbacks recorded animation hit-window transitions and _hasHitThisWindow, and detached automatically at their deadlines.

Completed baseline window sample: 167 closed animation hit windows, 161 applied damage, 6 did not. Two helpers missed two consecutive swings and timed out/reselected their tree. The Console warning says AnimationHit was not received, but the recorded windows prove AnimationHit was received: the missing event is actual weapon contact.

Helper.HarvestAsync calls FaceTargetResource once while NavMeshAgent.updateRotation remains true. Live facing errors of roughly 30–42 degrees were measured after arrival. A controlled isolation used the exact failed small tree at (57.76, 11.14, 37.13) and helper position (57.17, 11.17, 37.22). With navigation rotation disabled and the original observed facing 55.01 degrees retained, repeated animated swings left tree health at 100. Changing only facing to 98.59 degrees (toward the tree) caused health to fall to 88. This confirms incorrect facing can cause repeatable no-damage swings.

Across the broader runtime rotation experiment, 142 closed windows produced 140 hits and 2 misses despite facing near zero error. Therefore, rotation does not explain every intermittent miss. ToolDamageHitbox currently samples contacts in FixedUpdate, while the Animator uses Normal mode and the contact window lasts 0.15 seconds. A frame/physics sampling mismatch is a hypothesis for the remaining misses, not a confirmed second root cause. No claim that the remaining two misses were fixed.

## Suggested next correction

During harvesting, temporarily disable NavMeshAgent.updateRotation, face the resource, and restore the prior value when harvesting exits (including cancellation). Independently inspect rendered weapon motion against physics contact samples at varying frame rates before changing hit detection. Do not replace physical contact with unconditional distance damage.

## Preserved state

Stopped Play Mode. Returned to Level06 with its original unsaved state still marked dirty; did not save it. Runtime helpers/trader and health changes disappeared. Restored Application.runInBackground to false. The existing modifications to Level02, Level03, Level06 and IllustratedIslandGround.shader were unchanged by this investigation. No WebGL build was tested.

Evidence: baseline.txt (initial three-helper state trace), windows.txt (13-helper baseline), rotation-experiment.txt. In-memory diagnostic execution failures and unsupported prefab probes were separated from game behavior.
