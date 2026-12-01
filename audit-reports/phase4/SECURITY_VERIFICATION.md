# Phase 4 security verification

| Check | Evidence and scope |
|---|---|
| Model asset integrity | FP32 and INT8 archive and ONNX SHA256 verified. Shared voice data, token data and phonemizer files checked against the two archives. The tests reject modified model data before native inference and reject an altered token file. |
| Native graph | Exact x64 C API and ONNX Runtime DLLs in the app runtime folder. The resolver binds fixed paths and trusts only pinned files. ONNX uses approved CPU operators, with no external data or custom operator registration. |
| Platform isolation | Cross-publish checked for absence of Microsoft.Windows.SDK.NET.dll, WinRT.Runtime.dll and ASP.NET server components. WinMM uses the system DLL for PCM output, and the manifest remains asInvoker with UIAccess false. |
| Prohibited application behavior | The added code paths contain no game hooks, injection, external process memory access, autorun, HTTP requests, servers, telemetry clients, downloads, updates, elevation requests or Defender configuration. External acquisition is in the operator-invoked build script. |
| Native vendor limits | ONNX Runtime contains ETW implementation. GameVoice explicitly calls DisableTelemetryEvents on the ORT environment before a session. The broader Sherpa binary also has a CreateProcessW import. The application binds only version, offline TTS and destruction APIs, and no process launch appears on that reviewed path. Live Windows tracing is pending. |
| User data | App settings remain per user. Synthetic audio files come from fixed QA prompts. User dialogue, captures and audio are handled in memory. |
| Authentication | Locked local-feed restore checked Microsoft NuGet author signatures. Revocation lookup remained unavailable from Linux and was logged by NuGet. |

## Windows acceptance

1. Start the extracted app as a standard Windows user with ordinary security settings. Check that the output folder contains the locked model and native DLLs.
2. Disconnect networking, preview an American and a British Kokoro voice, and confirm that Diagnostics names Kokoro. Exercise per-character settings and hold the app open across multiple utterances.
3. Use a windowed game. Verify capture pauses on focus loss, rapid scene changes do not play queued obsolete text, and manual correction stores the mapped voice. Try instant interruption and slow-speed playback.
4. Use a sacrificial copy whose embedded-model file is damaged. Confirm an explicit failure message and the SAPI fallback on an available local Windows voice. Compare a separately pre-existing v1 profile before and after migration.
5. Trace process, disk, registry and network activity during model initialization, inference, cancellation and SAPI fallback. Verify the ORT telemetry settings and distinguish OS activity from GameVoice.
