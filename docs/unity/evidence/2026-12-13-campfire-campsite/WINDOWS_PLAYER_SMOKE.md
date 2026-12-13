# Final Windows player smoke — 2026-12-13

**PASS for the observed preparation and camera interaction scope.** The coordinator performed physical mouse input through CUA in the final Windows Development player. This is separate from the arranged Editor API probes and the longer Editor reload sequence.

## Run identity

- Build: `engine/artifacts/campfire-campsite/player-20261213T073501Z/BUILD_RESULT.json` — Succeeded, zero errors/warnings, 200,136,335 bytes.
- Build report SHA256: `79b8a1078f2f3668c7a2241063e91adb3528cb38a38f16cd1947b1a3ff3a0a98`.
- Executable and managed/native binary identities: [PLAYER_BINDING.json](PLAYER_BINDING.json).
- Observed process ID **77428**, window handle **4394712**, client size **1024×768**.
- Starting state: fresh source133 **SecuredPreparation**.

## Actual mouse observations

1. Selected the Soldier and opened **Prepare**. The portrait, equipment, **0 of 5 loaded / 30 reserve**, and the current-start prerequisite were visible.
2. Clicked **Wait**. The displayed native clock advanced to **00:00:01**. The shield-related reload prerequisite and **Remove shield — 6 seconds** action were visible without scrolling.
3. Closed the preparation window with its **×** control. Ground-pointer route preview returned.
4. Clicked **Camp**. The camera smoothly settled on the authored hearth terrain; all six enemies remained undisclosed during secured preparation.
5. Closed the player through the operating-system window close control after the smoke check.

No owner **Save** click was made. This Windows run did not execute shield removal or reload; the actual **5 loaded / 25 reserve** command sequence belongs to the separately retained [Editor mouse result](SOLDIER_RELOAD_MOUSE.json).

## Evidence and limits

The coordinator observed the screenshots in the conversation. **No local Windows screenshot was retained**, so this report does not substitute Editor screenshots or claim a local Windows image artifact. The evidence writer did not repeat these interactions; this document records the coordinator's direct observations and binds their stated final build.

This pass demonstrates the listed player startup, preparation-window readability, one admitted Wait action, close/route-preview recovery, terrain-focus movement and preserved enemy concealment. It does not establish a full battle, a Windows reload completion, owner visual approval or final GPT acceptance. Those acceptance states remain open.
