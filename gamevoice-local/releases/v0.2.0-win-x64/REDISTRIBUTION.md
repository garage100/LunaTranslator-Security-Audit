# GameVoice Local v0.2.0 distribution evidence

This release distributes the already-built framework-dependent GameVoice
application and the setup source. Setup obtains the required upstream
runtime and asset archives directly, verifies their hashes, and assembles
the portable application. No compiler is involved. The application
binaries are from GameVoice commit e9e08f8835e3ddc8d6018620b456cb8157644ffc.

## Existing complete bundle

GPLv3 allows redistribution subject to its conditions. For distribution
under section 6(d), provide equivalent access to the complete corresponding
source and clear directions beside the object code. The issue with the
previous 668-file bundle is evidence for its exact binary and data
dependencies.

| Bundled in the complete build | Evidence and decision |
|---|---|
| GameVoice and OCR bridge | The exact app source, build recipes, and matching source archives for the Tesseract and Leptonica code linked into the bridge are available with this release. The OCR implementation came from the reduced GameVoice source. No original LunaTranslator binaries enter this deliverable. |
| Sherpa 1.13.8, Piper Phonemize and eSpeak executable code | The Sherpa Windows workflow and its CMake recipes specify the release configuration and pin the Piper fork to f3ff95afc03640bc1399e113e83361192a2fafb4 and eSpeak to ed530aa113046142eb5115cf2fc9157854d0ffe1. Sherpa source is Apache-2.0, Piper is MIT, and the eSpeak implementation uses GPL terms. The upstream binaries are obtained directly in setup. |
| eSpeak compiled pronunciation data | Sherpa's export workflow copies the standalone espeak-ng-data.tar.bz2 into Kokoro v1.0. All 355 bundled files matched the independent archive byte for byte. That archive is asset 137962970, last updated 2023-11-29, 7,252,012 bytes, SHA256 4135ccf82e1f40613491c0874d4945ae9e9c7840933d8e25a6f9e003d9ebf533. Its contents provide no source revision or build record for those data. The source pin of the Sherpa inference library does not identify the source of this older standalone data archive. Its precise corresponding-source mapping remains open. |
| Original Apache-2.0 Kokoro and Sherpa ONNX export | Hexgrad identifies its model weights as Apache-2.0. The Sherpa archives contain the exported graph, float voice bank, token data and the separately sourced eSpeak data. Setup takes the same checked FP32 or INT8 archive byte for byte. The release ZIP contains no model file. |
| ONNX Runtime 1.28.2 | The Windows DLL matches the separately acquired static CRT ONNX Runtime build referenced by Sherpa's CMake. Its MIT and third-party notices are in that producer archive. Setup receives the same DLL and provider files in the unmodified Sherpa archive. |
| Self-contained Windows .NET files | Microsoft's Windows licensing inventory identifies separate .NET Library License terms for coreclr.dll and Microsoft.DiaSymReader.Native.amd64.dll. It also identifies SDK terms for D3DCompiler_47_cor3.dll in the Desktop Runtime. A purported MIT grant for the entire set would be overbroad. Setup obtains the official runtime ZIPs directly from Microsoft. |
| Microsoft Windows SDK projection | The current WinMM/SAPI app already removed the projection and its DLLs. Neither appears in the public app payload or in the assembled GameVoice application files. |

The complete preassembled ZIP is therefore still held. The public ZIP
contains the files cleared below. The publisher-download path satisfies
the release without relying on an unverified grant or changing inference.

## Public app files and their source

- **Core.dll, Neural.dll, GameVoice.Local.dll and the app's JSON metadata**
  correspond to the exact GPL-3.0 GameVoice source and locked project files
  in the corresponding-source ZIP.
- **GameVoice.Ocr.dll** corresponds to the original GameVoice native bridge
  and static Tesseract 5.5.5 and Leptonica 1.87.0 sources. The matching source
  archives are included. The build uses upstream LLVM-MinGW. Its Apache-2.0
  with LLVM exception terms and MinGW notices are reproduced. The source
  bundle gives immutable compiler-runtime source and toolchain references.
- **GameVoice.Local.exe** is the framework-dependent .NET apphost with the
  app filename and resources written by the original .NET publish.
  Its executable .text section matched the independently verified
  Microsoft 10.0.15 host pack. Microsoft's licensing inventory treats the
  apphost under MIT. The MIT license and third-party notices are included.
- **System.Speech.dll** matches the Windows runtime member of Microsoft's
  System.Speech 10.0.15 NuGet package byte for byte. The package licenses this
  assembly under MIT. The license and notices are included. Installed
  SAPI voices themselves are Windows components and are absent from the ZIP.
- **Setup-GameVoice.ps1 and Start-GameVoice.cmd** are provided in their
  editable form under the GameVoice GPL-3.0 license.

The companion corresponding-source archive is offered in this same GitHub
release directory at no charge. Its README gives the source identity,
build commands, and upstream source links. The five publisher downloads
used by default are identified by exact SHA256 and byte length in
SETUP-LOCK.json. The two Microsoft archives also have their publisher
SHA512 values. ASSET-HASHES.json gives the per-file pins for the neural
libraries, model and pronunciation files copied out of the archives.

## Sherpa 2.0.3 assessment

Issue #3731 explains the removal of Piper and eSpeak, the lexicon or
external-phoneme alternatives, and the risk of skipping words absent from
a dictionary. Issue #4002 confirms that version 2 no longer needs the
eSpeak data, but does not establish the historical source of the older
archive. The 2.0.3 C API and Kokoro implementation accept lexicons or
pre-phonemized inputs. The existing application supplies a live English
G2P path with separate American and British pronunciation. Switching to
a lexicon would change handling of game character names and other unseen
words, despite retaining the 28 preset voice embeddings.

Migration was unnecessary for this distribution, so the original
Sherpa 1.13.8 binary, 28 tested voices, and previous performance and
regression results remain applicable to the same app. No 2.0.3 audio
quality or performance result is claimed.

## Primary sources

- [GNU GPL v3, including section 6(d)](https://www.gnu.org/licenses/gpl-3.0.html#section6)
- [Original LunaTranslator repository and license](https://github.com/HIllya51/LunaTranslator)
- [Sherpa Windows release workflow at the pinned revision](https://github.com/k2-fsa/sherpa-onnx/blob/11afbd009a7f8c08f4bcf2fc1b265d0df4670fbf/.github/workflows/windows-x64.yaml)
- [Sherpa Piper source and checksum recipe](https://github.com/k2-fsa/sherpa-onnx/blob/11afbd009a7f8c08f4bcf2fc1b265d0df4670fbf/cmake/piper-phonemize.cmake)
- [Sherpa eSpeak source and checksum recipe](https://github.com/k2-fsa/sherpa-onnx/blob/11afbd009a7f8c08f4bcf2fc1b265d0df4670fbf/cmake/espeak-ng-for-piper.cmake)
- [Sherpa Kokoro export and packaging workflow](https://github.com/k2-fsa/sherpa-onnx/blob/38016c6e0622e90bf417c35e8b47e0eb805af417/.github/workflows/export-kokoro.yaml)
- [Sherpa removal issue #3731](https://github.com/k2-fsa/sherpa-onnx/issues/3731)
- [Sherpa provenance issue #4002](https://github.com/k2-fsa/sherpa-onnx/issues/4002)
- [Sherpa 2.0.3 Kokoro implementation](https://github.com/k2-fsa/sherpa-onnx/blob/38016c6e0622e90bf417c35e8b47e0eb805af417/sherpa-onnx/csrc/offline-tts-kokoro-impl.h)
- [eSpeak NG source and GPL license](https://github.com/espeak-ng/espeak-ng)
- [Original Kokoro model card and license](https://huggingface.co/hexgrad/Kokoro-82M/tree/f3ff3571791e39611d31c381e3a41a3af07b4987)
- [ONNX Runtime upstream](https://github.com/microsoft/onnxruntime)
- [Windows ONNX Runtime static CRT build recipe](https://github.com/csukuangfj/onnxruntime-libs/blob/5cc3d2e84d9eade2562cf29a93fa3a520a75ca57/.github/workflows/windows-x64.yaml)
- [Microsoft .NET Windows license information](https://github.com/dotnet/core/blob/main/license-information-windows.md)
- [Microsoft System.Speech NuGet package](https://www.nuget.org/packages/System.Speech/10.0.15)
