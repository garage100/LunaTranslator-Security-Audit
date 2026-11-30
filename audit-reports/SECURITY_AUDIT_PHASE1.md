# LunaTranslator 12.1.4.3 security audit

**Phase 1 · Static source and supply-chain review · 30 November 2026**

## Executive assessment

The local checkout matches official tag **v12.1.4.3**, commit **d6ec6a8a28d87c7a381ea86cb3de555fbbc48d96**, tree **89ca2791caf0300e4268a955010e1a51764d57c8**. All **1,493** tracked paths match their Git blob bytes. The modern Windows x64 ZIP has GitHub asset ID **803892260**, size **66,864,162 bytes**, and a published SHA-256 of **1544b7a8d5fe78e208e67604b01d7f0345215909de9dfbe945cb93510bf44ef6**. The ZIP and the Defender-quarantined object remained outside the source review. [Release](https://github.com/HIllya51/LunaTranslator/releases/tag/v12.1.4.3) · [Release API](https://api.github.com/repos/HIllya51/LunaTranslator/releases/tags/v12.1.4.3) · [Tag API](https://api.github.com/repos/HIllya51/LunaTranslator/git/ref/tags/v12.1.4.3) · [Commit](https://github.com/HIllya51/LunaTranslator/commit/d6ec6a8a28d87c7a381ea86cb3de555fbbc48d96)

**The Defender verdict remains unresolved.** The reviewed source contains cross-process code loading, an explicit Defender exclusion feature and an x86-only game process signature bypass attempt. It also contains supply-chain paths that admit code from outside Git. The evidence does not attribute the detection to a specific file, establish Cloxer in the release, or support clearing the alert. Microsoft's public entry corroborates the threat name and ID and provides no technical details for hash or family attribution. [Microsoft Security Intelligence](https://www.microsoft.com/en-us/wdsi/threats/malware-encyclopedia-description?Name=Trojan%3AWin32%2FCloxer&threatId=2147726362)

An offline OCR/TTS edition is feasible with a smaller build and entry point. Existing components support screen capture, character OCR, changed-text detection, configured speaker rules and offline speech. Automatic identification of speakers from arbitrary artwork still requires new logic and verification. See [OCR_TTS_ISOLATION_PLAN.md](OCR_TTS_ISOLATION_PLAN.md).

## Scope and provenance

- Git transport and GitHub's Git ref API resolved the tag directly to the same commit. The local checkout lacked a local tag ref. Local HEAD, commit subject, tree and version file agreed with the upstream metadata. The local and remote tree entries matched for path, mode, object type and blob ID on all 1,493 paths. GitHub reports the commit as unsigned and the lightweight tag points directly to the commit. [Remote ref](https://api.github.com/repos/HIllya51/LunaTranslator/git/ref/tags/v12.1.4.3) · [Commit verification](https://api.github.com/repos/HIllya51/LunaTranslator/git/commits/d6ec6a8a28d87c7a381ea86cb3de555fbbc48d96) · [Recursive tree](https://api.github.com/repos/HIllya51/LunaTranslator/git/trees/89ca2791caf0300e4268a955010e1a51764d57c8?recursive=1)
- The local checkout at /workspace/LunaTranslator-Security-Audit passed Git object validation and had an empty status before and after review. src/version.txt:1 contains 12.1.4.3. The recursive tree contained zero submodule gitlinks and .gitmodules was empty. CMake declares separate remote Git fetches.
- GitHub run **46125497253** completed successfully and reports the same head SHA. Jobs included the modern x64 build, signing, repack and release. These records establish CI job status. Cryptographic verification and provenance of individual published files remain open. [Release run](https://github.com/HIllya51/LunaTranslator/actions/runs/46125497253) · [Jobs](https://api.github.com/repos/HIllya51/LunaTranslator/actions/runs/46125497253/jobs?per_page=100) · [Artifact metadata](https://api.github.com/repos/HIllya51/LunaTranslator/actions/runs/46125497253/artifacts?per_page=100)
- Phase 1 used Git object reads, deterministic audit scripts, source inspection and public metadata. It involved zero repository code execution, builds, project dependency installations, model inference, security setting changes, source edits, file uploads or GitHub writes.

## File and inventory coverage

| Review tier | Paths | Evidence and remaining depth |
|---|---:|---|
| Automated plus targeted human analysis | 72 | Cross-referenced source ranges and activation in the file CSV. Other portions of larger files may have automated coverage only. |
| Automated content review | 1,407 | Python AST of definitions, imports and call sites. Native lexical structure, includes and function candidates. JSON/XML parsing, script/configuration structure, resource and endpoint analysis. Native preprocessing and whole-program control flow remain open. |
| Empty file verified | 9 | Zero-byte Git blobs matched. |
| Binary structure only | 5 | Tracked SHA-256 and header metadata for four raster images and one TTF. Pixel and glyph semantics and decoder behavior remain open. |
| **Total** | **1,493** | Every tracked blob hashed and matched to the checkout. |

The content pass went beyond keyword matching. The scanner reported zero Python AST, JSON or XML parse gaps. Native analysis was lexical across the tree and semantic at the cited ranges. Every file without targeted human coverage is identified in [FILE_AUDIT_COVERAGE.csv](FILE_AUDIT_COVERAGE.csv). Full semantic review of all game-engine adapters, third-party adaptations, emulator signatures, generated data and web content remains incomplete.

The [dependency inventory](DEPENDENCY_INVENTORY.csv) covers declarations, toolchains, package locks, archives and binary references. A candidate filename reference alone does not establish a shipped dependency or execution. The [model inventory](MODEL_INVENTORY.csv) records all **81 GGUF catalog entries** across 13 repositories alongside OCR, speech and TTS families. The [endpoint inventory](NETWORK_ENDPOINTS.csv) combines traced routes with source URL observations. User configuration, server catalogs and redirects can introduce additional destinations.

## Significant findings

Severity describes potential impact under the stated activation conditions. Confidence describes the support in source or metadata. Runtime and payload attribution remain open.

| ID | Severity | Confidence | Finding |
|---|---|---|---|
| F01 | High | High | Hook mode loads code into another process and can request elevation. |
| F02 | High | High | The hook status message exposes a user-activated Defender folder exclusion. |
| F03 | High | High | The x86 injector attempts to suppress trust checks in a matching game process. |
| F04 | High | High | The update server controls the download URL and expected digest. |
| F05 | High | High | Official CI consumes mutable executable inputs and executes a downloaded installer before signing. |
| F06 | High | High | Launcher integrity checks cover selected files and allow continuation after some mismatches. |
| F07 | High | High | The optional HTTP/WebSocket server binds all IPv4 interfaces and dispatches app data and actions without inbound authentication. |
| F08 | High | High | Optional native and model downloads admit external code and parser inputs without mandatory independently established digests. |
| F09 | Medium | High | Startup registers a lasting per-user URI handler, which can import and enable a provider configuration. |
| F10 | Medium | High | Game content and configured credentials can be saved or sent to selected services. Some branches use cleartext. |
| F11 | Medium | High | User-selected scripts, web content and helpers cross local code boundaries. |
| F12 | Medium | High | Hook and helper IPC include broadly accessible mappings and pipes designed for cross-integrity communication. |

### F01 · DLL injection, target process manipulation and UAC

The stock configuration enables texthook input and selects the local OCR backend with OCR input disabled. Startup instantiates the selected source. Hook mode attaches through manual process selection or to a previously registered game recognized in the foreground. The automatic monitor skips its own process, an Explorer path and unregistered games in ordinary automatic activation. Per-game settings lead to the immediate or delayed injection flow, which connects host IPC and selects PIDs where the host reports injection is needed.

The Python path checks process accessibility and invokes the architecture-matched helper. If the normal attempt fails, it requests elevated execution using the Windows consent mechanism. The native helper writes target process memory and loads a game-hook DLL in that process. The separate native LunaHook host has another injector. The source supports text-hooking as the intended purpose and confirms actual code injection. The traced paths did not establish silent UAC bypass.

**Evidence** · src/LunaTranslator/defaultconfig/config.json:1317-1351 · src/LunaTranslator/LunaTranslator.py:1239-1286,1805-1814 · src/LunaTranslator/textio/textsource/texthook.py:343-392,402-449,465-522 · src/LunaTranslator/LunaSubProcess.py:409-425 · src/NativeImpl/LunaSubprocess/LunaSubprocess.cpp:60-87 · src/NativeImpl/LunaSubprocess/dllinject.cpp:130-163 · src/NativeImpl/LunaHook/LunaHost/injector.cpp:13-97 · src/NativeImpl/exec/CMakeLists.txt:25-41.

### F02 · Defender exclusion exposed in the UI

When hook attachment determines injection is needed, the status text includes a clickable Defender exclusion action. The renderer encodes the link in word-segment metadata and the click callback forwards it to the central link handler. The handler requests elevated PowerShell with a hidden console to exclude the current app working directory. The normal interactive path requires clicking the action and satisfying UAC, group policy and endpoint controls. Startup alone does not invoke it in the traced path. Successful application would change a machine-level security control. Tagged English documentation separately suggests weakening protection during troubleshooting.

**Evidence** · src/LunaTranslator/textio/textsource/texthook.py:465-486 · src/LunaTranslator/gui/translatorUI.py:929,1107-1143 · src/LunaTranslator/LunaTranslator.py:1497-1507,1513-1520 · docs/en/README.md:59-86.

### F03 · x86 signature-verification tampering

The x86 injector checks for a Wolf-related module beside or loaded by the target. If it finds a match, it locates the target's trust routine and attempts to change its return behavior to indicate success. The caller is the normal injection helper. Activation requires target process access, matching game conditions and finding the trust routine. The code does not validate success of this write.

The outer preprocessor guard excludes this implementation from the native x64 helper. The x64 workflow constructs and stages an x86 helper and x86 hook code, so the x64 application can reach the x86 path when attaching to a 32-bit game. The flagged package bytes and exact shipped helpers remain unverified.

**Evidence** · src/NativeImpl/LunaSubprocess/dllinject.cpp:1,89-128,130-156 · src/LunaTranslator/textio/textsource/texthook.py:442,484-499 · src/scripts/build_lunatranslator.py:350-377,409-419.

### F04 · Update trust and installation replacement

Startup starts the version worker, which probes docs hosts and requests current metadata for the release target. The version request precedes the autoupdate gate. A packaged launcher with an older version and enabled autoupdate can download the server-selected ZIP. The downloader compares the supplied SHA-256 and accepts an empty digest. The same service supplies both URL and digest. No separately signed metadata or archive signer verification was found on the installation path.

After download, the worker extracts the ZIP and stages a directory containing the expected launcher name. On ordinary close the app copies a local helper to the update cache and starts it. The helper waits for the app, replaces files, attempts rollback on error and can relaunch. Its OpenVINO compatibility path can retain old provider DLLs. The locked-process branch returns before the visible termination block because this tag hardcodes a negative confirmation. A compromised update metadata source can influence the payload installed, subject to endpoint and launcher controls.

**Evidence** · src/LunaTranslator/LunaTranslator.py:1812-1815 · src/LunaTranslator/myutils/updater.py:17-89,95-124,127-198,201-235 · src/LunaTranslator/gui/setting/about.py:116-130,469-474 · src/LunaTranslator/gui/translatorUI.py:1732-1755 · src/NativeImpl/LunaSubprocess/update.cpp:48-64,65-171.

### F05 · Build-time execution and provenance gaps

The modern merge stage downloads prebuilt archives and runs the Locale Emulator installer to produce its common DLL before collecting selected files. The script establishes no expected digest before execution. The build consumes moving Git branches, prebuilt static libraries, mutable release assets and unpinned pip packages. If archived libcurl extraction yields no matching DLL, packaging can recover it from the project's latest release. The actual fallback result is unresolved. Other external inputs include the launcher icon, Qt style plugin, Magpie, package licenses and rolling llama.cpp metadata. A later job signs selected binaries. See [BUILD_ANALYSIS.md](BUILD_ANALYSIS.md).

**Evidence** · .github/workflows/buildluna.yml:12-73 · .github/workflows/release.yml:13-74,86-102 · src/scripts/build_lunatranslator.py:42-75,120-215,321-332,378-424 · src/scripts/collectall.py:57-95,138-164 · src/scripts/getllamacppinfo.py:18-64 · src/NativeImpl/NativeUtils/CMakeLists.txt:8-26 · src/NativeImpl/CVUtils/CMakeLists.txt:11-37.

### F06 · Launcher integrity coverage and override

Before loading the packaged interpreter, the launcher checks generated Python digests and a small list of first-party PE files expected to share its signing key. If it extracts no signer public key from itself, it skips the PE-key matching loop. The trust routine uses hash-only policy with revocation disabled. Failed self-verification when a key is present and most missing Python modules cause an error. Other mismatches can be acknowledged in a warning dialog, after which the launcher continues. The lists generally omit third-party DLLs and tools, Qt plugins, the Python runtime, models and non-Python resources. Actual signatures, signer certificate, timestamp and chain remain unverified.

**Evidence** · src/scripts/build_lunatranslator.py:80-93,425-445 · src/scripts/createsigexe.py:10-49 · src/NativeImpl/exec/PyStand.cpp:59-74,107-153,435-469,495-600 · src/LunaTranslator/myutils/config.py:645-700.

### F07 · Optional network service and data

Startup and the settings UI invoke the listener initializer, which starts only when the network service option is enabled. The framework binds all IPv4 interfaces, defaults to port 2333, matches paths and applies a disabled-path list. The examined dispatch contains no client authentication. HTTP responses allow any CORS origin. Endpoints handle submitted text, OCR images, translation, dictionary lookup, synthesis and WebSocket output of original or translated text. Internal WebView interactions share the listener. Enabled cloud features can initiate upstream requests from service actions. Exposure depends on host firewall and network reachability. The review did not establish a general remote shell route.

A separate V8 hook uses registered loopback HTTP.SYS endpoints. Its all-address socket is part of port probing. The optional llama.cpp launcher uses a configurable host with loopback fallback and requires an executable and model plus an explicit launch or configured auto-launch.

**Evidence** · src/LunaTranslator/LunaTranslator.py:336-357,1813 · src/LunaTranslator/gui/setting/textinput.py:529-585 · src/LunaTranslator/network/server/tcpservice.py:37-82,390-436 · src/LunaTranslator/network/server/servicecollection.py:28-402 · src/NativeImpl/LunaHook/LunaHook/engines/v8/httpserver.cpp:266-307,367-486,493-560 · src/LunaTranslator/gui/setting/translate.py:1223-1239,1258-1299.

### F08 · Optional model and executable loading

The default OCR pack enters during CI. Opening the local model dialog fetches a catalog. Selecting an optional pack downloads a ZIP and names its cache after a calculated MD5. That identifier is not compared with an independently expected digest. The loader searches shipped and cached directories for detector, recognizer and dictionary files. Native ONNX Runtime receives file paths. Graph ops, external initializer locations, custom domains and model provenance remain open until member metadata is available.

The Snipping Tool adapter can acquire a Store package via a third-party resolver or Luna mirror and extract a model and DLLs loaded by the x64 helper. The extraction path does not independently verify the publisher of the extracted binary files. The llama.cpp helper has optional digest checking for executable ZIPs. Its GGUF downloader does not pass the catalog SHA-256 into that check. A configured application can later load the model via a launched server and can inherit older libraries when assembling its cache. The examined pickle call sites serialize local data for comparisons. The traced application paths did not identify active untrusted pickle or Torch deserialization.

**Evidence** · src/scripts/build_lunatranslator.py:199-215 · src/LunaTranslator/ocrengines/local.py:41-101,130-209,304-423 · src/NativeImpl/CVUtils/ortwrapper.cpp:114-169 · src/LunaTranslator/ocrengines/SnippingTool.py:41-174,264-281 · src/NativeImpl/LunaSubprocess/SnippingTool.cpp:33-55 · src/LunaTranslator/gui/setting/translate.py:1008-1155,1258-1299,1405-1469 · src/LunaTranslator/gui/usefulwidget.py:2967-2980.

### F09 · Registry-backed launch and configuration

Main UI startup writes a per-user Windows URL protocol registration pointing to the current executable. It survives process exit and supports activation from Windows or a browser. On a qualifying application launch the protocol import parses supplied JSON or query options, creates an LLM provider and enables it. It requires a URL and key and blocks imports when a same-configuration instance is already running. A subsequent provider use can send content to the configured external destination. The app separately reads keys for installed applications and settings and can create a game shortcut when explicitly requested. The targeted review did not establish Run/RunOnce, scheduled task or service-based autostart.

**Evidence** · src/LunaTranslator/LunaTranslator.py:1812 · src/LunaTranslator/NativeUtils.py:1531-1532 · src/NativeImpl/NativeUtils/hwnd.cpp:606-619 · src/LunaTranslator/main.py:146-206,209-228 · src/LunaTranslator/myutils/regedit.py:1-40 · src/LunaTranslator/gui/gamemanager/common.py:190-199.

### F10 · Personal and credential data

Local capture reads pixels from the selected region or window. Cloud OCR can transmit those images to a selected provider. Configured translators and TTS can receive dialogue, prompt context and credentials. Metadata adapters can send game identifiers and their own configured credentials. Ordinary JSON saves can persist supplied keys and API settings. Hook and other text sources maintain local game history and SQLite records. Clipboard, registered hotkeys and optional audio acquisition serve their corresponding features. TTS auto-forward can foreground a game and synthesize an Enter key event if enabled. Startup version and docs probes expose connection metadata and the update query identifies the target architecture. General OS credential or browser-password harvesting was not established.

Baidu and Xunfei OCR contain HTTP branches. The custom HTTP client defaults to verification and includes an explicit opt-out. A libcurl XP branch disables peer/host verification. Verify engine selection and the resolved traffic destination before attributing actual data flow.

**Evidence** · src/LunaTranslator/textio/textsource/ocrtext.py:23-112,175-228,466-544 · src/LunaTranslator/textio/textsource/textsourcebase.py:70-91,134-156 · src/LunaTranslator/myutils/config.py:520-573 · src/LunaTranslator/metadata/bangumi.py:36-53,109-123,163-175,214-215 · src/LunaTranslator/LunaTranslator.py:360-372 · src/LunaTranslator/ocrengines/baiduocr_X.py:45-96 · src/LunaTranslator/ocrengines/xunfei.py:165-194 · src/LunaTranslator/requests.py:396-475 · src/LunaTranslator/network/client/libcurl/libcurl.py:396-405.

### F11 · Local executables, custom code and embedded code

The packaged launcher executes its packaged Python entry script. Startup supports a configurable user import directory. Custom engines and enabled preprocessing/TTS rules can load local Python modules. Browser and UI adapters render HTML and run JavaScript. Hook resources include JavaScript, Python, C# and engine/font tables activated by compatible hooks. Reviewed Base64 uses include network encoding, protocol import, handshakes and update dialog text. Embedded machine-code strings in hook paths serve real process modification. No reviewed encoding establishes a concealed Cloxer payload.

The subprocess dispatcher can start configured local applications and shell actions. The OpenCode adapter sends prompts and credentials to its configured service. Server-side execution capabilities depend on that service, its provider and its configuration.

**Evidence** · src/NativeImpl/exec/PyStand.cpp:236-311 · src/LunaTranslator/main.py:268-289 · src/LunaTranslator/LunaTranslator.py:1096-1108,1199-1214 · src/LunaTranslator/myutils/utils.py:703-723,858-881 · src/LunaTranslator/htmlcode/uiwebview/mainui.html:1123 · src/LunaTranslator/htmlcode/uiwebview/transhist.html:169 · src/NativeImpl/LunaHook/LunaHook/resource/resource.rc · src/LunaTranslator/translator/_opencode.py:16-59,139-229 · src/NativeImpl/LunaSubprocess/LunaSubprocess.cpp:90-116.

### F12 · IPC trust and process introspection

Hook host code creates per-process named pipes and mapped state during attachment. Shared security attributes deliberately permit cross-integrity IPC with an unrestricted DACL. Some helper and hook mappings use executable page protection. Update FileLocksmith uses process inspection to identify occupied files. Hook diagnostics can enumerate selected game process modules. Access by unrelated processes and effects across a privilege boundary require a dedicated protocol and binary review.

**Evidence** · src/NativeImpl/LunaHook/include/types.h:22-27 · src/NativeImpl/LunaHook/LunaHost/host.cpp:343-425 · src/NativeImpl/LunaHook/LunaHook/main.cc:245 · src/NativeImpl/LunaSubprocess/pipehost.hpp:7-38 · src/NativeImpl/LunaSubprocess/LunaSubprocess.cpp:25-57 · src/NativeImpl/LunaSubprocess/update.cpp:97-124.

## What remains uninspected

- The Defender quarantine object, detection record, resource path, engine and security-intelligence versions, hashes and signatures. An alert can identify a member inside the release ZIP or a different payload.
- The x64 ZIP and all its PE files, Python extensions, scripts, Qt plugins, locale helpers, Magpie binaries, runtime libraries, data archives and nested packages. Individual vendor artifacts were indexed by package names and references in the dependency and model inventories. The x64 pre-signing and signed CI artifact IDs were recorded by API. Their bytes are uncollected.
- Full CI logs. The job-log download redirects to a storage host blocked in this audit environment. Actual runner patches, fetched branch SHAs, fallback outcome, generated launcher tables and llama.cpp catalog remain unresolved.
- External build inputs and commercial, downloaded or installed models, registries and catalogs. The OCR catalog could not be reached over audit egress or web fetch. Inventory rows identify declaration evidence and what must be corroborated. The actual members and executable/model data require artifact review.
- Complete native manual control-flow review across all game engines, upstream advisory applicability, verified provenance for all fetched dependencies, signing and a source-to-binary comparison. Four raster assets and one TTF have header/hash coverage only. The coverage CSV identifies exact paths and all automated-only files.

**Phase 1 disposition** · Source provenance verified. Significant first-party behaviors and CI risks confirmed from the tagged tree. The binary verdict and Defender attribution remain unresolved. Phase 2 did not start.
