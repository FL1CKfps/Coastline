#requires -Version 7.0
# SPDX-License-Identifier: GPL-3.0-or-later
[CmdletBinding()]
param(
    [ValidateSet('D3D12','DLSS','Streamline','SDL3','FSR','XeSS','DLSSRR','DLSSLATEWARP','DLSSINT8','MFG')]
    [string[]]$Components = @('D3D12','DLSS','Streamline','SDL3')
)
$ErrorActionPreference = 'Stop'
$installer = Join-Path $PSScriptRoot 'runtime\scripts\get-runtimes.ps1'
if (!(Test-Path -LiteralPath $installer)) { & "$PSScriptRoot\Prepare.ps1" }
if ((Get-FileHash $installer -Algorithm SHA256).Hash -ne 'BA11AD8E0DF025809F53A8430F3A46BA0D16D83BB72892432857B888B22389D2') {
    throw 'Unexpected upstream installer. Use the pinned checkout with LF line endings.'
}
$engine = Join-Path $PSScriptRoot 'out\Engine'
New-Item -ItemType Directory -Force $engine | Out-Null
& $installer -Destination $engine -Components $Components
