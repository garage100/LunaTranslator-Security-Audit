# Corresponding source for GameVoice Local v0.2.0

The release ships compiled GameVoice binaries and uses publisher downloads
for the runtime and model assets. The gamevoice-local directory here matches
the existing v0.2.0 app source at e9e08f8835e3ddc8d6018620b456cb8157644ffc.
The directory contains the managed projects, the native OCR bridge,
locked input identities, tests and the build procedure. The delivery
directory contains the new editable setup, launcher and release lock.

The upstream directory contains the matching Tesseract 5.5.5 and Leptonica
1.87.0 build sources and the LLVM-MinGW build recipes. The three optional
Leptonica test-only fuzz seed archives are excluded. These archives do not
enter the shipped OCR bridge. The full canonical publisher snapshots used
by the automated builder are pinned in DEPENDENCY_LOCK.json.
The original toolchain and runtime sources remain available from the
upstream publishers. The GameVoice source package includes the required
copyright and license texts.

To rebuild for verification, open the gamevoice-local directory in
64-bit PowerShell on Windows x64 and run:

~~~powershell
.\scripts\Build.ps1 -Acquire -FrameworkDependent
~~~

Building is optional. The release ZIP already contains the compiled
application. The build uses the original toolchain and pinned input
configuration. Windows and Linux cross-build outputs can differ.

### Immutable source locations

- [Exact GameVoice source commit](https://github.com/garage100/LunaTranslator-Security-Audit/tree/e9e08f8835e3ddc8d6018620b456cb8157644ffc/gamevoice-local)
- [Tesseract 5.5.5 source](https://codeload.github.com/tesseract-ocr/tesseract/zip/4292f6890aa86ef64eba32090358f40f69dd6d28)
- [Leptonica 1.87.0 source](https://codeload.github.com/DanBloomberg/leptonica/zip/13275a278eb55b5746e33f95fbf5a2c8f604b3ab)
- [LLVM-MinGW 20261117 build recipes](https://codeload.github.com/mstorsjo/llvm-mingw/zip/61b12e9bd8bdcc4acf15001fdb0bee1f056be50d)
- [LLVM compiler runtime and libc++ source](https://github.com/llvm/llvm-project/tree/5b10d2d74929eae78912771222c9855af97496f4)
- [MinGW-w64 source](https://github.com/mingw-w64/mingw-w64/tree/41eb042358a52011b35350392130dcdc94a8ead8)
- [Microsoft apphost and System.Speech source](https://github.com/dotnet/dotnet/tree/8e0f8ed2312954727f8919d7d1c2f78b483b4ee7)

Read delivery/REDISTRIBUTION.md for license evidence and the relationship
between the distributed app components and the assets acquired directly
during setup.
