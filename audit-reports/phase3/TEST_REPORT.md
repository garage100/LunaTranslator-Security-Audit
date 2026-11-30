# Phase 3 test report

Tested on Linux x64 with .NET SDK 10.0.404, LLVM-MinGW 20261117, CMake 4.5.1 and Ninja 1.13.2. The Windows target was compiled and published from Linux. Windows GUI and Windows API execution require a Windows test host.

## Automated core tests

All seven passed in release mode, with locked restore and a local package feed.

| Case | Result and evidence |
|---|---|
| Image-change gating | Passed. Synthetic BGRA frames exercise bounds, near-identical sampling and periodic OCR. |
| Progressive OCR | Passed. The mock recognizer returns growing fragments, then a stable line and a case variant. Only the stable line emits. |
| Speaker and aliases | Passed. Alias and punctuation normalization, correction of an existing mapping, collision rejection and unknown fallback. |
| Pause and repeat | Passed. Pause preserves the duplicate guard. A sustained blank allows a legitimate repeat. |
| Profile save and reload | Passed. Normalized rectangle, voice alias, settings replacement and temporary-file cleanup. |
| Invalid profile | Passed. Invalid geometry and rate, duplicate names and JSON keys, unknown fields and schemas, and oversized input were rejected. |
| Speech queue | Passed. The fake speaker exercised queue capacity, overflow rejection, interrupt, cancellation, disposal and rejection after disposal. |

The executable test harness is in Tests/Program.cs. It writes synthetic profiles to temporary directories.

## Real OCR checks on Linux

The official English model passed an independent SHA256 and traineddata directory inspection. The checked model contained only seven LSTM and dictionary/version sections. The installed Linux Tesseract 5.5.0 recognized synthetic dialogue, a progressive fragment, a speaker name and a blank sample as expected. A second check compiled Native/Bridge.cpp against the installed Linux engine and passed all four images through the C ABI, with incorrect model size and frame dimensions also rejected. This tested the bridge behavior against a Linux engine and the selected data. The Windows bridge uses Tesseract 5.5.5 built from source.

| Grayscale sample | Expected and observed |
|---|---|
| Dialogue | We should go to the gate. |
| Progressive fragment | We should go |
| Visible speaker | Captain: |
| Blank frame | Empty result |

## Build verification

- Two native Windows x64 cross-builds produced the same native DLL SHA256. The DLL exported exactly the three bridge functions and imported Windows runtime libraries without Winsock, HTTP or remote-process modification APIs.
- Two clean managed restores and publishes produced byte-identical hashes for all 278 compared files, including the native DLL and locked English model.
- PowerShell 7.7.0 parsed scripts/Build.ps1 successfully on Linux. This was a syntax check.
- Six Microsoft NuGet packages passed signature verification with revocation warnings. Trusted author pins and package hashes were enforced for local-feed restore.
- A publication screening pass sampled no runtime data. It inspected the actual source and report payloads and the two ZIP contents.

## Pending Windows checks

Windows tests still include capture geometry, occlusion and DPI, player focus transitions, Windows native OCR loading, speech device playback, OneCore and SAPI interoperability, hotkey conflicts, end-to-end typewriter text behavior, standard-user launch, native-host execution of the build script, and process-level Windows network/file/registry tracing. [Acceptance procedures](SECURITY_VERIFICATION.md)
