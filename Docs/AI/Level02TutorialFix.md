# Level02 trader tutorial — 2026-11-08

Confirmed reproduction: after real trader construction, BuiltStructure was TraderWood(Clone), but the tutorial remained at step index 1, build_trader was incomplete, and its arrow target Square was inactive. The UnloadingAreaWood prefab instance inherited objective ID build_house, whereas Level02 defines build_trader.

Fix: added a scene-only prefab override _objectiveId=build_trader to the trading shop UnloadZone in Level02. No shared prefab or runtime code changed.

Validation in live Play Mode: collect test WoodLoot (10) through Collector.TryCollect; enter the real construction collider; actual unloading/construction completes build_trader; tutorial advances to index 2 HaveResource with zero wood, pointing to an available tree and 11 line vertices. Collect another test WoodLoot (10) away from the trader; tutorial advances to index 3 and points to the built Trader. Console had no errors after the construction transition. Did not sell the final resources or award level completion. No WebGL build. Stopped Play Mode, restored background setting, selected the repaired zone. Backup: Backups/Level02Tutorial-20261108/Level02-before.unity.
