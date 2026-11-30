# Phase 2 download plan

**LunaTranslator v12.1.4.3 · Prepared in Phase 1 · Acquisition pending separate authorization**

Phase 2 is scoped to local evidence acquisition and static analysis. This report records artifact identities, order, approved-source candidates and gaps. No release ZIP, model weights, external vendor archives or CI artifact payloads were acquired during Phase 1.

## Acquisition order

| Priority | Artifact | Reference and expected identity | Purpose |
|---|---|---|---|
| 1 | User's Defender detection metadata | Trojan:Win32/Cloxer, Threat ID 2147726362, exact detection time and resource path, event, real-time or on-demand context, Defender platform/engine/intelligence versions, file SHA-256 and size if available | Establish whether Defender named the ZIP, an embedded member, a previously installed DLL or a different file. Preserve quarantine controls. |
| 2 | Official modern x64 release ZIP | Tag v12.1.4.3, asset **803892260**, **66,864,162 bytes**, SHA-256 **1544b7a8d5fe78e208e67604b01d7f0345215909de9dfbe945cb93510bf44ef6** | Canonical archive for member hashing and comparison to the quarantined resource. |
| 3 | CI pre- and post-signing data | Run **46125497253**, artifacts **15255628239**, **15255822473**, **15255809056**, **15256555980**. Container digests in BUILD_ANALYSIS.md. | Compare unsigned and signed members, investigate build provenance and signing coverage. Eligibility, retention and redirect egress may limit access. |
| 4 | Modern x64 build evidence | Job **140919067373**, signing job **140922332400**, release job **140925296061**. Obtain complete logs and dependency resolver evidence where public access allows. | Record runner versions, used branches, actual downloaded archive identities including libcurl fallback, and per-stage logs. |
| 5 | Tier-one external build artifacts | Locale Emulator 2.5.0.1, Locale Remulator 1.6.0, NTLEA 0.46, Magpie common, FluentUI3 common, archived curl, BASS family, RapidAI OpenCV, NuGet ORT/DirectML/WebView/Speech, sherpa SDK, pip CPython/Qt ecosystem and all remaining active x64 records in the dependency CSV. | Establish executable lineage and compare bundled members. Acquire exact historical versions when evidence resolves them. |
| 6 | Default OCR pack and its dependency metadata | https://lunatranslator.org/r2/luna/ocr_models_v6/jazhchten.zip and associated catalog when available. The tag supplies no expected digest. | Inspect ZIP listing, model and dictionary hashes, graph/tensor metadata and provenance for the minimal edition. A copy in the release may be the only historically reliable byte source. |
| 7 | Optionally selected artifacts | If relevant to Defender evidence, x64 Win7/XP siblings, local model packs, Silero VAD, Snipping Tool, Unity bundles, rendered dictionaries, GGUF and llama.cpp archives, or installed speech models. | Keep acquisition tied to the flagged file, used integrations or isolation design. All 81 catalog GGUF files are unnecessary for a focused Defender investigation. |

[Official x64 release URL](https://github.com/HIllya51/LunaTranslator/releases/download/v12.1.4.3/LunaTranslator_x64.zip) · [Release metadata](https://api.github.com/repos/HIllya51/LunaTranslator/releases/tags/v12.1.4.3) · [Workflow](https://github.com/HIllya51/LunaTranslator/actions/runs/46125497253) · [Artifacts metadata](https://api.github.com/repos/HIllya51/LunaTranslator/actions/runs/46125497253/artifacts?per_page=100)

The expected digest for the release ZIP is separate from the expected digests of the CI wrapper archives. The user's observed hash must be compared to the correct artifact layer. The lightweight source tag binds a Git commit. Archive and PE provenance need their own checks.

## Domain requirements

| Group | Domains and access reasons |
|---|---|
| Core release and Git evidence | github.com and api.github.com. Expect release-assets.githubusercontent.com for release payload redirects. codeload.github.com is conditional for source archive delivery. raw.githubusercontent.com is conditional for source corroboration. |
| GitHub CI data | api.github.com plus GitHub-selected short-lived artifact and job-log storage. Candidate asset hosts include github-cloud.githubusercontent.com, github-cloud.s3.amazonaws.com, objects.githubusercontent.com and release-assets.githubusercontent.com. The Phase 1 log request was redirected to productionresultssa8.blob.core.windows.net and blocked. Confirm the exact current host and keep signed query parameters out of reports. |
| First-party build resource | lunatranslator.org for OCR pack, optional catalogs and a metadata-only comparison of version service output. image.lunatranslator.org for the build's launcher icon. docs.lunatranslator.org for corroborating current documentation when needed. All three are outside the Phase 1 shell's verified GitHub/NuGet reach and direct access to two of them failed. |
| Native packages and source | www.nuget.org, api.nuget.org, globalcdn.nuget.org for Microsoft packages. gitlab.freedesktop.org for uchardet source/license. www.un4seen.com for BASS/codec archives. GitHub hosts above for remaining CMake Git and release inputs. |
| Historical curl input | web.archive.org for the named historical builds and curl.se for original vendor content and verification. Current archived responses need independent correlation to exact build bytes. |
| Python and build tools | pypi.org and files.pythonhosted.org for pinned wheels. www.python.org, cmake.org, www.7-zip.org and official Microsoft tool download domains if comparing runner/input provenance. registry.npmjs.org is only relevant to the separate documentation inventory. |
| Optional independently approved assets | huggingface.co for chosen GGUF metadata/weights. Content redirects can use cas-bridge.xethub.hf.co, cdn-lfs.huggingface.co, cdn-lfs-us-1.hf.co or cdn-lfs-eu-1.hf.co, with current destinations verified first. hf-mirror.com is an optional mirror. Microsoft Store acquisition has publisher/CDN hosts chosen by the actual package link. The optional in-app third-party catalog is store.rg-adguard.net. |
| Signing metadata | signpath.org and the official SignPath service domains if confirming public publisher and certificate evidence. The audit has no signing submission step. Microsoft signature trust or revocation authorities may be necessary for a separate verification pass. |
| Variable URLs | OCR, dictionary, updater and Store catalogs can select URL destinations. Derive each exact domain from signed or recorded metadata before acquisition. Never treat a dynamic source URL or workflow secret path as an automatic allowlist expansion. |

The endpoint CSV distinguishes service destinations, project documentation and acquisition hosts. Translation, cloud OCR, TTS, metadata providers and local TCP services are unnecessary for static acquisition. The full domain set for dynamic catalog downloads depends on which approved artifacts are selected.

## Evidence handling and static analysis plan

1. Keep original bytes in a local, isolated evidence location while preserving security controls and every original artifact's access restrictions. Record UTC acquisition time, source URL/expected identity, size, observed SHA-256, retrieval outcome, MIME type, API asset ID, and HTTP final host where applicable. Preserve publisher metadata separately. A blocked item remains a recorded gap.
2. Validate the release ZIP digest before reading members. Use a static archive inventory with bounded size limits, duplicate and case-collision checks, and checks for escaping paths and special entries. Inventory nested archives and extraction provenance before copying selected members as data.
3. Hash each member and identify exact file formats, versions, signer records, PE imports/exports, resources and architecture and mixed-architecture package contents. Compare with the Defender resource evidence and selected CI artifacts. Verify Authenticode, publisher chain, timestamp and per-file coverage without running the components. Check externally supplied binaries against known upstream identities and appropriate advisories.
4. Compare tagged scripts and data with archive members. Account for generated launcher manifests, generated version scripts, package changes, dependency binaries, uncontrolled source assets and signatures. Use metadata such as PE build fields only with corroboration. Document every unmatched object or unavailable build record.
5. Read model bytes only through bounded data parsers in the static scope. Record ONNX IR/opsets, operator domains, tensor metadata and external-data references. Resolve sidecar paths only within the approved data root and hash every approved dependency. Record GGUF/multishard metadata and reference files without starting the server. Keep network and executable content outside this step.
6. Compare the detection path/hash with the official ZIP/member hash and upstream signature. Record what the evidence supports, whether identical publisher bytes are affected, and whether a residual Cloxer attribution question remains. Keep all samples local. Sandbox/dynamic execution, vendor submission, model loading, weakening Defender, builds and installation are outside this plan.

## Missing inputs and stopping rule

The user-specific Defender record and flagged object hash are unavailable. The release artifacts and model inputs have no independently measured hashes yet. Some exact tool/asset versions and redirect domains require historical CI logs or the release member inventory. Stop Phase 2 when the artifact identities, missing inputs, confidence and unresolved attribution are documented. Begin only on a separate user request.
