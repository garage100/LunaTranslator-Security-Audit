# Phase 3 build status

The source-only GameVoice Local edition targets a standard Windows x64 user session. The app was cross-built and locally published as a self-contained Windows x64 directory from Linux, using the locked assets in DEPENDENCY_LOCK.json. No executable files or model weights are included in the repository delivery.

| Stage | Result |
|---|---|
| Source base | LunaTranslator v12.1.4.3 at d6ec6a8a28d87c7a381ea86cb3de555fbbc48d96. The reduced project uses its own directory. |
| Build tools | Microsoft .NET SDK 10.0.404, LLVM-MinGW 20261117, CMake 4.5.1 and Ninja 1.13.2. Both platform archives, package inputs and the model were checked against fixed hashes. |
| Native target | Tesseract 5.5.5 and Leptonica 1.87.0 compiled into a Windows PE32+ x86-64 OCR DLL. Two builds in separate directories matched. |
| Managed target | Release x64 Windows executable and self-contained .NET 10.0.15 publish completed with locked local-feed restore. Fresh independent outputs matched across 278 compared files, including the model and native OCR DLL. |
| Test status | 7 of 7 managed tests and 4 of 4 synthetic Linux OCR image checks passed. A Linux C ABI smoke test also passed 4 images and input bounds checks. |
| Build-script status | PowerShell 7.7.0 syntax check passed on Linux. Windows-host script execution is pending. |
| Runtime status | Windows GUI, screen capture, hotkeys, local speech and standard-user behavior are pending Windows acceptance. |
| NuGet signature status | Signatures and expected authors were checked. The environment could not retrieve revocation information. |

## Reproducibility evidence

These file hashes are from the two Linux-hosted Windows cross-builds. They are evidence for the pinned inputs and tested build host. Native Windows host hash equality and archive-level ZIP reproducibility remain unverified.

| Artifact | SHA256 |
|---|---|
| GameVoice.Local.exe | 50a3c63cc44b847e6126d9dfdf07eca3a6a96964a8c77a9df4bd2b1c29af2610 |
| GameVoice.Local.dll | 6164b77fcd9c46ebb46fd5528e7761da84d2b383370b42502433c41f2021a79d |
| GameVoice.Ocr.dll | 88428a1d7b21bf48370ea5e76a59eb7c6f7833d51b863dca53e39ee18ebec97a |
| Core.dll | bcebbfcc491cb35943a75006f04d4d0b72467b569841c0e3644419b313b60742 |
| models/eng.traineddata | 7d4322bd2a7749724879683fc3912cb542f19906c83bcc1a52132556427170b2 |
