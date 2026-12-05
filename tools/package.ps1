[CmdletBinding()]
param(
    [string]$DotNet = 'dotnet',
    [string]$OutputDirectory
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$projectPath = Join-Path $repoRoot 'app\src\CamReady.csproj'
[xml]$project = Get-Content -LiteralPath $projectPath -Raw
$version = [string]$project.Project.PropertyGroup.Version
if ($version -notmatch '^\d+\.\d+\.\d+([-.][A-Za-z0-9.]+)?$') { throw 'Invalid project version.' }
if (-not $OutputDirectory) { $OutputDirectory = Join-Path $repoRoot 'artifacts\release' }
$OutputDirectory = [System.IO.Path]::GetFullPath($OutputDirectory)
$publishPath = Join-Path $repoRoot "artifacts\publish\v$version-win-x64"
$stagingPath = Join-Path $repoRoot ('artifacts\staging\' + [guid]::NewGuid().ToString('N'))
$packageRoot = Join-Path $stagingPath 'CamReady'
New-Item -ItemType Directory -Force -Path $OutputDirectory, $publishPath, (Join-Path $packageRoot 'app\bin') | Out-Null

$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
& $DotNet publish $projectPath -c Release -r win-x64 --self-contained true -o $publishPath -p:PublishSingleFile=false -p:DebugType=None -p:DebugSymbols=false -p:ContinuousIntegrationBuild=true
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed.' }

foreach ($item in Get-ChildItem -LiteralPath $publishPath -Force) {
    if ($item.Extension -eq '.pdb') { continue }
    Copy-Item -LiteralPath $item.FullName -Destination (Join-Path $packageRoot 'app\bin') -Recurse
}
Copy-Item -LiteralPath (Join-Path $repoRoot 'CamReady.bat') -Destination $packageRoot
Copy-Item -LiteralPath (Join-Path $repoRoot 'app\assets') -Destination (Join-Path $packageRoot 'app\assets') -Recurse
Copy-Item -LiteralPath (Join-Path $repoRoot 'app\third-party') -Destination (Join-Path $packageRoot 'app\third-party') -Recurse
Copy-Item -LiteralPath (Join-Path $repoRoot 'app\README.md') -Destination (Join-Path $packageRoot 'app\README.md')

# Keep runtime notices aligned with the exact framework published by this SDK.
$runtimeConfig = Get-Content -LiteralPath (Join-Path $publishPath 'CamReady.runtimeconfig.json') -Raw | ConvertFrom-Json
$frameworks = $runtimeConfig.runtimeOptions.includedFrameworks
if (-not $frameworks) { throw 'A self-contained runtime is required.' }
$nugetRoot = if ($env:NUGET_PACKAGES) { $env:NUGET_PACKAGES } else { Join-Path $env:USERPROFILE '.nuget\packages' }
foreach ($framework in $frameworks) {
    if ($framework.name -eq 'Microsoft.NETCore.App') {
        $runtimePackage = Join-Path $nugetRoot ('microsoft.netcore.app.runtime.win-x64\' + $framework.version)
        Copy-Item -LiteralPath (Join-Path $runtimePackage 'LICENSE.TXT') -Destination (Join-Path $packageRoot 'app\third-party\dotnet-runtime-LICENSE.txt') -Force
        Copy-Item -LiteralPath (Join-Path $runtimePackage 'THIRD-PARTY-NOTICES.TXT') -Destination (Join-Path $packageRoot 'app\third-party\dotnet-runtime-THIRD-PARTY-NOTICES.txt') -Force
    }
    if ($framework.name -eq 'Microsoft.WindowsDesktop.App') {
        $desktopPackage = Join-Path $nugetRoot ('microsoft.windowsdesktop.app.runtime.win-x64\' + $framework.version)
        Copy-Item -LiteralPath (Join-Path $desktopPackage 'LICENSE') -Destination (Join-Path $packageRoot 'app\third-party\dotnet-desktop-LICENSE.txt') -Force
    }
}

$sourceCommit = 'source archive'
if (Get-Command git -ErrorAction SilentlyContinue) {
    $commitOutput = & git -C $repoRoot rev-parse HEAD 2>$null
    if ($LASTEXITCODE -eq 0) { $sourceCommit = [string]$commitOutput }
}
Set-Content -LiteralPath (Join-Path $packageRoot 'app\VERSION.txt') -Value "CamReady $version`nSource commit: $sourceCommit" -Encoding utf8

foreach ($required in 'CamReady.bat','app\bin\CamReady.exe','app\bin\coreclr.dll','app\bin\hostfxr.dll','app\assets\camready.ico') {
    if (-not (Test-Path -LiteralPath (Join-Path $packageRoot $required))) { throw "Required file missing: $required" }
}
if (Test-Path -LiteralPath (Join-Path $packageRoot 'app\data')) { throw 'User data must not be packaged.' }

Add-Type -AssemblyName System.IO.Compression.FileSystem
$zipPath = Join-Path $OutputDirectory 'CamReady-win-x64-portable.zip'
$temporaryZip = Join-Path $OutputDirectory ('CamReady-' + [guid]::NewGuid().ToString('N') + '.zip')
[System.IO.Compression.ZipFile]::CreateFromDirectory($stagingPath, $temporaryZip, [System.IO.Compression.CompressionLevel]::Optimal, $false)
Move-Item -LiteralPath $temporaryZip -Destination $zipPath -Force
$hash = (Get-FileHash -LiteralPath $zipPath -Algorithm SHA256).Hash.ToLowerInvariant()
Set-Content -LiteralPath ($zipPath + '.sha256') -Value ($hash + '  ' + [System.IO.Path]::GetFileName($zipPath)) -Encoding ascii

[pscustomobject]@{ Version=$version; Commit=$sourceCommit; Zip=$zipPath; SHA256=$hash; PackageRoot=$packageRoot }
