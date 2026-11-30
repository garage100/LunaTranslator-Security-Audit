# GameVoice Local security architecture

## Relationship to LunaTranslator

| Concern | Audited LunaTranslator v12.1.4.3 | GameVoice Local |
|---|---|---|
| Text acquisition | Several paths, including an in-process game hook and an OCR text source | Copy documented Win32/GDI screen pixels from the selected foreground window’s client region |
| OCR | Pluggable online and local OCR providers and shipped native integrations | A single English Tesseract LSTM model and a three-function native bridge |
| Speech | Local and online providers and optional external engines | Installed English Windows OneCore voices and Microsoft SAPI fallback |
| Extensibility | Plugins, separate components and a broader configuration and build surface | Typed local JSON profiles and a source-level portrait matcher interface |
| Maintenance | Application update and LunaTranslator build workflows | Separate offline project with a manual, pinned build script |

The retained design ideas are screenshot region selection, automatic OCR and local speech. The app uses an independent source tree, native bridge, and build. The existing LunaTranslator source remains on the base history and sits outside the GameVoice graph. Earlier evidence is in the [Phase 1 and 2 reports](https://github.com/garage100/LunaTranslator-Security-Audit/tree/security-audit-reports/audit-reports).

## Engine evaluation

| Engine | Provenance, behavior and packaging | Decision |
|---|---|---|
| Windows OCR | Small app footprint and Windows-serviced English OCR. The documented desktop API requires package identity, which adds deployment and signing requirements. Accuracy and latency vary by Windows build and language feature. | Excluded from the portable edition. [Microsoft API documentation](https://learn.microsoft.com/en-us/uwp/api/windows.media.ocr?view=winrt-26100) |
| PaddleOCR ONNX | Modern scene text detection and recognition can help with stylized game UI. The input contract would include an ONNX runtime, detector, recognizer, dictionary and any required conversion or postprocessing. Each artifact needs independent publisher, license, operator and external tensor checks. | Deferred. No ONNX graph, operator, or runtime enters this build. [PaddleOCR upstream](https://github.com/PaddlePaddle/PaddleOCR) |
| Tesseract | CPU-only OCR with a permissively licensed engine and official integer English data. A single text-block OCR pass suits user-selected text boxes. Background animation and ornate fonts remain challenges. | Selected from pinned upstream source, with Leptonica codecs, ScrollView, CURL, archive, training and legacy engine disabled. [Engine](https://github.com/tesseract-ocr/tesseract/tree/4292f6890aa86ef64eba32090358f40f69dd6d28) · [Model](https://github.com/tesseract-ocr/tessdata_fast/tree/65727574dfcd264acbb0c3e07860e4e9e9b22185) |
| Kokoro ONNX | Offline neural English voices can sound more natural. Adds a runtime, graph, voice embeddings, tokenization and pronunciation resources, with CPU, RAM, conversion and asset audit costs. | Deferred. [Kokoro upstream model](https://huggingface.co/hexgrad/Kokoro-82M) |
| Piper | Local neural synthesis with a compact per-voice graph and an executable inference/phonemization stack. Voice terms vary, and every voice’s model card and graph would need review. | Deferred. [Piper upstream](https://github.com/OHF-Voice/piper1-gpl) |
| OneCore and SAPI | The Windows voice inventory and local playback provide English voices and avoid separate model redistribution. Voice naturalness depends on the installed packs. SAPI supplies compatibility through Microsoft-declared installed voice tokens. | OneCore primary and SAPI fallback. [Windows synthesis API](https://learn.microsoft.com/en-us/uwp/api/windows.media.speechsynthesis.speechsynthesizer) · [System.Speech synthesis API](https://learn.microsoft.com/en-us/dotnet/api/system.speech.synthesis.speechsynthesizer) |

The engine comparison uses build footprint and dependency structure. Comparative OCR accuracy, voice quality, latency and runtime RAM measurements remain pending on Windows.

## Data paths and trust boundaries

- Capture starts from the GUI and a selected window handle, owner ID and class. Screen reads require foreground status, visible client bounds and a second identity and bounds check. A snapshot is created only for selecting regions. Regular capture copies dialogue and optional speaker boxes. Foreground loss clears in-memory text display and stops speech. [Documented CopyFromScreen API](https://learn.microsoft.com/en-us/dotnet/api/system.drawing.graphics.copyfromscreen)
- One OCR loop runs at a time, at most one sample every 225 ms. The core uses a 32×16 brightness grid, a periodic retry and a configurable dwell plus confirmation. It forwards only normalized text and the assigned role to a five-item speech FIFO.
- The on-disk OCR model has a fixed path and byte length. SHA256 is checked on the memory buffer handed to the native engine. The engine uses single-block LSTM OCR with no config arguments. The build graph and PE import table lack the Tesseract debugging viewer and networking code.
- OneCore receives plain text and returns an in-memory speech stream. The app plays that stream locally. SAPI receives plain text and uses the default local output device. Game text is never interpreted as markup, a command or a URL. The queue runs at most one request at a time.
- Local profile JSON includes game window title, rectangles, character mapping, voice IDs and tuning parameters. Reads are size capped and reject unknown or duplicate fields and invalid settings. Saves use a temporary file and replacement. An exclusive user-local file handle prevents simultaneous editing by two app copies. The app records event summaries and timings in memory with a 120-entry cap.
- The app manifest requests the current user's privileges with UI access false. Registration is limited to three fixed hotkeys by opt-in, and a correction is accepted only while the selected game is foreground. No portrait content is captured during monitoring.

## Residual trust

Windows, the .NET framework and the installed speech inventory are trusted platform components. Generic framework assemblies contain networking, registry and native interop APIs. GameVoice has no reachable app path to a network service or registry modification. Runtime behavior and OS callbacks require Windows acceptance tracing. Treat the application folder as trusted executable content and compare hashes before launching an externally built bundle. The untrusted input boundary is game pixels, recognized strings and locally edited settings.
