# GameVoice Local v0.2.0 build status

| Stage | Result |
|---|---|
| Starting point | Verified GameVoice commit 9fa9d402f0f4b33317431ec105c72a7cba4741e8. Application and dependencies live inside gamevoice-local. |
| Managed build | .NET SDK 10.0.404 built the Core, Neural and Desktop projects. Windows x64 publish succeeded in both modes with locked local-feed restore. |
| Managed publish inventory | 276 files self-contained and 10 framework-dependent, before adding the native OCR and neural libraries, model, licenses and documentation. Neither mode contains Microsoft.Windows.SDK.NET.dll, WinRT.Runtime.dll or an ASP.NET server runtime. |
| OCR bridge | The unchanged Phase 3 source and previously verified native Windows output were reused for the Linux-hosted package proof. Its SHA256 is 88428a1d7b21bf48370ea5e76a59eb7c6f7833d51b863dca53e39ee18ebec97a. The Windows build script rebuilds it from verified source. |
| Executable | GameVoice.Local.exe. SHA256 a16d9f723e2ac57679a86515762d25f2fe3eb75161cb3688591be56e6f480a4a in both Windows cross-publish modes. |
| Portable packaging | A full private Windows x64 ZIP was assembled from the verified cross-publish output, native libraries and selected assets. The companion framework-dependent folder excludes coreclr.dll and Microsoft.DiaSymReader.Native.amd64.dll. The build command packages autonomously on Windows. |
| Runtime test | Actual Kokoro inference and core tests passed on Linux. Windows execution and live acceptance remain pending. The PowerShell script passed the parser on Linux. |
| Publish decision | Source, reports and synthetic audio qualify for publication. Compiled Windows output and model data are held locally pending complete redistribution evidence. |

[Build Guide](BUILD_GUIDE.md) · [Third-party licensing](THIRD_PARTY_NOTICES.md)
