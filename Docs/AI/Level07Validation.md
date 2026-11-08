# Level07 completion validation

Validated 2026-11-09 in Unity 2022.3.62f2, Play Mode.

## Fixes

- Bound the wood helper offer to UnloadingAreaWood (1).
- Added IslandStoneMiner, a copy of StoneMiner using the Island Player NavMesh agent type, and assigned it only to Level07.
- Added Level07 to enabled Build Settings scenes.

## Runtime results

An accelerated integration scenario exercised resource damage and drops, Collector.TryCollect, resource transfers into construction zones, construction callbacks, trader transfers and sales, helper purchases, island purchase, objective notifications, completion persistence and the victory UI.

| Objective | Observed result |
| --- | --- |
| Build trading shops | 3/3 |
| Hire helpers | 2/2; both TryPurchase calls succeeded |
| Unlock desert island | 1/1 |
| Collect iron | 10/10 |
| Sell iron | 10/10 |
| Build houses | 2/2 |

AllObjectivesCompleted, LevelCompletionTracker.IsCompleted and saved completion for level 7 were true. Loading Level07 through MainMenu preserved WinWindowController; finishing the notification queue displayed the victory window. Application.CanStreamedLevelBeLoaded("Level07") was true. No direct objective progress reports were injected.

Resources were harvested with Resource.TakeDamage and collected normally. Construction consumed the configured resources. Twenty wood sold for 100 coins, allowing both helpers to be hired for 10 coins each. Iron was harvested and consumed for sales and both houses. The island purchase uses the existing configured zero price.

## Limits and cleanup

This was an integration scenario, not a keyboard-controlled playthrough. Walking, transfer/build animations and notification waits were accelerated; collection and trading used the real transfer and completion callbacks. Previous-level completion was supplied as test setup. Earlier navigation checks found complete paths to all five construction sites; controller traversal and bridge animation timing were not independently tested here. No player/WebGL build was run.

A direct editor launch without MainMenu lacks the existing persistent WinWindowController and logs that fact on completion. The normal MainMenu-to-Level07 entry path was separately verified and displayed the victory window.

Play Mode was exited and the original local save and generated font asset were restored. No test progress or temporary test code is included in the changes.
