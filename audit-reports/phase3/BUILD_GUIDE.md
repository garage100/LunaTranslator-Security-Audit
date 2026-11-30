# Build GameVoice Local for Windows x64

Use a supported, patched, 64-bit Windows 11 machine and 64-bit PowerShell. Work from the GameVoice source directory, which contains global.json, scripts, Desktop, Native, Core and Tests. Extract the source into a local directory you control. The resulting folder contains a self-contained .NET runtime. Windows supplies its UCRT and installed voices.

## Acquire and verify inputs

Run the reviewed build script with the explicit acquisition switch if the build inputs are missing. The script checks the pinned SHA256 before opening archives or invoking tools, requires the expected Microsoft NuGet author certificates, restores from a local feed and compiles only the reduced project. The initial acquisition reaches Microsoft, NuGet and GitHub, with GitHub redirecting release assets to its release-asset CDN. NuGet can use certificate revocation endpoints for signature validation. [DEPENDENCY_LOCK.json](DEPENDENCY_LOCK.json) · [MODEL_MANIFEST.json](MODEL_MANIFEST.json)

~~~powershell
& .\scripts\Build.ps1 -Acquire
~~~

For an offline rebuild, first transfer or retain the Windows archives, six NuGet packages and one traineddata file under .build\downloads, using the filenames in the two manifests. Then run the same build with acquisition omitted. Offline restore reads its package content from the verified local feed. Revocation checks require previously cached responses or access to the certificate authority. Record any warnings in acceptance results.

~~~powershell
& .\scripts\Build.ps1
~~~

Use a fresh work root for an independent run with its own input cache. Each build creates a separate build and publish directory even when the verified download cache is reused.

~~~powershell
& .\scripts\Build.ps1 -WorkRoot C:\GameVoiceBuild -Acquire -Jobs 3
~~~

## Stages and expected output

1. Verify each archive, package and model against the manifests. Unpack the SDK, LLVM-MinGW, CMake, Ninja, Tesseract and Leptonica into a fresh run directory.
2. Build the static Leptonica library with file codecs disabled. Compile Tesseract LSTM-only and statically link it with Leptonica and the narrowed C++ bridge. The script rejects the native DLL if its architecture, imports or expected bridge exports fail the gate.
3. Run the seven core tests and restore the desktop project in locked mode. Cross-project references stay inside the GameVoice directory.
4. Publish the Windows x64 app as a directory. Place the native DLL, exact traineddata model and license material in that directory. Generate SHA256SUMS.txt and print the bundle directory.

The script does not run the built GUI. Follow the acceptance rows in [SECURITY_VERIFICATION.md](SECURITY_VERIFICATION.md) on Windows. A verifier can compare two bundle manifests made from the same commit and host toolchain. Reproducibility observations and their scope are in [BUILD_STATUS.md](BUILD_STATUS.md).

## Portable packaging

Keep the full folder printed by the script. Run GameVoice.Local.exe directly after extracting it on Windows, and use the application’s **Diagnostics → Check local OCR** and **Voices → Preview voice** controls to verify the local engines. For a local ZIP, while still in the source directory, use:

~~~powershell
$bundle = (Get-ChildItem -Path .\.build\*\GameVoice-Local-win-x64\SHA256SUMS.txt | Sort-Object LastWriteTimeUtc -Descending | Select-Object -First 1).Directory.FullName
Compress-Archive -LiteralPath $bundle -DestinationPath .\GameVoice-Local-win-x64.zip
Get-FileHash -LiteralPath .\GameVoice-Local-win-x64.zip -Algorithm SHA256
~~~

ZIP metadata can vary with the packaging host and time. The file hashes in SHA256SUMS.txt are the comparison point for reproducibility. Redistributors must include corresponding GPL source and applicable notices and satisfy the Microsoft SDK redistribution terms. This repository publishes source and reports.
