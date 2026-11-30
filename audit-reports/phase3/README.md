# GameVoice Local

GameVoice Local is a Windows x64 app for reading on-screen English game dialogue aloud. Choose a foreground game window, mark where dialogue appears, and map visible character names to installed English voices.

## Build and run

Use [BUILD_GUIDE.md](BUILD_GUIDE.md) to build an unpack-and-run folder with a pinned toolchain. Run GameVoice.Local.exe as a standard user. Keep its DLLs and models folder next to the executable. A Windows machine needs an installed English OneCore or Microsoft SAPI voice. The app uses local screen pixels and local speech APIs.

## Set up a game

1. Open the game in windowed or borderless mode. In **Capture**, create a profile and choose the game window.
2. Select **Select dialogue**, switch to the game during the countdown, then drag around the text in the snapshot. Set a separate **speaker** box if names are visible. The optional portrait box saves geometry for future use.
3. In **Voices**, choose voices, the unrecognized-speaker fallback, speed, volume and queue behavior. Select **Preview voice** to hear a sample. Save settings when finished.
4. In **Capture**, start monitoring and return to the game. **Diagnostics** shows the latest reading, OCR counts, queue depth and capture status.
5. In **Characters**, save a speaker and optional aliases under Male, Female or Narrator. You can also enable Ctrl+Alt+Shift+1, 2 or 3 in **Voices**. While the game is foreground, those shortcuts replay the last detected line with the chosen role and save the mapping if the OCR result had a speaker name.
6. Use **Stop monitoring** to stop reading or **Stop / clear speech** to empty the queue and interrupt playback. Switching away from the game pauses capture and playback.

Role labels affect voice routing. The app leaves voice assignment to the player. Profiles are saved in %LOCALAPPDATA%\GameVoiceLocal. The app keeps screenshots and detected dialogue in memory. See [KNOWN_LIMITATIONS.md](KNOWN_LIMITATIONS.md) and [TEST_REPORT.md](TEST_REPORT.md) for Windows acceptance gaps.

## Source and license

This directory contains the complete GameVoice application source. The application comes from a separate implementation on the audited LunaTranslator v12.1.4.3 base, commit d6ec6a8a28d87c7a381ea86cb3de555fbbc48d96. GameVoice source is GPL-3.0-only. Redistribution terms and upstream source locations are in [LICENSES](LICENSES/) and [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
