# SPDX-License-Identifier: GPL-3.0-only
[CmdletBinding()]
param(
    [string]$Destination,
    [switch]$Int8,
    [string]$CacheDirectory,
    [string]$PackageDirectory = $PSScriptRoot
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$windowsHost = [Environment]::OSVersion.Platform -eq [PlatformID]::Win32NT
if ($windowsHost -and ((-not [Environment]::Is64BitProcess) -or $env:PROCESSOR_ARCHITECTURE -ne 'AMD64')) {
    throw 'Open 64-bit PowerShell on Windows x64.'
}

if (!$PackageDirectory) { throw 'Run setup from the extracted bootstrap package.' }
$packageRoot = [IO.Path]::GetFullPath($PackageDirectory)
if (!$Destination) { $Destination = Join-Path $packageRoot 'GameVoice-Local' }
$manifest = Get-Content -LiteralPath (Join-Path $packageRoot 'SETUP-LOCK.json') -Raw | ConvertFrom-Json
$pins = Get-Content -LiteralPath (Join-Path $packageRoot 'ASSET-HASHES.json') -Raw | ConvertFrom-Json
$destinationPath = [IO.Path]::GetFullPath($Destination)
if (Test-Path -LiteralPath $destinationPath) { throw "Destination already exists. Use a new folder: $destinationPath" }
$parent = Split-Path -Parent $destinationPath
if (!$parent -or !(Test-Path -LiteralPath $parent -PathType Container)) { throw 'The destination parent folder must exist.' }
$work = Join-Path $parent ('.gamevoice-setup-' + [Guid]::NewGuid().ToString('N'))
$stage = Join-Path $work 'app'
$downloads = Join-Path $work 'downloads'
$variant = if ($Int8) { 'int8' } else { 'fp32' }

function Get-LocalPath([string]$Root, [string]$Relative) {
    if ([IO.Path]::IsPathRooted($Relative)) { throw "Unexpected rooted asset path: $Relative" }
    $base = [IO.Path]::GetFullPath($Root).TrimEnd([IO.Path]::DirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
    $path = [IO.Path]::GetFullPath((Join-Path $base $Relative))
    if (!$path.StartsWith($base, [StringComparison]::Ordinal)) { throw "Asset path escapes its folder: $Relative" }
    return $path
}

function Assert-File($Pin, [string]$Path) {
    if (!(Test-Path -LiteralPath $Path -PathType Leaf)) { throw "Missing file: $Path" }
    $file = Get-Item -LiteralPath $Path -Force
    if (($file.Attributes -band [IO.FileAttributes]::ReparsePoint) -or $file.Length -ne $Pin.bytes) {
        throw "Unexpected file type or size: $Path"
    }
    if ((Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash -ne $Pin.sha256) { throw "SHA256 mismatch: $Path" }
}

function Get-PublisherFile($Pin) {
    $cached = if ($CacheDirectory) { Get-LocalPath ([IO.Path]::GetFullPath($CacheDirectory)) $Pin.file } else { $null }
    if ($cached -and (Test-Path -LiteralPath $cached)) {
        $out = $cached
        Write-Host "Checking cached $($Pin.file)"
    } else {
        $uri = [Uri]$Pin.url
        if ($uri.Scheme -ne 'https' -or $uri.Host -notin @('github.com','raw.githubusercontent.com','builds.dotnet.microsoft.com')) {
            throw "Unexpected publisher URL: $uri"
        }
        $out = Get-LocalPath $downloads $Pin.file
        Write-Host "Downloading $($Pin.file)"
        Invoke-WebRequest -Uri $uri -UseBasicParsing -MaximumRedirection 5 -OutFile $out
    }
    Assert-File $Pin $out
    if ($Pin.sha512 -and (Get-FileHash -LiteralPath $out -Algorithm SHA512).Hash -ne $Pin.sha512) {
        throw "Publisher SHA512 mismatch: $out"
    }
    return $out
}

function Copy-PinnedFile($Pin, [string]$From, [string]$To) {
    Assert-File $Pin $From
    [void][IO.Directory]::CreateDirectory((Split-Path -Parent $To))
    Copy-Item -LiteralPath $From -Destination $To
}

function Expand-VerifiedTar([string]$Archive, [string]$Output) {
    [void][IO.Directory]::CreateDirectory($Output)
    $tar = if ($windowsHost) { Join-Path ([Environment]::SystemDirectory) 'tar.exe' } else { '/usr/bin/tar' }
    if (!(Test-Path -LiteralPath $tar -PathType Leaf)) { throw 'The platform archive utility is unavailable.' }
    & $tar '-xjf' $Archive '-C' $Output
    if ($LASTEXITCODE -ne 0) { throw "Could not extract verified archive: $Archive" }
}

try {
    [void][IO.Directory]::CreateDirectory($stage)
    [void][IO.Directory]::CreateDirectory($downloads)

    foreach ($item in $manifest.payload) {
        Copy-PinnedFile $item (Get-LocalPath $packageRoot $item.path) (Get-LocalPath $stage $item.destination)
    }

    $corePin = $manifest.downloads | Where-Object { $_.kind -eq 'dotnet-core' }
    $desktopPin = $manifest.downloads | Where-Object { $_.kind -eq 'dotnet-desktop' }
    $dotnet = Join-Path $stage 'dotnet'
    $desktopStage = Join-Path $work 'desktop'
    $coreZip = Get-PublisherFile $corePin
    $desktopZip = Get-PublisherFile $desktopPin
    Expand-Archive -LiteralPath $coreZip -DestinationPath $dotnet
    Expand-Archive -LiteralPath $desktopZip -DestinationPath $desktopStage
    $framework = Get-LocalPath $desktopStage 'shared/Microsoft.WindowsDesktop.App'
    [IO.Directory]::Move($framework, (Get-LocalPath $dotnet 'shared/Microsoft.WindowsDesktop.App'))
    $desktopNotices = Join-Path $dotnet 'WindowsDesktop-Notices'
    [void][IO.Directory]::CreateDirectory($desktopNotices)
    Get-ChildItem -LiteralPath $desktopStage -File | ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination $desktopNotices }
    foreach ($runtimePath in $manifest.runtimeFiles) {
        if (!(Test-Path -LiteralPath (Get-LocalPath $dotnet $runtimePath) -PathType Leaf)) { throw "Incomplete private Desktop Runtime: $runtimePath" }
    }

    $ocr = $manifest.downloads | Where-Object { $_.kind -eq 'ocr' }
    $ocrFile = Get-PublisherFile $ocr
    Copy-PinnedFile $ocr $ocrFile (Get-LocalPath $stage 'models/eng.traineddata')

    $sherpa = $manifest.downloads | Where-Object { $_.kind -eq 'sherpa' }
    $sherpaRoot = Join-Path $work 'sherpa'
    $sherpaArchive = Get-PublisherFile $sherpa
    Expand-VerifiedTar $sherpaArchive $sherpaRoot
    $sherpaLib = Get-LocalPath $sherpaRoot $sherpa.subdirectory
    foreach ($item in $pins | Where-Object { $_.Path.StartsWith('native/win-x64/') }) {
        $name = Split-Path -Leaf $item.Path
        Copy-PinnedFile $item (Get-LocalPath $sherpaLib $name) (Get-LocalPath $stage $item.Path)
    }

    $model = $manifest.downloads | Where-Object { $_.kind -eq $variant }
    $modelRoot = Join-Path $work 'models'
    $modelArchive = Get-PublisherFile $model
    Expand-VerifiedTar $modelArchive $modelRoot
    $modelFiles = Get-LocalPath $modelRoot $model.subdirectory
    foreach ($item in $pins | Where-Object { $_.Path.StartsWith('kokoro/') }) {
        $relative = $item.Path.Substring('kokoro/'.Length)
        if ($relative -in @('model.onnx','model.int8.onnx') -and $relative -ne $model.modelFile) { continue }
        Copy-PinnedFile $item (Get-LocalPath $modelFiles $relative) (Get-LocalPath $stage $item.Path)
    }
    Copy-Item -LiteralPath (Get-LocalPath $modelFiles 'LICENSE') -Destination (Get-LocalPath $stage 'LICENSES/Kokoro-Upstream-LICENSE.txt')

    $stagePrefix = $stage + [IO.Path]::DirectorySeparatorChar
    Get-ChildItem -LiteralPath $stage -Recurse -File -Force | Sort-Object FullName | ForEach-Object {
        $relative = $_.FullName.Substring($stagePrefix.Length).Replace('\','/')
        '{0}  {1}' -f (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant(), $relative
    } | Set-Content -LiteralPath (Join-Path $stage 'SHA256SUMS.txt') -Encoding ASCII

    [IO.Directory]::Move($stage, $destinationPath)
    Write-Host "Setup complete. Start GameVoice with: $(Join-Path $destinationPath 'Start-GameVoice.cmd')"
}
finally {
    if (Test-Path -LiteralPath $work) { Remove-Item -LiteralPath $work -Recurse -Force }
}
