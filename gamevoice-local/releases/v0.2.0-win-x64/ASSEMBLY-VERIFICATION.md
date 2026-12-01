# No-compilation Windows package verification

## Verified on Linux

| Check | Result |
|---|---|
| Compiled GameVoice payload | Existing Phase 4 Windows x64 framework-dependent publish artifacts. The GameVoice.Local.exe SHA256 is a16d9f723e2ac57679a86515762d25f2fe3eb75161cb3688591be56e6f480a4a. The apphost code section matched Microsoft's publisher host pack. System.Speech.dll matched its official NuGet member. |
| Full online assembly | PowerShell 7.7 downloaded all five default publisher assets, checked every archive and selected native/model file, and completed assembly. A repeat using the verified cache consumed the final lock and also verified the 862-file payload inventory. |
| Optional INT8 | The same PowerShell setup assembled the INT8 selection from the verified publisher files. The full-precision model was absent in that folder. |
| Corruption and overwrite checks | A same-size change to a compiled payload file raised a SHA256 mismatch and left no install directory. A pre-existing install folder was preserved when setup refused it. |
| Runtime resolution inputs | Both 10.0.15 frameworks and the 64-bit hostfxr are present under the private dotnet directory. GameVoice's launcher selects that directory in its own command environment. There is no SDK or global runtime install step. |
| Unchanged speech content | The Microsoft SAPI bridge, GameVoice native OCR bridge, neural libraries, model, and pronunciation data matched the previously tested Phase 4 files. The 28-voice Linux Kokoro tests therefore exercise the same inference payload. |

Windows 11 x64 launch, Windows PowerShell execution policy, WinMM playback,
SAPI playback, and live capture remain untested in this Linux environment.
Run the Windows acceptance checks in the corresponding-source bundle
after launch. The compiled GameVoice launcher is unsigned.
