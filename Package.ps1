#requires -Version 7.0
# SPDX-License-Identifier: GPL-3.0-or-later
param([string]$MakeNSIS='makensis.exe')
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    & .\out\CoastlineTest.exe --check-ui
    if ($LASTEXITCODE) { throw 'UI checks failed.' }
    New-Item -ItemType Directory -Force dist | Out-Null
    $files = @('out\Coastline.exe','out\Engine\CoastlineCore.exe','LICENSE','CREDITS.md','THIRD-PARTY.txt','START-HERE.txt')
    foreach ($path in $files) {
        if (!(Test-Path -LiteralPath $path -PathType Leaf)) { throw "Missing $path" }
        $data = [IO.File]::ReadAllBytes((Resolve-Path $path).Path)
        foreach ($encoding in @([Text.Encoding]::ASCII,[Text.Encoding]::Unicode)) {
            if ($encoding.GetString($data) -match '(?i)[a-z]:\\Users\\') { throw "User-specific build path in $path. Use a neutral build directory." }
        }
    }
    $portable = Join-Path $PSScriptRoot 'dist\Coastline-1.2.0-win-x64.zip'
    $stream = [IO.File]::Open($portable, [IO.FileMode]::Create)
    try {
        $zip = [IO.Compression.ZipArchive]::new($stream,[IO.Compression.ZipArchiveMode]::Create)
        try {
            foreach ($path in $files) {
                $name = ($path -replace '^out\\','').Replace('\','/')
                [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,(Resolve-Path $path).Path,$name) | Out-Null
            }
        } finally { $zip.Dispose() }
    } finally { $stream.Dispose() }
    $paths = Get-Content ui\components.txt | ForEach-Object { $_.Split('|')[4].Replace('/','\') }
    $folders = @()
    $statements = foreach ($path in $paths) {
        if ($path -notmatch '^[\w.\\-]+$' -or $path.Contains('..') -or [IO.Path]::IsPathRooted($path)) { throw 'Unexpected component path.' }
        'Delete "$INSTDIR\Engine\' + $path + '"'
        $folder = Split-Path $path
        while ($folder) { $folders += $folder; $folder = Split-Path $folder }
    }
    $statements += $folders | Sort-Object -Descending -Unique | ForEach-Object { 'RMDir "$INSTDIR\Engine\' + $_ + '"' }
    $statements | Set-Content dist\components-uninstall.nsh -Encoding utf8
    & $MakeNSIS /V2 Coastline.nsi
    if ($LASTEXITCODE) { throw 'Installer compilation failed.' }
    Write-Host 'Created the Windows installer and portable ZIP in dist.'
} finally { Pop-Location }
