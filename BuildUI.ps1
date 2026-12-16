$ErrorActionPreference='Stop'
$fx="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
Push-Location $PSScriptRoot
try {
    New-Item -ItemType Directory -Force out|Out-Null
    $opts=@('/nologo','/resource:ui\components.txt,components.txt','/optimize+','/platform:x64','/codepage:65001',"/r:$fx\WPF\WindowsBase.dll","/r:$fx\WPF\PresentationCore.dll","/r:$fx\WPF\PresentationFramework.dll","/r:$fx\System.Xaml.dll",'/resource:ui\Main.xaml,Main.xaml','/resource:ui\Panel.xaml,Panel.xaml','/resource:ui\catalog.tsv,catalog.tsv','/resource:ui\extra.txt,extra.txt','/r:System.IO.Compression.FileSystem.dll','/r:System.IO.Compression.dll')
    & "$fx\csc.exe" @opts /define:TEST_BUILD /target:exe /out:out\CoastlineTest.exe ui\Art.cs ui\Components.cs ui\Coastline.cs ui\Settings.cs
    if ($LASTEXITCODE) { throw 'Test build failed' }
    & .\out\CoastlineTest.exe --icon "$PSScriptRoot\out\Coastline.ico"
    if ($LASTEXITCODE) { throw 'Icon build failed' }
    & "$fx\csc.exe" @opts /target:winexe /win32icon:out\Coastline.ico /out:out\Coastline.exe ui\Art.cs ui\Components.cs ui\Coastline.cs ui\Settings.cs
    if ($LASTEXITCODE) { throw 'Windows build failed' }
} finally {Pop-Location}
