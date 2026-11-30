# Phase 3 recommendations

This document proposes follow-up work. None of these steps was started in Phase 2.

## 1. Resolve the Defender evidence identity

Keep the original Defender event and its remediation state. Obtain an authorized process for retaining the detection record, threat intelligence signature version, exact resource and container or inner file path, any available artifact hash, and collection time. Prefer already available event exports and system evidence. Do not weaken endpoint protection or execute the quarantined object. Use the official release archive and member digest ledger as separately identified comparators. Determine whether Microsoft can provide a classification trace tied to a known hash through an approved case process. Keep sample transfer out of scope without separate authorization. [Defender investigation](DEFENDER_CLOXER_INVESTIGATION.md)

## 2. Close provenance and trust gaps

Acquire the two large CI containers through a supported path with room for the published artifacts, then validate expected sizes and hashes and compare packing/member differences. Obtain an immutable build dependency manifest and signed provenance tying source, runner image, compiler, immutable CMake refs, package hashes, pre-signing payload and release archive. Ask maintainers for independently published manifests for the exact default OCR ZIP, original libcurl Windows binary and generated Locale Emulator common library. Validate offline certificate records against the target Windows trust and revocation policy in a separately approved setting.

Sign or independently verify native dependencies and managed hook modules with a documented policy. Remove previous-release binary reuse from any independent build. Replace obsolete dependency versions after validating compatibility and actual feature-level advisory applicability. Keep model and executable manifests separate because they have different parsers and activation paths. [CI provenance](CI_PROVENANCE_REPORT.md) · [Open items](UNRESOLVED_FINDINGS.md)

## 3. Verify model acquisition semantics

Record both Xet object IDs and file SHA-256 under distinct fields. Obtain model records from structured publisher APIs at pinned revisions and verify the actual file hash before admitting local model bytes. Fix or reject missing, invalid or inconsistent hashes before model activation. Use strict allowlisting for ONNX operator domains, external-data paths and expected tensor shapes and sizes. Include the dictionary and metadata in the signed manifest. Acquire only needed optional weights and continue to defer redundant catalog files. [Model report](MODEL_SECURITY_REPORT.md)

## 4. Prepare separately scoped OCR/TTS validation

Keep the lower-privilege, local OCR/TTS edition described in Phase 1 as a separate build. Start from the actual four-file OCR inventory or a reproducibly sourced equivalent and a trusted offline speech backend. Establish source reproducibility and platform policy before execution is considered. A later, separately authorized test plan should demonstrate that game-process injection, security setting changes, unnecessary listeners and network upgrades are absent from the minimal artifact. Record what each test proves and what remains outside test coverage. [Phase 1 isolation plan](https://github.com/garage100/LunaTranslator-Security-Audit/blob/d40c120ff2198f68f7179eb1dfb17ce466be280d/audit-reports/OCR_TTS_ISOLATION_PLAN.md)
