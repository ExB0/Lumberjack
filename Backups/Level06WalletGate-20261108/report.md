# Level06 current wallet balance guidance — 2026-11-08

Final clarified requirement: display the island arrow only while the current PlayerWallet balance is at least200; hide it below200; stop after unlock. The prior cumulative-earnings interpretation is superseded.

Implementation: an optional wallet reference and minimum world-arrow balance inside the existing TutorialController. Subscribes to PlayerWallet.MoneyChanged on enable, unsubscribes on disable. No additional component or per-frame wallet polling. Existing controller world-target resolution honors the optional gate; unset threshold0 preserves behavior in other scenes.

Level06 Tutorial Waypoint now has one CompleteObjective(unlock_island) step with the existing BridgeActivationArea target. _guidanceWallet references Player/Wallet and _minimumGuidanceBalance is200. The cumulative earn_money step no longer gates this arrow. The separate level objective data was not changed.

Validation: Unity compilation without errors. Play Mode wallet balance sequence0,199,200,250,150,200,199,200 showed the expected hidden/visible arrow each time, including repeated spend/re-earn. Disabling the controller hides guidance and stops reactions; re-enabling at200 restores it. Actual tracker.ReportIslandUnlocked(unlock_island) completes the step and hides the arrow; adding more money afterward does not revive it. Earnings objective remained incomplete during this test, so no level completion save triggered. No Console errors during checks. No WebGL build.

Stopped Play Mode; test wallet changes discarded, background setting restored. Level06 open with Tutorial Waypoint selected. Scene saved with the prior coin-animation reference and unrelated user edits preserved. Backups contain the pre-change script and disk/in-memory scenes.
