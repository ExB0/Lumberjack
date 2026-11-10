# WebGL optimization — 2026-11-10

Release build succeeded with zero errors. Output: /Users/admin/Downloads/Lumberjack-WebGL-optimized-20261110

Previous folder: 96.705 MiB. New folder: 46.229 MiB (52.2% smaller).
Data: 90.432 -> 39.956 MiB. Wasm: 6.154 -> 6.153 MiB.
Unity uncompressed texture report: 334.5 -> 140.4 MiB.
Comparison is with previous user build, not a fresh same-state baseline; user scene changes were preserved.

Changed 45 UI texture importers: WebGL-only max size 512 for selected icons, 1024 for panels/sheets. Source image bytes, sprite IDs/rects, default and other-platform settings unchanged. All meta diffs checked against backups: only WebGL overridden/maxTextureSize changed. 37 resulting textures use DXT; 8 remain RGBA32. Mobile GPUs may decompress DXT; device-specific format selection remains follow-up.

Backups and exact path/size manifest: Backups/WebGL-20261110/texture-plan.json.
Build-time TMP example font atlas modification restored to original, with postbuild copy retained in backup directory.

Particle issue unresolved: user reports fixed flicker when still, changing with camera movement near fire. CFXR Fire prefab referenced in Level01 and Level03. Smoke renderer casts shadows and smoke material enables dithered shadows. This is a hypothesis, not confirmed root cause; no particle changes applied. Need identify flame versus ground shadow, phone/browser, and reproduce on device.

No phone/browser runtime or visual-quality validation performed. Verify menu, settings, objective panels, helper shop, win panel, and fire while moving camera on target phone before publishing. Build is local and has not been uploaded.
