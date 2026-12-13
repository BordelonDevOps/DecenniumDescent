# Rebuilt Windows player startup observation

Codex launched `player-20261213T151715380Z/CampfireAmbush.exe` and inspected the actual Windows player through native UI control. The scene opened at fresh preparation, outside the camp at 00:00:00, with all four companions at their initial HP. Clicking the Soldier portrait selected him; clicking Prepare opened his equipment/preparation window with the native 0/5 loaded, 30 reserve state. These were presentation interactions only: no gameplay command or save-slot write was issued.

The player remains open with the Soldier selected. This is startup/UI observation, not a second complete fight or standalone performance qualification. Shot progression and hit/miss coverage are separately demonstrated by the retained Unity Play Mode probes.

The Windows network-access prompt was cancelled; no firewall exception was added. `PLAYER_STARTUP.log` retains the existing URP shadow-atlas downscaling warning. The build itself reported zero errors and zero warnings. `PLAYER_FILES.json` binds all 308 player output files; executable SHA256 is `0e74ad636ce1132a6165c348645008943dc1a5201978378827adf1d52de0312e`.

Codex concurs with GPT's `ACCEPTED_BOUNDED_CANCELLATION_AND_SOLDIER_SHOT_PRESENTATION` disposition. The requested startup observation is now complete. Full-fight capacity, responsiveness, complete kits, encounter closure and owner visual acceptance remain open.
