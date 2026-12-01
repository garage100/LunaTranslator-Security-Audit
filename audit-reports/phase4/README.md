# GameVoice Local v0.2.0

GameVoice Local reads English game dialogue aloud on Windows x64. It uses local screen capture, Tesseract OCR, and the Kokoro-82M neural voice model. A local Microsoft SAPI voice can play a line if Kokoro cannot, with the fallback reported in the application.

## Get started

- Build from a checked-out copy of this directory with the command in [BUILD_GUIDE.md](BUILD_GUIDE.md).
- Extract the whole local bundle and run GameVoice.Local.exe as a standard user. Keep the native libraries, models, and Kokoro data beside it.
- In **Capture**, create a profile, select a windowed or borderless game, and mark its dialogue region. Set an optional speaker-name region, start monitoring, and return to the game.
- In **Voices**, set defaults for narrator and unknown speakers, enter preview text, and listen. Kokoro offers 28 American and British English voices. In **Characters**, give each named character any voice and optional speed and volume overrides. Select **Preview character** to audition those choices.
- Enable the optional correction hotkeys to replay and assign a last recognized named line from the foreground game. **Diagnostics** shows OCR and voice-engine activity.

Profiles use local JSON in %LOCALAPPDATA%\GameVoiceLocal. The application reads validated version 1 profiles and saves version 2. Dialogue and snapshots are held in memory. No user reference audio is taken.

The synth and core tests run on Linux and the app was cross-built for Windows x64. Windows audio, UI, and capture steps are in [SECURITY_VERIFICATION.md](SECURITY_VERIFICATION.md). See [KNOWN_LIMITATIONS.md](KNOWN_LIMITATIONS.md) for the scope of testing.
