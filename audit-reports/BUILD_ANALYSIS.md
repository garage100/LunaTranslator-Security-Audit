# Official Windows x64 build analysis

**LunaTranslator v12.1.4.3 · commit d6ec6a8a28d87c7a381ea86cb3de555fbbc48d96**

The release workflow is a Windows CI packaging pipeline with source compilation, prebuilt native inputs, an installer execution step, external signing and ZIP publication. The modern release is the x64, win10 target. The release workflow also builds x64 Win7 and x86 XP variants. The detailed dependency and external asset records are in [DEPENDENCY_INVENTORY.csv](DEPENDENCY_INVENTORY.csv).

## Verified CI evidence

GitHub reports successful workflow run **46125497253** with the tag's commit as its head. The modern x64 build job is **140919067373**, the signing/repack job is **140922332400**, and the release job is **140925296061**. Actual tool output and input digests remain open. The public job-log API redirected to an Azure storage host blocked by environment egress. The logs and CI artifact payloads were not downloaded. [Run](https://github.com/HIllya51/LunaTranslator/actions/runs/46125497253) · [Modern x64 job](https://github.com/HIllya51/LunaTranslator/actions/runs/46125497253/job/140919067373) · [Jobs API](https://api.github.com/repos/HIllya51/LunaTranslator/actions/runs/46125497253/jobs?per_page=100)

| Artifact stage | GitHub ID | Published SHA-256 | Interpretation |
|---|---:|---|---|
| LunaTranslator_x64 | 15255628239 | 8d7d0d319685480edebb300d0f51bee2d6f1fbdf48d0a35469e6d81a2e61908e | Actions artifact before release signing |
| exedlls | 15255822473 | dc70cdc431937223b812e21d1c746521c892640bd618a069fba45265e90fbc | Selected project-native PE files across targets |
| signed_exedlls | 15255809056 | ed6c3d2f0491c5f21db0fbfcba0646fa333dd88b862ad966d5328d4e1f9e72da | SignPath-returned PE set across targets |
| signed | 15256555980 | 4b102e60c063cafd965da8629b3e24e77477df0e83a71580556c97f0e30bae6a | CI wrapper artifact containing final ZIPs |
| LunaTranslator_x64.zip | 803892260 | 1544b7a8d5fe78e208e67604b01d7f0345215909de9dfbe945cb93510bf44ef6 | Published release ZIP |

The Actions artifact digests identify their own containers. GitHub publishes a separate digest for the release ZIP. Neither was independently computed here. [CI artifact metadata](https://api.github.com/repos/HIllya51/LunaTranslator/actions/runs/46125497253/artifacts?per_page=100) · [Release asset metadata](https://api.github.com/repos/HIllya51/LunaTranslator/releases/tags/v12.1.4.3)

## Required tools and pinning

| Tool | Source-declared requirement | Exact resolution limits |
|---|---|---|
| GitHub Windows runner | windows-latest | Rolling image. Runner revision, installed tools and servicing versions require logs or job records. |
| CPython | 3.13.13 x64 in the main build and the toolcache command path for all three matrices | Exact requested CPython. System Python is used by some separately defined Windows jobs and nested script calls. |
| CMake | Project minimum 3.16. The invoked Visual Studio 18 2026 generator requires CMake 4.2 or later. | Workflow leaves the executable version to the image. |
| MSVC/MSBuild | Visual Studio 18 2026 generator, default v145 toolset family, with x64/Win32 and host matching each native architecture | The source does not pin a compiler/linker patch. Confirm actual v145 resolution in the job logs. |
| Windows SDK | NativeImpl requests 10.0.26621.0. LunaHook uses the runner's default SDK selection. | Requested NativeImpl version is source evidence. Exact selected SKU and hook SDK are unresolved. |
| PowerShell, Git, curl, 7-Zip, robocopy, gh | Runner-provided tools and fixed Windows paths in scripts | No exact versions in this tag. |
| pip, Python packages | pip upgraded. tinycss2 and PyQt5 installed without versions. | PyQt5, Qt, SIP, transitive packages and build wheel hashes unresolved. |
| GitHub Actions | checkout v6, setup-python v6, upload-artifact v7, download-artifact v8, SignPath request v2 and softprops release v3 | Major refs, no resolved SHA lock. |
| SignPath | Project release-signing policy and exedlls configuration | Private signing policy, release certificate details and timestamps require separate evidence. |

**Evidence** · .github/workflows/buildluna.yml:12-73 · .github/workflows/release.yml:13-102 · src/scripts/build_lunatranslator.py:218-236,299-315,378-424 · src/NativeImpl/CMakeLists.txt:1 · src/NativeImpl/LunaHook/CMakeLists.txt:1. [CMake generator](https://cmake.org/cmake/help/latest/generator/Visual%20Studio%2018%202026.html)

## Build stages and artifact flow

1. **Checkout and version.** The dispatch workflow invokes buildluna and independently reads src/version.txt via the loadversion stage. The release job uses the computed tag. The actual run head matches the published tag. Evidence · .github/workflows/release.yml:3-11,76-102 and src/scripts/build_lunatranslator.py:340-349.
2. **Compile native application components.** The cpp stage forks x86 and x64 builds. The selected architecture builds core NativeUtils, CVUtils, launcher and helper, while opposite-architecture mode builds a subprocess helper. The modern package ultimately removes the opposite-architecture DLL directory but explicitly stages both subprocess executables. Evidence · src/scripts/build_lunatranslator.py:299-318,350-364,409-419 and src/NativeImpl/CMakeLists.txt:95-108 and src/scripts/collectall.py:49-52,133-137.
3. **Compile hooks and host.** Separate hook passes build x86 and x64 hook DLLs, with host built for the main architecture. The output folder merges architecture-specific hook outputs. The default standalone host GUI option is off. Its presence in source does not make it part of the application package. Evidence · src/scripts/build_lunatranslator.py:275-297,365-377,409-411 and src/NativeImpl/LunaHook/CMakeLists.txt:8-14,37-68.
4. **Assemble the Python runtime.** The stage installs floating PyPI packages, stages a discovered subset of standard-library modules into pylibs.zip, copies interpreter and native extension DLLs, stages Qt plugins and CRT files, and excludes selected files from the copy. Parallel legacy targets include special PE/runtime compatibility changes that do not apply to modern x64. Evidence · src/scripts/build_lunatranslator.py:239-273,378-401 and src/scripts/collectpyruntime.py:65-194,196-226 and src/scripts/collectall.py:98-112.
5. **Download merge inputs.** The merge stage fetches NTLEA, both archived-libcurl staging variants, Locale Emulator, Locale Remulator, Magpie and the default OCR pack. The Locale Emulator installer is run on the Windows build computer to produce LECommonLibrary.dll and is then stopped. The downloaded archive is relied on before validation of a known hash. The default OCR model archive is identified after download by computed MD5 for its folder name. Evidence · src/scripts/build_lunatranslator.py:42-75,120-215,321-332,402-419.
6. **Package resources and generate checks.** The merge stage queries GitHub for the current llama.cpp nightly asset catalog, adds source and runtime resources, downloads the FluentUI3 Qt plugin and package license texts, and generates Python SHA-256 / project PE checks in checksigs.hpp. It rebuilds the launchers and uploads a staging artifact. The Python hash generation traverses the broader LunaTranslator source folder and the PE list is derived from staged selected paths. Evidence · src/scripts/build_lunatranslator.py:421-424 and src/scripts/getllamacppinfo.py:12-64 and src/scripts/collectall.py:57-95,115-164,222-224 and src/scripts/createsigexe.py:10-52 and .github/workflows/buildluna.yml:66-73.
7. **Sign and merge back.** The signing job downloads the three build artifacts. A script collects matching launcher, NativeUtils, CVUtils, LunaHook, LunaHost and subprocess files into a candidate set based on the predefined list and availability. SignPath processes that set. Returned signed files replace corresponding staged files. 7-Zip repacks each directory using Deflate. First-party PE signing does not establish complete coverage of the archive's component inventory. Evidence · .github/workflows/release.yml:13-74 and src/scripts/build_lunatranslator.py:80-93,425-452.
8. **Publish.** The release job uploads the three ZIPs and calls an update-notification URL whose path is a secret reference. The notice service implementation is outside the tag. Evidence · .github/workflows/release.yml:86-102.

The tagged repository also includes separate build and LunaHook workflows and a Pages documentation build. The docs workflow follows main, uses Node 22 and runs npm install. Its lockfile dependencies are in the inventory with documentation scope. The release dispatch does not call that workflow. Evidence · .github/workflows/build.yml · .github/workflows/buildlunahook.yml · .github/workflows/docbuild.yml:3-50.

## External build inputs by activation

| Input | Use, pin and exposure | Evidence |
|---|---|---|
| libcurl | Archive.org snapshots name x64 8.8.0_3 and x86 XP 7.80.0. The fallback pulls current previous-release data when a matching DLL cannot be extracted. There is no expected digest binding in this code. | src/scripts/build_lunatranslator.py:47-75,191-196 |
| NTLEA, Locale Emulator, Locale Remulator | Named release versions 0.46, 2.5.0.1 and 1.6.0. Prebuilt helper EXEs and DLLs, with installer execution specific to Locale Emulator. | src/scripts/build_lunatranslator.py:44-45,130-188,321-328 |
| Magpie and FluentUI3 | Project-maintainer fork/asset pack and Qt style plugin from mutable common releases. Published current metadata digests do not establish historical bytes from the runner. | src/scripts/build_lunatranslator.py:120-127 · src/scripts/collectall.py:57-95 |
| CMake Git dependencies | Clipper2, RapidFuzz, MinHook, cpp-base64, tiny-AES-c, MeCab fork and wechat-ocr use moving branches. md4c and magic_enum use version tags. uchardet uses a full commit. | See the corresponding CMake file/line references in DEPENDENCY_INVENTORY.csv |
| OpenCV | RapidAI/OpenCVBuilder VS2019 static library package 4.7.0. Modern x64 uses the MD selection when NativeImpl is configured dynamically. This is external prebuilt code linked into CVUtils. | src/NativeImpl/CVUtils/CMakeLists.txt:17-37 · src/NativeImpl/CMakeLists.txt:13-29 |
| ONNX Runtime and DirectML | Microsoft.ML.OnnxRuntime.DirectML 1.24.4 for x64. Its NuGet nuspec declares Microsoft.AI.DirectML 1.15.4. CMake uses a regex to derive the runtime dependency version from the nuspec. Official build output should corroborate the actual resolved package. | src/NativeImpl/CVUtils/libonnxruntime.cmake:22-44,62-93 |
| WebView2, Protobuf, Speech, sherpa-onnx | WebView2 SDK 1.0.4129.50, protobuf 3.21.12, Microsoft Speech SDK 1.41.1 for x64, sherpa-onnx 1.13.6 import/static inputs for helper builds. Some runtime DLLs are delay-loaded or discovered externally. | src/NativeImpl/NativeUtils/webview/libwebview2.cmake:1-10 · src/NativeImpl/NativeUtils/needprotobuf/protobuf.cmake:31-49 · src/NativeImpl/LunaSubprocess/CMakeLists.txt:15-29 · src/NativeImpl/LunaSubprocess/vad/CMakeLists.txt:5-23 |
| BASS and add-ons | Fixed archive names for BASS, Speex, AAC, Opus, generic encoder, MP3 and Opus encoder. Exact minor builds are mutable. | src/NativeImpl/NativeUtils/bass/bass.cmake:4-26 |
| Legacy SDK inputs | YY-Thunks v1.1.9, VC-LTL5 v5.2.1, XP interpreter/CRT replacements, XP-specific Python/PyQt packages. Legacy artifact inputs are within the release run, with separate package membership. | src/NativeImpl/winxphelper.cmake:1-40 · src/scripts/collectpyruntime.py:196-226 |
| Generated data and archives | Network-fetched launcher icon, OCR pack, live upstream license files and rolling llama.cpp nightly catalog. The nightly script fetches metadata, not the optional llama.cpp binaries during the ordinary build. | src/NativeImpl/exec/CMakeLists.txt:7-14 · src/scripts/build_lunatranslator.py:199-215 · src/scripts/collectall.py:140-164 · src/scripts/getllamacppinfo.py:18-64 |

[ONNX Runtime nuspec metadata](https://api.nuget.org/v3-flatcontainer/microsoft.ml.onnxruntime.directml/1.24.4/microsoft.ml.onnxruntime.directml.nuspec) · [curl 8.8.0 published advisories](https://curl.se/docs/vuln-8.8.0.html)

## Independent build and reproducibility

**Source-only official equivalent · unavailable from the tag alone.** The tracked first-party native targets have source and a visible build graph, but the official distribution intentionally embeds external prebuilt and closed platform/vendor components. The release signer and timestamping cannot be reproduced independently. Download and command return codes are also inconsistently enforced, cloud runner image and package resolution are mutable, and ZIP contents and timestamps are not normalized by an independently specified manifest. No artifact attestation step is active in buildluna. The build cannot be treated as reproducible or hermetic from these inputs. An exact historical comparison remains open even if the current scripts succeed.

**Prior release reuse · conditional and confirmed in source.** The merge helper may extract libcurl from an existing LunaTranslator release. Its downloaded filename uses latest and there is no prior asset ID bound to the build. The workflow status cannot reveal whether the fallback ran. Runtime provider retention across app updates and optional llama.cpp cache merging are separate sources of mixed-version libraries.

**Independently verifiable replacements.** CPython, Qt/PyQt, OpenCV, libcurl, protobuf, MinHook, RapidFuzz, md4c, cpp-base64, tiny-AES-c, Clipper2, uchardet, MeCab or a reviewed fork, sherpa-onnx and CPU ONNX Runtime all have upstream provenance options. Exact immutable refs, verified source or signed packages, fixed inputs and ABI validation are required for each. The curl version named by the x64 archive appears in upstream's historical advisory list. The actual binary's TLS backend, protocol features, patch level and its applicability to individual advisories remain Phase 2 checks. Proprietary Windows components and BASS codecs require verified vendor distributions or a redesign that removes them. For Magpie and locale shims, use reviewed upstream equivalents only if functionality requires them. For the minimal build, omit these integrations. A binary rebuilt from different upstream versions, package substitutions or signing credentials will require its own manifest and security assessment.

## Verification questions left open

- Which exact Windows SDK, CMake, MSVC, Qt, pip, Python extensions and build input SHAs produced the published bytes?
- Did the deployment use the archived or previous-release libcurl? What versions, features and signing chains are present in the actual DLLs?
- Which original and signed files differ solely by signing and timestamp metadata? Which third-party binaries have independent signatures?
- Which CI stages fetched floating branch/asset commits, and did they retain source-digest records? What package mirrors, redirect destinations and archive members were actually consumed?
- What packed OCR models and generated llama.cpp catalog entries did the run include? Which model blob hashes and upstream checkpoints can be independently established?
