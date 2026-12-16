#requires -Version 7.0
# SPDX-License-Identifier: GPL-3.0-or-later
[CmdletBinding()]
param([switch]$InstallComponents)
$ErrorActionPreference = 'Stop'
$previous = @{}
foreach ($key in @('RUSTFLAGS','VODKA_BUILD_ID','CARGO_PROFILE_RELEASE_LTO','CARGO_PROFILE_RELEASE_DEBUG')) {
    $previous[$key] = [Environment]::GetEnvironmentVariable($key)
}
Push-Location $PSScriptRoot
try {
    & .\Prepare.ps1
    & .\BuildUI.ps1
    & .\out\CoastlineTest.exe --check-ui
    if ($LASTEXITCODE) { throw 'Launcher checks failed.' }
    $env:VODKA_BUILD_ID = 'Coastline-1.1-0f331e08'
    $env:CARGO_PROFILE_RELEASE_LTO = 'thin'
    $env:CARGO_PROFILE_RELEASE_DEBUG = '0'
    $env:RUSTFLAGS = "-C target-cpu=x86-64-v3 --remap-path-prefix=$env:USERPROFILE=local"
    if ($env:USERPROFILE -match '\s') { $env:RUSTFLAGS = '-C target-cpu=x86-64-v3' }
    Push-Location runtime
    try {
        cargo.exe build --target-dir target --locked -p larp --release
        if ($LASTEXITCODE) { throw 'Native build failed.' }
    } finally { Pop-Location }
    $release = 'runtime\target\release'
    $engine = 'out\Engine'
    New-Item -ItemType Directory -Force "$engine\shader-replace" | Out-Null
    Copy-Item -LiteralPath "$release\CoastlineCore.exe" -Destination $engine
    Copy-Item "$release\shader-replace\*" -Destination "$engine\shader-replace" -Recurse -Force
    if (!(Get-ChildItem "$engine\shader-replace\*.dxil")) { throw 'No compiled shaders found.' }
    if ($InstallComponents) { & .\Components.ps1 }
    Write-Host 'Built out\Coastline.exe and out\Engine.'
    if (!$InstallComponents) { Write-Host 'For the required vendor files, run .\Components.ps1 next.' }
} finally {
    foreach ($key in $previous.Keys) { [Environment]::SetEnvironmentVariable($key, $previous[$key]) }
    Pop-Location
}
