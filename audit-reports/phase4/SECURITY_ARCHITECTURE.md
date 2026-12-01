# GameVoice Local v0.2.0 architecture

The release extends the isolated GameVoice app. It keeps Phase 3 window capture, OCR, foreground validation, profile storage, and explicit hotkeys. The game process is never opened for memory access. The application maintains a standard-user manifest.

| Boundary | Design |
|---|---|
| Capture | Foreground game client pixels copied through the existing Win32 and GDI path. Selected dialogue and optional speaker regions enter the bounded Tesseract OCR adapter. |
| Profile and routing | Strict, size-bounded JSON with version 1 migration. A character mapping names a fixed local voice preset, optional rate and volume, and aliases. Legacy IDs remain data. |
| Native synthesis | A verified Sherpa C API library and CPU ONNX Runtime. The model, voice bank and phonemizer data must match an embedded asset map. ORT DisableTelemetryEvents is called before creating a model session. |
| Playback | WinMM receives in-memory PCM segments off the UI thread. Microsoft English SAPI can be used on a reported failure and uses the installed local voice inventory. There is no OneCore projection dependency. |
| Acquisition | The build script can optionally acquire from pinned vendor sources and creates a hash manifest. Running the app acquires no assets and starts no installers. |

The published source represents the reduced gamevoice-local directory. Original LunaTranslator files and workflow definitions remain outside its build graph.

Static review covers the GameVoice call paths and package inventory. The vendor DLLs contain other features and helper imports outside the configured Kokoro inference calls. See [SECURITY_VERIFICATION.md](SECURITY_VERIFICATION.md) for Windows acceptance requirements.
