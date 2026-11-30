# Phase 2 binary and package structure

**Source tag v12.1.4.3 · d6ec6a8a28d87c7a381ea86cb3de555fbbc48d96**

## Release integrity and archive handling

The ZIP matched the author's published size and SHA-256 before it was opened. Records carry SHA-256, type, member size, CRC-32, local ZIP header offset and archive timestamp. The scan used a 96 MiB per-member limit, 900 MiB aggregate uncompressed limit, 18,000 entries and four nested ZIP levels. Absolute paths, traversal, Windows-ambiguous path elements, encrypted entries and nonregular entries were checked. Files were read through archive member handles. Binary inputs used digest-named local paths for a verified static signature tool. No ZIP member was executed. [Full release inventory](RELEASE_FILE_INVENTORY.csv) · [Measured hashes](SHA256_MANIFEST.txt)

- There are 581 top-level files and 387 regular entries inside files/runtime3.13-64/pylibs.zip. The directory count is 77. The sole identified nested container in the official release is pylibs.zip.
- Three runtime members are repeated inside pylibs.zip. The pairs for encodings/aliases.py, encodings/mbcs.py and encodings/__init__.py have identical hashes within each pair. Each duplicate is represented individually by its header offset in the CSV. No differing duplicate or skipped file was observed in the release archive.
- The 17 Magpie texture members have DDS headers and bounded dimension metadata. These are tracked with the other resource files. The audit does not validate GPU rendering or every texture element.

## PE inspection

The scan parsed **84** PEs, including **69 x64 and 15 x86**. Six contain a CLR directory. For every PE it recorded the COFF timestamp, entry point, headers, file version fields, section hashes and entropy, ASLR/DEP/CFG flags, resource hashes, import and delay-import tables, exported symbols, security-directory offsets and overlay limits. CLR metadata headers were identified where applicable. PE timestamps, version strings and PDB basenames are descriptive fields. They cannot establish an origin by themselves. The inventory includes the full parsed import, export and resource lists. [Release file inventory](RELEASE_FILE_INVENTORY.csv)

| Released group | Evidence and limits |
|---|---|
| Launchers, LunaHost, LunaHook and LunaSubprocess | Nine selected release files match signed CI. The two launcher hashes are listed below. Their trust-related imports are consistent with the tagged startup integrity path. Subprocess helpers contain process access and remote-loading imports consistent with the Phase 1 hook design. Import presence does not establish execution or intent. |
| BakinClrHelper.dll and LunaTmpFontLoader.dll | Both have CLR metadata and no embedded Authenticode table. The tagged CMake targets reference the corresponding C# inputs. Their absence from the signed subset is an actual coverage gap. Compilation equivalence and IL-level behavior were not established. |
| Locale emulators and NTLEA | Locale Remulator and both NTLEA architectures expose process-related imports. Measured bytes matched independent vendor archives for four Locale Remulator and eight NTLEA PEs. Three Locale Emulator PEs match its release archive. LECommonLibrary.dll is identified in build staging and remains without independent byte equivalence. |
| Magpie and FluentUI3 | The development-labeled Magpie.Core.exe matches the maintained Luna fork asset. It does not match the sampled original upstream stable x64 package. FluentUI3StylePlugin.dll matches the project's Qt 5.15.2 release asset. Neither measured component has embedded Authenticode. |
| Windows runtime and Qt | Qt5 5.15.2 libraries and plugins match the upstream PyQt5-Qt5 wheel for 16 bundled files. The PyQt5 binding wheel matches four Pyd files, and SIP matches one. CPython NuGet produced exact 17-file matches. The Actions toolcache archive contains the installer and setup script. The installer remained unrun. |
| CV runtime | The packaged DirectML.dll and onnxruntime.dll match official NuGet payload bytes. The RapidAI OpenCV 4.7.0 MD archive is recorded in the x64 job. Its static libraries cannot be matched individually after linkage in CVUtils.dll. |
| libcurl and BASS | The released libcurl describes itself as 8.8.0 and includes LibreSSL 3.9.2 and other protocol-related strings. The seven BASS components were parsed and their version fields recorded. Independent historical binary downloads were blocked, so equality to previous Luna releases is continuity evidence only. |

[Tagged managed build rules](https://github.com/HIllya51/LunaTranslator/blob/d6ec6a8a28d87c7a381ea86cb3de555fbbc48d96/src/NativeImpl/LunaHook/LunaHook/engines/CMakeLists.txt#L17-L40) · [curl 8.8.0 advisories](https://curl.se/docs/vuln-8.8.0.html)

## Signature verification

**57** release PEs have a validly located security directory with embedded Authenticode. All compared stored PE digests agree with the calculated values. **32** passed the offline signature and chain checks, **25** retained trust-chain or signature verification gaps, and **27** have no embedded signature. Catalog signatures and native Windows WinVerifyTrust policy were not tested.

The signature CSV separates signed-message and certificate-chain verification, timestamp results, absent signatures and missing chain anchors. It gives exact publisher certificate SHA-256 values. Checks used osslsigncode 2.9 with a local CA trust bundle, code-signing trust anchors cross-checked through publisher material where available, and no network revocation. The curl vendor CA matched its published PEM, allowing a vendor-anchored offline check for that DLL. For the nine first-party x64 PEs, SignPath Foundation is the signer, and the offline signature/chain checks passed with the GlobalSign R45 root pinned to its published thumbprint. This validates the observed signing relationship and measured PE contents. It does not independently establish publisher source-to-binary reproducibility, Windows trust or revocation. [Signature ledger](DIGITAL_SIGNATURE_REPORT.csv) · [GlobalSign roots](https://support.globalsign.com/ca-certificates/globalsign-root-certificates)

## Packaged source

The Phase 1 Git file hashes and retained source checkout account for 325 mapped packaged files. **38 match byte-for-byte** and **287 differ only in CRLF versus LF**. No mapped content divergence remained after newline normalization. This comparison includes bundled application Python files, tracked configuration and UI resources. Every packaged Python source and stub was AST parsed as data without syntax gaps. The nested runtime tree includes 348 source-matched CPython library paths after newline normalization and nine exact pure-Python wheel matches across tinycss2 and webencodings. The index does not imply a complete upstream counterpart for every nested runtime member.

The sole unmapped application-tree member is LunaTranslator/defaultconfig/llama.cpp.version.json. It is generated by the build, identifies upstream release **b12774**, and contains nine asset metadata rows. All nine names, sizes and publisher digests agree with the retrieved corresponding GitHub release metadata. No llama.cpp executable or GGUF model was found in the official ZIP. Generated launchers, third-party DLLs, model assets, license files and resources have separate ledger coverage. [Generated catalog source](https://github.com/HIllya51/LunaTranslator/blob/d6ec6a8a28d87c7a381ea86cb3de555fbbc48d96/src/scripts/getllamacppinfo.py) · [Upstream llama.cpp release](https://github.com/ggml-org/llama.cpp/releases/tag/b12774)

## Selected release file identities

| Path | SHA-256 |
|---|---|
| LunaTranslator.exe | cab1c0a9b07df489231fd8300a4d69e951b4c7f214004bd4fb302373ca3f191a |
| LunaTranslator_admin.exe | f7ec0c486469218f14f58e1cb24bdf94c5a8807467c231207beb94b18ac130aa |
| files/LunaSubprocess32.exe | ac2bfa0c5a801544a3a140ccec9e44a5b0a4e64ee71d204b1665578a07e8d77e |
| files/LunaSubprocess64.exe | 606fa48365927a2d2595cb620afedb9011187d177d4f4dafab693eeb4d0ff326 |
| files/DLL64/libcurl-x64.dll | 9d785e07566b4324b2d143ab598ba9082695648d478d131be0805d401ad6cdc7 |
| files/Magpie/Magpie.Core.exe | 553bcd60e4a8915fcfad13acfb35a03c97a395ad129870f24b0891b34d3130f3 |
| files/Locale/Locale.Emulator/LECommonLibrary.dll | 6edbb48b891e3ee830e7b487f352d90044474a757905ff49d3b2abfdb980c211 |

No item in this table was identified as the Defender-triggering object. The analysis does not claim full disassembly, runtime reachability or an absence of tampering before the earliest comparable CI stage.
