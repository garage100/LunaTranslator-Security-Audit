# LunaTranslator 12.1.4.3 Phase 2 security audit

**Static artifact and model investigation · 30 November 2026**

## Result

The official modern x64 release matched GitHub asset **803892260**, **66,864,162 bytes** and SHA-256 **1544b7a8d5fe78e208e67604b01d7f0345215909de9dfbe945cb93510bf44ef6**. The audit independently read the released bytes. The user-specific archive named in the Defender record was unavailable, so the detection cannot be bound to this ZIP or to any particular member. The static evidence does not establish Cloxer or a false positive. [GitHub release](https://github.com/HIllya51/LunaTranslator/releases/tag/v12.1.4.3) · [Asset metadata](https://api.github.com/repos/HIllya51/LunaTranslator/releases/assets/803892260)

| Finding | Severity | Confidence | Evidence |
|---|---|---|---|
| P2-01 · Release source consistency | Informational | High for compared bytes | 325 mapped package files matched the official tag exactly or differed only in line endings. The sole unmapped path inside the app tree is a generated llama.cpp catalog. |
| P2-02 · Selected signing chain | Informational | High for measured subsets | All nine x64 signed CI files equal the corresponding release files. All 27 sign-pair differences were confined to signing fields, certificate tables and zero alignment padding under the stated comparison. CI evidence does not cover every shipped binary. |
| P2-03 · Signing coverage and executable provenance | High | High for measured tables and hashes | 57 of 84 release PEs have embedded Authenticode. The other 27 include locale helpers, Magpie, the FluentUI3 plugin and two first-party managed hook helpers. Exact independent archive matches reduce provenance uncertainty for several of these components. |
| P2-04 · GGUF catalog hash namespace | High | High for catalog and Hub metadata | **All 81** fields labeled SHA-256 in the shipped catalog match current Hugging Face Xet object hashes and differ from the corresponding LFS file SHA-256 values. Every listed size matches. No GGUF weights ship in the ZIP. |
| P2-05 · Built-in OCR graph evidence | Medium | High for parsed bytes | Both shipped ONNX graphs contain standard ONNX domains and no external tensor references. The separate vendor model archive and exact training/export lineage remain unresolved. |
| P2-06 · Historical curl input | Medium | High for extraction and version, medium for byte origin | CI logs show successful extraction of curl 8.8.0_3 and staging of libcurl-x64.dll. Bundled bytes match two previous release snapshots. Independent historic curl ZIP bytes were blocked, so previous-release equality alone does not establish reuse. |
| P2-07 · Defender attribution | High investigation priority | High concerning the evidence gap | The record names the ZIP, reports successful remediation and states DidThreatExecute=False. A quarantined sample hash, inner object path and verified public scan-engine result were unavailable. |

## Scope and evidence quality

Phase 2 consumed the eight verified Phase 1 reports from the audit repository at commit **d40c120ff2198f68f7179eb1dfb17ce466be280d**. The file coverage index anchored tagged source comparisons. The dependency, model and network inventories drove acquisitions and helped separate optional endpoints from installed components. The build analysis and download plan supplied the CI artifact IDs and expected digests. The isolation plan defined the OCR and TTS evidence needed for the prospective minimal edition. The Phase 1 main report supplied prior findings for binary corroboration. [Phase 1 reports](https://github.com/garage100/LunaTranslator-Security-Audit/tree/d40c120ff2198f68f7179eb1dfb17ce466be280d/audit-reports)

The release inventory covers **1,045 ZIP entries**, including **581 top-level regular files**, **387 nested regular entries**, and **77 directories**. The nested archive is the bundled Python runtime pylibs.zip. Three repeated member names were individually read by header offset. Their paired hashes matched. All **84 PEs** received structural analysis. The inventory includes 617 Python source records plus one stub, JSON and XML structure checks, other script and configuration classifications, DDS header checks and every release member SHA-256. These are static coverage measures. Complete native control flow, managed IL review and runtime behavior remain outside the measured coverage.

The dependency ledger accounts for **827 Phase 1 component rows**, including non-shipped references. It adds **144 acquisition records**, with **107 successful retrievals** and **37 unavailable or blocked paths**. The external package index examined **35,549 archive members** with explicit bounds and logged exceptions. The model ledger accounts for all **104** Phase 1 records. Optional GGUF payloads were deferred individually because they are absent from the release and do not serve attribution or bundled OCR verification.

## Provenance conclusions

- **Verified first-party signing subset.** The pre-signing and signed PE collections match their published Phase 1 digests. Their 27 pairs preserve the compared PE payloads. The nine x64 files match the public release exactly after signing. The two larger CI wrapper artifacts remain inaccessible through the cloud file transfer mechanism. [CI provenance](CI_PROVENANCE_REPORT.md)
- **Verified third-party byte matches.** The measured release agrees with independent release archives for the three distributed Locale Emulator vendor PEs, all four Locale Remulator PEs, all eight NTLEA PEs, the Luna maintainer’s Magpie fork and FluentUI3 DLL. Exact matches also cover the ONNX Runtime and DirectML DLLs, the PyQt5 and Qt payload selections, the CPython NuGet comparison set and the installed CSS parser modules. Published source tags, package identity and exact binary bytes are recorded as distinct evidence. [Dependency ledger](DEPENDENCY_VERIFICATION.csv)
- **Remaining supply-chain gaps.** The BASS vendor archives, historical curl archive and standalone Luna OCR pack were blocked. Some vendor signatures could not be chained offline to the available trust anchors. The unreviewed Windows trust and revocation state remains an open question. No rebuild was attempted, so matching artifact hashes do not prove source reproducibility. [Binary analysis](BINARY_ANALYSIS_REPORT.md) · [Signature records](DIGITAL_SIGNATURE_REPORT.csv) · [Open items](UNRESOLVED_FINDINGS.md)

## Audit limits

The inputs were processed as untrusted data with bounded archive and protobuf reads. No project binary, script, installer or model was executed or loaded into an inference engine. Signature checks were offline. No sample or model weights were submitted to a third-party scanning service. The GitHub publication contains reports only.

**Disposition.** Release identity, selected CI signing lineage and most named bundled dependency origins received independent checks. The underlying Defender attribution and the remaining artifact gaps are unresolved. Phase 3 is a recommendations document only. [Defender investigation](DEFENDER_CLOXER_INVESTIGATION.md) · [Phase 3 recommendations](PHASE3_RECOMMENDATIONS.md)
