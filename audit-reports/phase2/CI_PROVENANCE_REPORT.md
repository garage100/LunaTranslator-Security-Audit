# Phase 2 CI provenance and signing

**GitHub Actions run 46125497253 · source d6ec6a8a28d87c7a381ea86cb3de555fbbc48d96**

The successful x64 win10 build, signing/repack and release jobs were identified through the Actions jobs API. The GitHub connector retrieved decoded logs for jobs **140919067373**, **140922332400** and **140925296061**. This report refers to one-based lines in the decoded logs. Only public, sanitized evidence is included.

## Artifact recovery

| Artifact ID | Expected SHA-256 from Phase 1 and upstream metadata | Result |
|---|---|---|
| 15255628239 · raw x64 workflow artifact | 8d7d0d319685480edebb300d0f51bee2d6f1fbdf48d0a35469e6d81a2e61908e | 69,539,464-byte connector file. Executor rejected transfer over 32 MiB. Direct storage request blocked. Local byte hash unresolved. |
| 15255822473 · exedlls before signing | dc70cdc431937223b812e21b7d1c746521c892640bd618a069fba45265e90fbc | Acquired 13,665,832 bytes and independently matched SHA-256. 27 PEs parsed. |
| 15255809056 · SignPath-returned signed_exedlls | ed6c3d2f0491c5f21db0fbfcba0646fa333dd88b862ad966d5328d4e1f9e72da | Acquired 13,925,401 bytes and independently matched SHA-256. 27 PEs parsed. |
| 15256555980 · repacked signed container | 4b102e60c063cafd965da8629b3e24e77477df0e83a71580556c97f0e30bae6a | 170,177,431-byte connector file. Executor rejected transfer over 32 MiB. Direct storage request blocked. Local byte hash unresolved. |

For all four artifacts, direct GitHub REST downloads redirected to productionresultssa8.blob.core.windows.net and received an egress CONNECT 403. The alternate public Actions artifact URLs for the larger objects returned HTTP 404. The GitHub connector recovered all four provider file references, and two fell within the executor’s 32 MiB transfer limit. Direct connection to the connector file storage hosts sdmntprdenmarkeast.oaiusercontent.com and sdmntprnortheu.oaiusercontent.com was also denied with CONNECT 403. Direct whole-run logs redirected to results-receiver.actions.githubusercontent.com and received CONNECT 403. The connector's individual job log path restored the relevant build, signing and release logs. No network rules were expanded. [Artifacts API](https://api.github.com/repos/HIllya51/LunaTranslator/actions/runs/46125497253/artifacts) · [Jobs API](https://api.github.com/repos/HIllya51/LunaTranslator/actions/runs/46125497253/jobs)

## PE pairing and signing evidence

All **27** PEs paired across the two measured CI sets. The unsigned set contains no embedded signature table. Every signed counterpart preserves the unsigned content after masking the PE checksum and security-directory fields, removing the certificate table and allowing up to seven trailing zero alignment bytes. Each signed PE also passed the stated offline certificate-chain checks using SignPath Foundation's signer and an independently pinned GlobalSign code-signing root. This measures the transition between the two CI collections. It does not verify how the unsigned payload was built.

For the modern x64 package, all nine selected signed bytes exactly equal the public ZIP members listed below. The remaining 18 pairs belong to other legacy layouts not present in this x64 artifact. Phase 2 did not independently retrieve the legacy public releases for a second comparison. Per-member SHA-256 values for both CI stages are in the manifest and the signature CSV. [SHA-256 manifest](SHA256_MANIFEST.txt) · [Signature records](DIGITAL_SIGNATURE_REPORT.csv)

- LunaTranslator.exe and LunaTranslator_admin.exe
- files/DLL64/CVUtils.dll and files/DLL64/NativeUtils.dll
- files/LunaHook/LunaHook32.dll, LunaHook64.dll and LunaHost64.dll
- files/LunaSubprocess32.exe and files/LunaSubprocess64.exe

The signing job logs the selected upload at lines 160–168 and the returned SignPath subset at 223–249. At line 205 the signing action reports no repository-local policy file at the named policy path. The submitted signing operation succeeded. The signer service's external policy and approval evidence were not available. The release job lines 101 and 104–118 record v12.1.4.3 and upload of LunaTranslator_x64.zip. Only measured bytes support the identity comparison. No GitHub run was triggered by this investigation. [Signing job](https://github.com/HIllya51/LunaTranslator/actions/runs/46125497253/job/140922332400) · [Release job](https://github.com/HIllya51/LunaTranslator/actions/runs/46125497253/job/140925296061)

## Historical input resolution

| Item | Resolved evidence |
|---|---|
| Runner | Runner version 2.338.2. Host image windows-2025-vs2026, image version 20261123.321.1, build log lines 1 and 16–20. |
| Compiler and SDK | MSVC compiler identification 19.52.37029.0. MSVC tool path 14.52.37025. MSBuild 18.12.3. CMake selected Windows SDK 10.0.26100.0 to target 10.0.26621.0. Build log lines 282–300 and 534–552. |
| CMake, Git and gh | Runner image manifest enumerates CMake 4.5.0, Git 2.56.1.windows.1 and gh 2.105.0. These are image inventory values, not measured executable hashes from the exact CI process. |
| CPython | Build log lines 138–140 identify an uncached 3.13.13 Actions toolcache download. The exact named publisher asset was retrieved and measured at SHA-256 9130ba94e451109ab07c37f55457dac811647de936b0763823519b53c9ad3d31. It contains the installer and setup script. Neither was executed. |
| Python packages | pip 26.3 at log line 265. PyQt5 5.15.11, PyQt5-Qt5 5.15.2, PyQt5-sip 12.20.1, tinycss2 1.5.1 and webencodings 0.6.1 at line 2915. Corresponding wheels were independently verified against the PyPI file digests and statically compared. |
| Archive tool | 7-Zip 26.06, shown at build log lines 3937 and 3992. |
| Native packages | Lines 603, 760, 1074, 1541, 1695 and 1818 show Speech SDK 1.41.1, sherpa-onnx 1.13.6 x64, WebView2 1.0.4129.50, OpenCV 4.7.0 MD, ONNX Runtime DirectML NuGet 1.24.4 and DirectML 1.15.4. Exact digests of fetched historical SDK containers were not preserved in those log lines. |
| Workflow actions | Build log lines 49–51 resolve actions/checkout to d23441a48e516b6c34aea4fa41551a30e30af803, setup-python to ece7cb06caefa5fff74198d8649806c4678c61a1 and upload-artifact to cf430e030ddbb5b0abf93d22962f4752f3646cd9. Signing job line 36 resolves its SignPath action to c92b958760219087e01f8d67a1669ed57afe2627. |
| Native Git refs | Build log lines 306 and 558 identify magic_enum short SHA 1384769 at v0.9.8. Line 964 identifies md4c short SHA 472c417 at the v0.5.3 update. Current independently acquired snapshots of moving branches remain distinct from exact historical CI refs. |

[Modern x64 job](https://github.com/HIllya51/LunaTranslator/actions/runs/46125497253/job/140919067373) · [Runner image manifest](https://github.com/actions/runner-images/blob/win25-vs2026/20261123.321/images/windows/Windows2025-VS2026-Readme.md) · [CPython toolcache release](https://github.com/actions/python-versions/releases/tag/3.13.13-27225391538)

## Historical libcurl fallback

Build log lines 3997–4007 identify curl-8.8.0_3-win64-mingw.zip, successful 7-Zip extraction and archive size 7,704,531 bytes. Line 4167 lists libcurl-x64.dll at the merge destination. This is affirmative evidence of the preferred archive extraction. No x64 previous-release fallback is visible in the recovered log. The released DLL reports 8.8.0 and hashes to **9d785e07566b4324b2d143ab598ba9082695648d478d131be0805d401ad6cdc7**. Both preceding official x64 ZIPs also contain that exact DLL. Those previous matches cannot identify the actual transport. The separately attempted archive.org and curl.se downloads were blocked, so the exact historical external ZIP/member comparison remains incomplete. [Tagged fallback implementation](https://github.com/HIllya51/LunaTranslator/blob/d6ec6a8a28d87c7a381ea86cb3de555fbbc48d96/src/scripts/build_lunatranslator.py) · [Dependency evidence](DEPENDENCY_VERIFICATION.csv)
