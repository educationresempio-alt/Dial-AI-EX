[CmdletBinding()]
param([switch]$PortableOnly, [switch]$Test)
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
Push-Location -LiteralPath $PSScriptRoot
try {
    $product = 'Dial-EX'
    $cc = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    if (!(Test-Path -LiteralPath $cc)) { throw 'Compilatore .NET Framework a 64 bit assente.' }
    $build = New-Item -Path 'build' -ItemType Directory -Force
    $dist = New-Item -Path 'dist' -ItemType Directory -Force
    $icon = Join-Path $build.FullName 'Dial.ico'
    $exe = Join-Path $dist.FullName "$product.exe"
    $msi = Join-Path $dist.FullName "$product.msi"
    & .\packaging\Icon.ps1 -OutputPath $icon
    $sources = @(Get-ChildItem -LiteralPath src -Filter '*.cs' | Sort-Object Name | ForEach-Object { $_.FullName })
    $flags = @('/nologo','/optimize+','/platform:x64','/codepage:65001','/warnaserror+',
        '/r:System.Management.dll','/r:System.Web.Extensions.dll','/r:System.Windows.Forms.dll',
        '/r:System.Drawing.dll','/r:System.ServiceProcess.dll','/win32manifest:src\App.manifest',"/win32icon:$icon")
    $flags += @(& .\packaging\Sensors.ps1 -Cache (Join-Path $build.FullName 'sensors'))
    & $cc @flags /target:winexe "/out:$exe" @sources
    if ($LASTEXITCODE) { throw 'Compilazione non riuscita.' }
    if ($Test) {
        & $cc @flags /target:exe /define:EX_TESTS /main:DialEX.Tests /out:build\Tests.exe @sources tests\Tests.cs
        if ($LASTEXITCODE) { throw 'Compilazione test non riuscita.' }
        & .\build\Tests.exe
        if ($LASTEXITCODE) { throw 'Test non superati.' }
    }
    $files = @($exe)
    if (!$PortableOnly) {
        $package = Join-Path $build.FullName 'wix.nupkg'
        $hash = 'F30EF0C74E2A986126539C5780BE93AC24E8136EAF723B1937B26272703AE173'
        if (!(Test-Path -LiteralPath $package)) {
            Invoke-WebRequest -UseBasicParsing -Uri 'https://api.nuget.org/v3-flatcontainer/wix/5.0.2/wix.5.0.2.nupkg' -OutFile $package
        }
        if ((Get-FileHash -LiteralPath $package -Algorithm SHA256).Hash -ne $hash) { throw 'Pacchetto WiX inatteso.' }
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $unpack = Join-Path $build.FullName ('wix-' + [Guid]::NewGuid().ToString('N'))
        try {
            [System.IO.Compression.ZipFile]::ExtractToDirectory($package,$unpack)
            $wix = Join-Path $unpack 'tools\net6.0\any\wix.dll'
            $wixArgs = @('build','packaging\Installer.wxs','-arch','x64','-d',"ProductExe=$exe",
                '-d',"ProductIcon=$icon",'-pdbtype','none','-intermediateFolder',"$($build.FullName)\obj",'-o',$msi)
            & dotnet $wix @wixArgs
            if ($LASTEXITCODE) { throw 'Creazione MSI non riuscita.' }
        } finally {
            if (Test-Path -LiteralPath $unpack) {
                $resolved = (Resolve-Path -LiteralPath $unpack).Path
                if ($resolved -eq $unpack -and (Split-Path -Parent $resolved) -eq $build.FullName -and
                    (Split-Path -Leaf $resolved) -match '^wix-[0-9a-f]{32}$') {
                    Remove-Item -LiteralPath $resolved -Recurse -Force
                }
            }
        }
        $files += $msi
    }
    $lines = foreach ($path in $files) {
        (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant() + '  ' + [IO.Path]::GetFileName($path)
    }
    $lines | Set-Content -LiteralPath (Join-Path $dist.FullName 'SHA256SUMS.txt') -Encoding ascii
    $lines
} finally { Pop-Location }
