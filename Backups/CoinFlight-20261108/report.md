# Level06 sale coin animation — 2026-11-08

Cause: Player/Wallet UnloadingAreaImpacter._rewardPool was null in Level06. The RewardPool existed and was configured (VisualWallet, CanvasWalletIcon, Coins container), but Trader.ConfigureRewards marked _hasRewardView false because the impacter passed no pool. Level01–Level05 already contain this scene reference.

Fix: scene-only prefab override assigning Level06's RewardPool to Player/Wallet._rewardPool. No runtime scripts or UI layout changed.

Validation: reproduced a real sale of one test wood through Collector.TryCollect then Trader.StartInteraction. Before fix, wallet gained 5, backpack became empty and pool CountAll remained0. After fix, the same flow gained5 and created one UI coin; its trajectory was recorded in flight-trace.txt, then it returned inactive to the pool (CountAll1/CountInactive1). Inspected Game View while paused mid-flight: the gold coin renders between trader and wallet icon. No game errors observed. No build tested.

Temporary trader/wood and extra visual-only flight existed solely in Play Mode and disappeared on exit; background updates and pause restored. Level06 remains open with Wallet selected.

Backups preserve both disk Level06-before.unity and the in-memory unsaved scene Level06-unsaved-before.unity. Saving the repair also preserved the user's already-unsaved tutorial collection amount200 (disk previously10). That value was not changed by this repair.
