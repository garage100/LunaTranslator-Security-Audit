# Kokoro model and runtime verification

Kokoro 82M v1.0 originates from Hexgrad. The selected Sherpa package declares Kokoro v1.0, references the Hexgrad model and the Kokoro-ONNX exporter, and supplies an indexed bank generated from the official voice collection. Both GitHub archive files matched the publisher's SHA256 and were unpacked as data. Actual standalone model and asset SHA256 values were computed locally. Hugging Face repository revisions are recorded as revisions. No Xet identifier is entered as a file hash.

| Artifact | Locked identity |
|---|---|
| FP32 ONNX | 325,560,556 bytes. SHA256 b40f62b166ac8164b0627ef48a0b358eda0985e272fb03ef5252e7206305da11. |
| INT8 ONNX | 114,202,993 bytes. SHA256 75635ea3b85a32d00094dcdd61a258aba87c160f7c264c304a7b3ae9d734195e. |
| Voice bank | 28,200,960 bytes. SHA256 1c5a5b983d3d50d8586d437a51f3faa2da7919ce76a013c081e65671a3447c29. Both archives supply byte-identical bank, token and pronunciation data. |
| Bank validation | Little-endian Float32, shape [54, 510, 1, 256], all values finite, observed range approximately -3.192 to 2.815. The application exposes voice IDs 0–27 for English. |
| Speech and token data | The pinned assets include tokens.txt and the 355 files under espeak-ng-data. Optional multilingual lexicons and Chinese rule FSTs were excluded from the build. |

The independent Python inspector uses only the standard library and reads the protobuf as data. It inspects the root and nested graph nodes, operator domains, initializers and attribute tensors. It rejects external data, custom operator domains, functions, training/device payloads and sparse tensors. The model inputs are tokens, style and speed. The outputs are audio and an auxiliary shape output. Both graphs use standard ONNX opset 14. INT8 additionally uses six nodes from the pinned runtime's built-in com.microsoft quantization domain, with observed operator types listed in MODEL_MANIFEST.json. Neither model registered a custom operator library.

Runtime verifies byte lengths and SHA256 values from an embedded allowlist before native loading. It rejects unexpected files and reparse points in the verified pronunciation and native library subtrees. ORT is pinned at 1.28.2. The packaged Windows onnxruntime.dll was compared byte-for-byte with the separately acquired archive referenced by Sherpa's CMake, including its GIT_COMMIT_ID. License and third-party notices are included. Sherpa's source pins the Piper and eSpeak dependencies. The packaged native libraries use the CPU provider, without a CUDA payload.

The upstream Sherpa security advisory listing was checked and was empty at review. The public ORT release index was reviewed for ONNX and protobuf security changes, including references to CVE-2026-0994. The exact v1.28.2 Microsoft release page also returned HTTP 404 in this environment. The ORT Security Advisories API returned HTTP 404 from the selected environment. The public advisory and release pages were reviewed. Hash validation narrows the model parser's input surface. It does not establish that native parsers and runtime libraries are vulnerability-free.

[Original model card](https://huggingface.co/hexgrad/Kokoro-82M/blob/f3ff3571791e39611d31c381e3a41a3af07b4987/README.md) · [ORT releases](https://github.com/microsoft/onnxruntime/releases) · [ORT advisories](https://github.com/microsoft/onnxruntime/security/advisories) · [ONNX advisories](https://github.com/onnx/onnx/security/advisories)
