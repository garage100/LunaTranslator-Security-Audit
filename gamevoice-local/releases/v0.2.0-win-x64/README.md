# GameVoice Local v0.2.0 for Windows x64

This ZIP contains the compiled Windows application. Setup obtains the pinned
Kokoro and OCR data, native speech libraries, and the official Microsoft
Desktop Runtime directly from their publishers. It assembles a portable
folder without a compiler, SDK, Python, administrator rights, or changes to
execution policy. The runtime comes from Microsoft and stays inside the
assembled folder.

1. Use Windows 11 x64. Check the ZIP's SHA256 against the release checksum
   before extracting the whole ZIP to a writable folder.
2. In 64-bit PowerShell, open the extracted folder and run:

~~~powershell
.\Setup-GameVoice.ps1
~~~

3. Open the new **GameVoice-Local** folder and double-click
   **Start-GameVoice.cmd**. It starts the compiled GameVoice.Local.exe with its
   private runtime. Start GameVoice through this launcher when moving the
   folder or running it on a machine without the .NET Desktop Runtime.

The first setup needs internet access and roughly 2 GB of free working
space. After setup, move or copy the assembled folder as a whole and use it
offline. Setup safely refuses to overwrite an existing folder. An optional
-Destination parameter selects another new folder with an existing parent.
An optional -Int8 switch assembles the smaller model variant.

On a Windows account with all PowerShell scopes unconfigured, the default
policy can block script files. From the extracted folder, paste the line
in SETUP-COMMAND.txt into interactive PowerShell in that case. It verifies
the setup script's SHA256 before invoking the same setup as an interactive
command. It exits if a PowerShell policy scope has been explicitly set.

Application and
setup behavior were verified on Linux with the exact Windows artifacts.
Windows launch, audio device output, and SAPI fallback still need Windows
acceptance testing.

See [REDISTRIBUTION.md](REDISTRIBUTION.md) for license terms, corresponding
source and the publisher identities. See [SETUP-LOCK.json](SETUP-LOCK.json)
for the exact publisher URLs and digests. The assembled folder contains a
SHA256SUMS.txt inventory.
