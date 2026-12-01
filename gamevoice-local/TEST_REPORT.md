# GameVoice Local v0.2.0 tests

## Linux

- **10/10 core tests passed.** All seven original coverage areas passed with the v2 schema, along with tests for superseded queued dialogue, v1 migration and per-character controls, and explicit fallback without fallback on cancellation.
- **28/28 English voices produced audio with each precision.** This was actual Kokoro inference through the application C# binding, Sherpa-ONNX 1.13.8 and CPU ORT 1.28.2. Each precision has nine generated cases and a tenth clip assembled from three of those voices.
- Checks cover mono 24 kHz PCM, finite and non-silent samples, bounded duration, speed-dependent duration, cancelled synthesis and successful subsequent synthesis. Corrupted weight and token files were rejected before native inference.
- Original prompts include questions, exclamations, a short alert, longer narration, a new-scene line and multi-character dialogue. Tests cover cancellation of obsolete speech and independent generation after cancellation. The clips represent audio output from the synthesis path. They do not record Windows playback.
- An offline PocketSphinx spot-check recovered the short alert and most words in two American English clips. It made substantial transcription errors on the British clips. This accent-sensitive check cannot establish human intelligibility or superiority of either precision. Both precision variants are available as WAV samples for listening.

## Windows target

The managed app published successfully for Windows x64 in self-contained and framework-dependent configurations from Linux. The existing native OCR bridge source is unchanged and the matching previously verified Windows binary was used for local verification. Both Windows artifacts were statically screened. The PowerShell 7.7.0 parser accepted the updated build script.

Windows launch, foreground game capture, GUI controls, WinMM playback, actual SAPI fallback playback, Defender/SmartScreen and OS process/network telemetry were not exercised. See [SECURITY_VERIFICATION.md](SECURITY_VERIFICATION.md) for targeted acceptance checks.

[Performance results](PERFORMANCE_BENCHMARK.md) · [Model checks](MODEL_SECURITY_REPORT.md) · [Build status](BUILD_STATUS.md)
