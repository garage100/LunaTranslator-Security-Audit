# SPDX-License-Identifier: GPL-3.0-only
[CmdletBinding()]
param([switch]$Acquire, [string]$WorkRoot = (Join-Path $PSScriptRoot '..\.build'), [ValidateRange(1,32)][int]$Jobs = 3)

$ErrorActionPreference = 'Stop'
if ($env:OS -ne 'Windows_NT' -or $env:PROCESSOR_ARCHITECTURE -ne 'AMD64' -or ![Environment]::Is64BitProcess) { throw 'This procedure requires Windows x64.' }
$ProgressPreference = 'SilentlyContinue'
$source = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$work = [IO.Path]::GetFullPath($WorkRoot)
$downloads = Join-Path $work 'downloads'
$runRoot = Join-Path $work ([Guid]::NewGuid().ToString('N'))
New-Item -Type Directory -Force -Path $downloads,$runRoot | Out-Null
$lock = Get-Content -LiteralPath (Join-Path $source 'DEPENDENCY_LOCK.json') -Raw | ConvertFrom-Json
$model = (Get-Content -LiteralPath (Join-Path $source 'MODEL_MANIFEST.json') -Raw | ConvertFrom-Json).models[0]

function Invoke-Checked([string]$Program, [string[]]$Arguments) {
    & $Program @Arguments
    if ($LASTEXITCODE -ne 0) { throw "$Program exited with status $LASTEXITCODE." }
}
function Get-VerifiedInput($InputSpec, [string]$Name) {
    $path = Join-Path $downloads $Name
    if (!(Test-Path -LiteralPath $path -PathType Leaf)) {
        if (!$Acquire) { throw "Missing $Name. Place the pinned input in $downloads or use -Acquire." }
        $uri = [Uri]$InputSpec.source
        if ($uri.Scheme -ne 'https' -or $uri.Host -notin @('builds.dotnet.microsoft.com','api.nuget.org','github.com','codeload.github.com','raw.githubusercontent.com')) { throw 'Unexpected build input source.' }
        $partial = Join-Path $runRoot ($Name + '.partial')
        Invoke-WebRequest -Uri $uri -UseBasicParsing -OutFile $partial
        if ((Get-FileHash -LiteralPath $partial -Algorithm SHA256).Hash -ne $InputSpec.sha256) { throw "SHA256 mismatch for $Name." }
        Move-Item -LiteralPath $partial -Destination $path
    }
    if ((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $InputSpec.sha256) { throw "SHA256 mismatch for $Name." }
    return $path
}
function Unpack([string]$Name, [string]$Destination) {
    $entry = $lock.inputs | Where-Object { $_.file -eq $Name }
    if (!$entry) { throw "Unknown build input $Name." }
    $archive = Get-VerifiedInput $entry $Name
    Expand-Archive -LiteralPath $archive -DestinationPath (Join-Path $runRoot $Destination)
}
function Posix([string]$PathValue) { return $PathValue.Replace('\','/') }

Unpack 'sdk-win.zip' 'sdk'
Unpack 'llvm-win.zip' 'llvm'
Unpack 'cmake-win.zip' 'cmake'
Unpack 'ninja-win.zip' 'ninja'
Unpack 'tesseract-source.zip' 'source'
Unpack 'leptonica-source.zip' 'source'
$modelFile = Get-VerifiedInput $model 'eng.traineddata'
$dotnet = Join-Path $runRoot 'sdk\dotnet.exe'
$llvm = Join-Path $runRoot 'llvm\llvm-mingw-20261117-ucrt-x86_64\bin'
$cmake = Join-Path $runRoot 'cmake\cmake-4.5.1-windows-x86_64\bin\cmake.exe'
$ninja = Join-Path $runRoot 'ninja\ninja.exe'
$feed = Join-Path $runRoot 'feed'
New-Item -Type Directory -Path $feed | Out-Null
foreach ($entry in $lock.inputs | Where-Object { $_.role -eq 'nuget' }) {
    Copy-Item -LiteralPath (Get-VerifiedInput $entry $entry.file) -Destination $feed
}

$env:DOTNET_CLI_HOME = Join-Path $runRoot 'dotnet-home'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_NOLOGO = '1'
$env:NUGET_PACKAGES = Join-Path $runRoot 'nuget-cache'
$env:SOURCE_DATE_EPOCH = '1795996800'
$config = Join-Path $runRoot 'NuGet.Config'
$configXml = [xml](Get-Content -LiteralPath (Join-Path $source 'NuGet.Config') -Raw)
$feedElement = $configXml.CreateElement('add')
$feedElement.SetAttribute('key', 'verified')
$feedElement.SetAttribute('value', $feed)
[void]$configXml.configuration.packageSources.AppendChild($feedElement)
$configXml.Save($config)

$lept = Join-Path $runRoot 'source\leptonica-13275a278eb55b5746e33f95fbf5a2c8f604b3ab'
$tess = Join-Path $runRoot 'source\tesseract-4292f6890aa86ef64eba32090358f40f69dd6d28'
$leptBuild = Join-Path $runRoot 'lept-build'
$leptInstall = Join-Path $runRoot 'lept-install'
$native = Join-Path $runRoot 'native'
$clang = Posix (Join-Path $llvm 'x86_64-w64-mingw32-clang.exe')
$clangxx = Posix (Join-Path $llvm 'x86_64-w64-mingw32-clang++.exe')
$ninja = Posix $ninja
$mapInput = Posix (Join-Path $runRoot 'source')
$mapRun = Posix $runRoot
$mapSource = Posix $source
$maps = '-ffile-prefix-map="' + $mapInput + '"=/_/inputs -ffile-prefix-map="' + $mapRun + '"=/_/native -ffile-prefix-map="' + $mapSource + '"=/_/gamevoice'
$flagsFile = Join-Path $runRoot 'PrefixMap.cmake'
@("set(CMAKE_C_FLAGS_INIT [==[-O2 -ffunction-sections -fdata-sections $maps]==])","set(CMAKE_CXX_FLAGS_INIT [==[$maps]==])") | Set-Content -LiteralPath $flagsFile -Encoding UTF8
$base = @('-G','Ninja','-DCMAKE_BUILD_TYPE=Release','-DCMAKE_SYSTEM_NAME=Windows','-DCMAKE_SYSTEM_PROCESSOR=AMD64',"-DCMAKE_TOOLCHAIN_FILE=$flagsFile","-DCMAKE_C_COMPILER=$clang","-DCMAKE_CXX_COMPILER=$clangxx",'-DCMAKE_C_COMPILER_TARGET=x86_64-w64-windows-gnu','-DCMAKE_CXX_COMPILER_TARGET=x86_64-w64-windows-gnu',"-DCMAKE_MAKE_PROGRAM=$ninja",'-DCMAKE_POLICY_VERSION_MINIMUM=3.10','-DCMAKE_FIND_USE_PACKAGE_REGISTRY=OFF','-DCMAKE_FIND_USE_SYSTEM_PACKAGE_REGISTRY=OFF','-DCMAKE_DISABLE_FIND_PACKAGE_PkgConfig=ON')
$leptOptions = @('-DBUILD_SHARED_LIBS=OFF','-DBUILD_PROG=OFF','-DSW_BUILD=OFF','-DENABLE_ZLIB=OFF','-DENABLE_PNG=OFF','-DENABLE_GIF=OFF','-DENABLE_JPEG=OFF','-DENABLE_TIFF=OFF','-DENABLE_WEBP=OFF','-DENABLE_OPENJPEG=OFF',"-DCMAKE_INSTALL_PREFIX=$leptInstall")
Invoke-Checked $cmake (@('-S',$lept,'-B',$leptBuild) + $base + $leptOptions)
Invoke-Checked $cmake @('--build',$leptBuild,'--target','install','--parallel',"$Jobs")
# No TIFF was compiled into Leptonica. Supply its probe result for cross-target CMake.
$nativeOptions = @('-DLEPT_TIFF_RESULT=1',"-DTESSERACT_SOURCE=$tess","-DLeptonica_DIR=$leptInstall/lib/cmake/leptonica")
Invoke-Checked $cmake (@('-S',(Join-Path $source 'Native'),'-B',$native) + $base + $nativeOptions)
Invoke-Checked $cmake @('--build',$native,'--target','GameVoice.Ocr','--parallel',"$Jobs")
$nativeDll = Join-Path $native 'GameVoice.Ocr.dll'
$reader = Join-Path $llvm 'llvm-readobj.exe'
$stats = & $reader --file-headers --coff-imports --coff-exports $nativeDll
if ($LASTEXITCODE -ne 0 -or ($stats -join " ") -notmatch 'IMAGE_FILE_MACHINE_AMD64' -or ($stats -join " ") -match '(?i)ws2_32\.dll|winhttp\.dll|wininet\.dll|CreateProcess|ShellExecute|WriteProcessMemory|VirtualAllocEx|RegSetValue|CreateRemoteThread') { throw 'Native OCR failed the x64 import gate.' }
$expected = @('gv_close','gv_create','gv_read')
$exports = [regex]::Matches(($stats -join "`n"), '(?m)^Export \{\s+Ordinal: \d+\s+Name: (\S+)')
$actual = @($exports | ForEach-Object { $_.Groups[1].Value } | Sort-Object)
if (($actual -join ',') -ne ($expected -join ',')) { throw 'Native OCR exports changed.' }

Push-Location -LiteralPath $source
try {
    if ((& $dotnet --version) -ne $lock.sdkVersion) { throw 'SDK version does not match global.json.' }
    Invoke-Checked $dotnet @('restore','Tests/Tests.csproj','--locked-mode','--configfile',$config)
    Invoke-Checked $dotnet @('run','--project','Tests/Tests.csproj','--no-restore','-c','Release','--disable-build-servers')
    Invoke-Checked $dotnet @('restore','Desktop/Desktop.csproj','--locked-mode','--configfile',$config)
    $bundle = Join-Path $runRoot 'GameVoice-Local-win-x64'
    Invoke-Checked $dotnet @('publish','Desktop/Desktop.csproj','--no-restore','-c','Release','-o',$bundle,'--disable-build-servers')
}
finally { Pop-Location }
Copy-Item -LiteralPath $nativeDll -Destination $bundle
$modelDir = Join-Path $bundle 'models'
New-Item -Type Directory -Path $modelDir | Out-Null
Copy-Item -LiteralPath $modelFile -Destination (Join-Path $modelDir 'eng.traineddata')
Copy-Item -LiteralPath (Join-Path $source 'LICENSES') -Destination $bundle -Recurse
foreach ($name in @('README.md','THIRD_PARTY_NOTICES.md','DEPENDENCY_LOCK.json','MODEL_MANIFEST.json','SBOM.json')) { Copy-Item -LiteralPath (Join-Path $source $name) -Destination $bundle }
Get-ChildItem -LiteralPath $bundle -Recurse -File | Sort-Object FullName | ForEach-Object { '{0}  {1}' -f (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant(), (Posix $_.FullName.Substring($bundle.Length + 1)) } | Set-Content -LiteralPath (Join-Path $bundle 'SHA256SUMS.txt') -Encoding ASCII
Write-Output "Bundle directory $bundle"
