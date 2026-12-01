# Build GameVoice Local v0.2.0

Use a supported Windows 11 x64 machine and 64-bit PowerShell. Run from the GameVoice source directory, which contains scripts, Core, Desktop and Neural. The updated script acquires and verifies the SDK, compiler, NuGet packages, OCR dependencies, Kokoro archive, and Sherpa native payload. It checks individual extracted asset hashes, runs the core tests, builds the native OCR DLL, and writes a local portable ZIP and SHA256SUMS.txt. Python is unnecessary for this build.

~~~powershell
& .\scripts\Build.ps1 -Acquire
~~~

Use this command for a smaller framework-dependent package. It uses the official Microsoft .NET Desktop Runtime 10.0.15 x64 or a compatible serviced patch already installed on the Windows machine. Its package omits the bundled .NET runtime. The build still acquires and verifies its build-time SDK and runtime packs.

~~~powershell
& .\scripts\Build.ps1 -Acquire -FrameworkDependent
~~~

Use INT8 to trade lower memory and disk footprint for slower observed inference on the tested CPU.

~~~powershell
& .\scripts\Build.ps1 -Acquire -Int8
~~~

To rebuild offline, retain the verified files in .build\downloads and omit -Acquire, keeping the same variant switches. NuGet signature and revocation verification behavior depends on the Windows certificate store, cached data and connectivity.

~~~powershell
& .\scripts\Build.ps1
~~~

The script prints the bundle path and ZIP SHA256. Extract every file, keep the data folders intact, and launch GameVoice.Local.exe as your standard user. Preview a Kokoro voice and check Diagnostics before running a game. With a framework-dependent bundle, install the official Windows Desktop Runtime through Microsoft if needed.

The package is built for local use. Redistribution requires the license evidence and corresponding-source checks in [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md). [Build status](BUILD_STATUS.md)
