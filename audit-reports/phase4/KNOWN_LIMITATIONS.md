# Known limitations

- Windows x64 binaries were produced on Linux. WinMM playback, Microsoft SAPI, GUI behavior, display capture, hotkeys, process traces, standard-user launch and the full build-script run still require Windows validation.
- The 28 voices are fixed American and British English presets. The embedded bank also contains other languages, which the application does not expose. Dialogue OCR is English-only. The portrait box retains geometry for future use.
- Capture still depends on visible foreground pixels. Protected content, exclusive fullscreen, overlays and mixed DPI can affect OCR. Unusual names and text effects can cause incorrect pronunciations or recognition.
- Cancellation discards stale audio and stops playback. One native sentence batch can remain in progress until its callback returns. New stabilized text replaces pending text. A scene without a blank or OCR-recognizable change cannot be inferred automatically.
- The engine validates fixed file hashes and paths, with the extracted application directory remaining a trusted local boundary. The Windows ETW and installed speech behavior still require live acceptance. Revocation checks for NuGet signing remain incomplete.
- The first utterance includes model-session initialization. CPU latency and memory depend on the machine and settings. NVIDIA GPU support was evaluated from releases and is outside this CPU build. Actual GPU measurements are pending.
- Old OneCore IDs are retained in version 2 profile data. OneCore execution is absent, so those IDs do not select a Windows voice. SAPI fallback depends on installed Microsoft English voices.
- No public Windows archive is included in this release. The Windows SDK projection is removed. Redistribution verification still covers the .NET Windows runtime terms for a self-contained bundle and exact corresponding source for the bundled eSpeak implementation and data.
