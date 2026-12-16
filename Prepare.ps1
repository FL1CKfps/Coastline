#requires -Version 7.0
# SPDX-License-Identifier: GPL-3.0-or-later
$ErrorActionPreference = 'Stop'
$commit = '0f331e0875b1fec4acfb663a098a4d4bd7bc0fdc'
$runtime = Join-Path $PSScriptRoot 'runtime'
$patch = Join-Path $PSScriptRoot 'native\runtime.patch'
$source = Join-Path $PSScriptRoot 'native\coastline.rs'
$module = Join-Path $runtime 'crates\larp-gpu\src\cardmem\coastline.rs'
if (!(Test-Path -LiteralPath $runtime)) {
    git clone -q --depth 1 --branch v0.7.6 -c core.autocrlf=false -c advice.detachedHead=false https://github.com/skuza-oss/vodka.git $runtime
    if ($LASTEXITCODE) { throw 'Could not fetch the upstream checkout.' }
}
if (!(Test-Path -LiteralPath "$runtime\.git") -or (git -C $runtime rev-parse HEAD) -ne $commit) {
    throw "Expected a dedicated checkout of $commit under runtime."
}
if ((Test-Path -LiteralPath $module) -and (Get-FileHash $source).Hash -ne (Get-FileHash $module).Hash) {
    throw 'The installed module differs. Preserve local edits before refreshing runtime.'
}
git -C $runtime apply --check --reverse $patch 2>$null
if ($LASTEXITCODE) {
    git -C $runtime diff --quiet HEAD --
    if ($LASTEXITCODE) { throw 'The checkout has local changes. Use a clean directory.' }
    git -C $runtime apply --check $patch
    if ($LASTEXITCODE) { throw 'Native patch does not match the pinned revision.' }
    git -C $runtime apply $patch
    if ($LASTEXITCODE) { throw 'Unable to apply the native patch.' }
}
if (!(Test-Path -LiteralPath $module)) { Copy-Item -LiteralPath $source -Destination $module }
git -C $runtime apply --check --reverse $patch
if ($LASTEXITCODE) { throw 'Native patch validation failed.' }
# Coastline 2026-12-17. Brand the generated ultrawide preferences header.
$options = Join-Path $runtime 'crates\larp-ultrawide\src\options.rs'
if ((Get-FileHash $options).Hash -eq '12F89CDCE5C2B7108D365D0D7198E61C6CFA40992AFF26B280D2DC353DB25E1B') {
    $text = [IO.File]::ReadAllText($options) -creplace '(?m)^const HEADER: &str = "// .* ultrawide options for VIctory\.', 'const HEADER: &str = "// Coastline ultrawide options for VIctory.'
    [IO.File]::WriteAllText($options, $text, [Text.UTF8Encoding]::new($false))
}
if ((Get-FileHash $options).Hash -ne 'F074151B66293F9BB65DE7202C084994A54D990FFE82206B2FA52134756075DF') {
    throw 'Unexpected ultrawide preference source. Preserve local edits and use a clean checkout.'
}
Write-Host "Coastline runtime sources prepared at $commit."
