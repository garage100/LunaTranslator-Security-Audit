# Licenses and source notices

GameVoice-specific source files are licensed GPL-3.0-only. Corresponding source includes its project files, build procedure and the immutable upstream sources for statically linked dependencies. A distributor of an executable bundle should provide the corresponding source as required by GPLv3 and include the relevant notices with the bundle. The license text is in [LICENSES/GPL-3.0.txt](LICENSES/GPL-3.0.txt).

| Component | License and corresponding source |
|---|---|
| Tesseract 5.5.5 | Apache-2.0. [License text](LICENSES/Tesseract-Apache-2.0.txt) · [Pinned source](https://github.com/tesseract-ocr/tesseract/tree/4292f6890aa86ef64eba32090358f40f69dd6d28) |
| Leptonica 1.87.0 | BSD-2-Clause. [License text](LICENSES/Leptonica-BSD.txt) · [Pinned source](https://github.com/DanBloomberg/leptonica/tree/13275a278eb55b5746e33f95fbf5a2c8f604b3ab) |
| English fast model 4.1.0 | Apache-2.0. [License text](LICENSES/tessdata_fast-Apache-2.0.txt) · [Pinned source](https://github.com/tesseract-ocr/tessdata_fast/tree/65727574dfcd264acbb0c3e07860e4e9e9b22185) |
| LLVM-MinGW and statically linked C++ runtime | Apache-2.0 with LLVM exceptions and applicable MinGW/runtime notices. [License text](LICENSES/LLVM-MinGW.txt) · [Pinned LLVM source](https://github.com/llvm/llvm-project/tree/5b10d2d74929eae78912771222c9855af97496f4) · [Toolchain release](https://github.com/mstorsjo/llvm-mingw/releases/tag/20261117) |
| Microsoft .NET, WindowsDesktop, System.Speech | MIT and accompanying notices. [License text](LICENSES/DotNet-MIT.txt) · [Third-party notice text](LICENSES/DotNet-ThirdPartyNotices.txt) · [Pinned upstream](https://github.com/dotnet/dotnet/tree/8e0f8ed2312954727f8919d7d1c2f78b483b4ee7) |
| Microsoft.Windows.SDK.NET.Ref | Microsoft SDK terms, with the C#/WinRT project documenting its open-source projection runtime. A source-only distribution leaves acquisition with the builder. Review the SDK terms before distributing the projection binaries in a portable bundle. [Vendor license pointer](https://aka.ms/WinSDKLicenseURL) · [C#/WinRT source](https://github.com/microsoft/CsWinRT) |
| CMake and Ninja | Build-host tools only. Their archives and upstream source revisions are pinned in the lock. [CMake notices](https://github.com/Kitware/CMake/blob/2803b0fd98c2b0e000d36ef834cf5c2d4992e653/Copyright.txt) · [Ninja license](https://github.com/ninja-build/ninja/blob/3441b633c2fe2c494e958780ba0f4227b1327634/COPYING) |
| Windows voices and system runtime | Windows and voice-vendor terms. Users obtain Windows voices from their Windows installation and servicing channels. No voice weights are redistributed. |
