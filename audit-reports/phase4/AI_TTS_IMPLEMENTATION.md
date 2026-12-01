# GameVoice Local v0.2.0 neural speech

## Engine selection

| Option | Evaluation |
|---|---|
| Sherpa-ONNX 1.13.8 with Kokoro v1.0 | Selected. Its x64 C API loads the exported model, an indexed binary voice bank, token IDs, and offline eSpeak data. It supports a language override per request and progress cancellation between sentence batches. The same GameVoice C# binding generated audio on Linux and compiled into the Windows app. |
| Official Sherpa C# NuGet | The pinned source wrappers are available under scripts/dotnet. The native binding uses the same public C API and limits the loaded Windows library set to the checked C API and ONNX Runtime files. Model filename, voice ID, CPU provider, resolver, and telemetry controls are owned by the application. |
| Sherpa-ONNX 2.0.3 | Inspected as an alternative. Its Kokoro source expects a lexicon or pre-phonemized text, changing the English G2P path. The selected version provides a working pinned eSpeak frontend directly. |
| ONNX Community Kokoro export | The independent Apache-2.0 export provides several ONNX precisions, a tokenizer and per-voice binary blobs. It needs a separate verified phonemizer and a different voice format. The pinned weight URL returned HTTP 403 in this environment. It was evaluated from its repository metadata and was excluded from inference and from the build. |
| Original Hexgrad Kokoro 82M | Model and voice provenance. The application receives the verified ONNX export and float voice bank. It creates no PyTorch, Python, or checkpoint deserialization dependency. |

[Hexgrad model](https://huggingface.co/hexgrad/Kokoro-82M/tree/f3ff3571791e39611d31c381e3a41a3af07b4987) · [Sherpa C API and C# source](https://github.com/k2-fsa/sherpa-onnx/tree/11afbd009a7f8c08f4bcf2fc1b265d0df4670fbf) · [Sherpa Kokoro documentation](https://k2-fsa.github.io/sherpa/onnx/tts/pretrained_models/kokoro.html) · [Independent export](https://huggingface.co/onnx-community/Kokoro-82M-v1.0-ONNX/tree/1939ad2a8e416c0acfeecc08a694d14ef25f2231)

## Runtime behavior

- The speech worker opens and validates one model session on its first request. It reuses the session and replaces it when the CPU thread setting changes. New profiles use two threads and interrupt on a newly stabilized line.
- Each character can select a fixed voice preset from the 28 English entries, independently override speed and volume, and preview custom text. Alias matching applies the same mapping. Narrator and unknown speaker defaults are separate. The optional hotkeys assign the selected role preset directly to the last recognized character and replay the line.
- Version 1 profiles retain capture regions, names, aliases, roles, tuning, hotkeys, and legacy voice IDs. The first version 2 save preserves those IDs in LegacyVoices. Old OneCore IDs remain in data for continuity, and installed SAPI IDs can still be used as fallbacks.
- The queue remains bounded. A new stable line replaces a waiting line. Sustained blank dialogue, focus loss, profile change and monitoring stop cancel active speech. The native callback checks cancellation between sentence batches, and any cancelled PCM is rejected before playback.
- Windows playback passes mono 24 kHz, 16-bit PCM to WinMM and waits on driver completion off the UI thread. On interruption it resets the output device. A supported engine or audio error reports a visible message before trying an installed Microsoft English SAPI voice. Cancellation does not start fallback.
- The Sherpa request uses only bounded plain text, a fixed voice ID, settings within known ranges, and a fixed American or British eSpeak language selector. No reference audio, custom styles, arbitrary model URI, or plug-in is exposed.

The default FP32 model was both faster and the full-precision option on the tested CPU. INT8 is an explicit build option for cases where storage or working set is more important. [Performance measurements](PERFORMANCE_BENCHMARK.md)
