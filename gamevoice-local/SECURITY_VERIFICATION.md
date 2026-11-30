# Phase 3 security verification

## Evidence from the reduced build

| Security property | Evidence and result | Confidence |
|---|---|---|
| Separate build graph | Desktop/Desktop.csproj declares the Core project, WinForms and the pinned System.Speech reference plus its framework pack inputs. The self-contained dependency file had no ASP.NET Core server framework. Native/CMakeLists.txt builds only GameVoice.Ocr from locked Tesseract, Leptonica and compiler runtime components. | High for inspected graph |
| Capture without process modification | Desktop/WindowCapture.cs lines 19–113 enumerates windows and copies foreground client pixels. Lines 134–145 declare the Win32 IDs, geometry, visibility and hotkey functions. Core has no P/Invoke. The native Windows OCR PE imports showed no remote-process manipulation APIs. | High for app source and native imports |
| No administrator request | Desktop/app.manifest sets asInvoker and uiAccess=false. Desktop/Program.cs writes the per-user settings directory and opens its lock. Actual standard-user execution is pending. | High for manifest |
| No update, cloud or listener functionality | Desktop/MainForm.cs starts capture through an explicit GUI action. Desktop/WindowsEngines.cs supplies plain text to the installed voice APIs. Native/CMakeLists.txt disables network-capable dependencies and removes Winsock linkage. The native DLL import table passed the network check. | High for the app paths reviewed, pending live trace |
| No downloaded executable at runtime | Build.ps1 has an explicit acquisition phase, checks every input hash and keeps the build toolchain outside the published application. Running GameVoice calls only its built OCR DLL and the Windows speech APIs. The build script is not in the runtime entry path. | High |
| Model restrictions | Desktop/TesseractOcr.cs lines 15–26 checks fixed path, length and SHA256 before calling Native/Bridge.cpp. C API initialization loads LSTM-only data from memory and accepts no parameters or configuration files from profiles. The checked model had no config or external tensor sections. | High for the pinned model and read path |
| Local data and bounded resources | Core/Profiles.cs validates JSON, count, geometry and value limits, and saves by replacement. Core/Recognition.cs and Core/SpeechQueue.cs bound image processing, text size and pending queue. Dialogue and image content are held in memory. | High for app-level bounds |
| No persistence or security bypass | The reduced source has no autorun, service install, protocol registration, anti-malware exclusion, executable signing bypass, locale emulator, Magpie, general key hook, clipboard reader or microphone reader. The optional hotkey path is Desktop/MainForm.cs lines 580–599. | High for reviewed source |
| Provenance | Input downloads are from named upstream Microsoft, GitHub and NuGet sources, and the packages, model and sources are hash-pinned. NuGet requires signed Microsoft author certificates in NuGet.Config. Revocation endpoints could not be reached from the test environment. | High for identities and hashes, partial for revocation |

No model parser audit can prove the absence of all vulnerabilities. The reviewed application interface limits the native engine to a specific model and bounded pixels. Generic Windows and .NET runtime code can expose additional functionality to other callers.

## Windows security acceptance

Run the following on a patched Windows x64 system with a standard account, using a trusted build and an offline mock dialogue window.

| Test | Procedure and evidence to record |
|---|---|
| Standard user and unsigned build handling | Compare SHA256SUMS.txt and PE architecture. Launch normally under a standard account with security mechanisms enabled. Record the token elevation type, publisher information and any launch or policy error. |
| Offline start and inference | Preinstall an English Windows voice. Disconnect networking, open the mock game and check local OCR. See that stable dialogue is voiced and record timing and text. Reconnect for a PID-scoped network trace and verify that GameVoice has no listeners or outbound sessions during the workflow. |
| Capture isolation | Set dialogue and speaker boxes. Move another window in front, minimize the game and resume. Record pause, cleared diagnostics and dropped/stopped speech. Repeat with multi-monitor DPI and protected or exclusive content and observe known capture limitations. |
| Screenshot and accessibility | Select each box with a drag on a screenshot. Check resize, DPI and scaling against the intended game rectangles. Test keyboard tab navigation and resolution changes. |
| Speaker and repeat behavior | Display test text in stages, hold the completed line, show a blank long enough to reset, and repeat. Change the visible name from known to unknown. Check one stable emission per display, alias routing, fallback and duplicate handling. |
| Voice preview and fallback | Preview configured Male, Female and Narrator voices while offline. Switch to a Microsoft SAPI voice, test an unavailable or failed OneCore voice with a permitted host configuration, and record playback or diagnostic status. Test two rates and volume settings. |
| Hotkeys and queue | Enable fixed hotkeys and use each while the mock game is foreground. Confirm persistence of detected speaker roles. Switch focus, press the same shortcuts, and confirm they do not correct lines. Test conflicts, stop, FIFO backlog and interrupt. |
| Payload and profile tampering | In a disposable copy, modify one byte in the model, then run the OCR check and capture error. Separately put unknown JSON fields in a test profile and verify that the original file is preserved. |
| Local data and process behavior | Trace file, registry, IPC and child-process activity. Validate settings writes are per-user, picture/dialogue files are absent, and no updater, launcher, persistence, security configuration write or microphone/clipboard monitor is active. Allow for ordinary OS and local audio calls. |
| Rebuild on Windows | Run BUILD_GUIDE.md on the same Windows x64 host twice in independent work roots, record signatures, warnings and artifact hashes, and compare outputs. |

The Windows rows are pending. The evidence above comes from static review, Linux core checks, and Windows PE cross-build inspection.
