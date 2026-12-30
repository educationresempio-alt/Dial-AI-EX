param([Parameter(Mandatory=$true)][string]$Cache)
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$null = New-Item -ItemType Directory -Force -Path $Cache
function Get-PinnedSensorFile([string]$Url,[string]$Name,[string]$Digest) {
    $file = Join-Path $Cache $Name
    if (!(Test-Path -LiteralPath $file)) {
        Invoke-WebRequest -UseBasicParsing -Uri $Url -OutFile $file -TimeoutSec 60
    }
    if ((Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash -ne $Digest) { throw "SHA-256 inatteso per $Name" }
    return $file
}
$lhm='https://raw.githubusercontent.com/LibreHardwareMonitor/LibreHardwareMonitor/3d331e3370efb858411f19511373eff65a218701'
$licenses = @(
    (Get-PinnedSensorFile "$lhm/LICENSE" 'LICENSE' '1F256ECAD192880510E84AD60474EAB7589218784B9A50BC7CEEE34C2B91F1D5')
    (Get-PinnedSensorFile "$lhm/THIRD-PARTY-NOTICES.txt" 'THIRD-PARTY-NOTICES.txt' 'A60D5EE62F4D700CAFF38566F42874D554B8B530437C72804FB28B958CFBDA9B')
    (Get-PinnedSensorFile 'https://www.apache.org/licenses/LICENSE-2.0.txt' 'APACHE-LICENSE.txt' 'CFC7749B96F63BD31C3C42B5C471BF756814053E847C10F3EB003417BC523D30')
    (Get-PinnedSensorFile 'https://raw.githubusercontent.com/dotnet/maintenance-packages/f62ca0009b038cab4725a720f386623a969d73ad/LICENSE' 'DOTNET-LICENSE.txt' 'CFC21F5E8BD655AE997EEC916138B707B1D290B83272C02A95C9F821B8C87310')
)
$specs=@(
    'LibreHardwareMonitorLib 0.9.6 runtimes/win-x64/lib/net472 60DB5E0D9135F4658B385CAE139D3B9EAEAC0A8E867D322D20B5DBE4C4039197'
    'BlackSharp.Core 1.0.7 lib/net472 4F713FE18EE7C85A7C49F28309ADAA815714333326AA81FD4D4A81619ECAA0AB'
    'DiskInfoToolkit 1.1.2 lib/net472 A997F0B3701E20B2AB9296E07EE4F74F877E75015277FB6BD314ADE1E2C4DB13'
    'HidSharp 2.6.4 lib/net35 CF55D4B4D7B42DC1D8496B7B592BA00D1ECD48A70BC07BD8DABD3E9976D108E7'
    'RAMSPDToolkit-NDD 1.4.2 lib/net472 57C893824A68C71538055F242586616D4205A671C300897C21B2A6F88270CE64'
    'System.Buffers 4.6.1 lib/net462 B00451E91D016FBEC091AD1E361F3A7015E1D91D4047F7E48A74455B2A673D79'
    'System.Memory 4.6.3 lib/net462 26078AEB758C9AE985E8BF851F973026061DA6A5EB4837204D0C2D2204C72955'
    'System.Numerics.Vectors 4.6.1 lib/net462 2BC500A86DCB02F2032D6D877F9E2D6E9E4A79080E57239B4198679D4031F2C7'
    'System.Runtime.CompilerServices.Unsafe 6.1.2 lib/net462 5F6A7F53AF3465F92BEB6DA873EBE0E496206C313313B98BADEE4355A6B25937'
)
$notices = [Text.StringBuilder]::new()
$null = $notices.AppendLine('Dial AI EX - Componenti di terze parti e sorgenti originali')
$setupUrl='https://github.com/namazso/PawnIO.Setup/releases/download/2.2.0/PawnIO_setup.exe'
$setup=Get-PinnedSensorFile $setupUrl 'PawnIO_setup-2.2.0.exe' '1F519A22E47187F70A1379A48CA604981C4FCF694F4E65B734AAA74A9FBA3032'
$signature=Get-AuthenticodeSignature -LiteralPath $setup
if ($signature.Status -ne 'Valid' -or $signature.SignerCertificate.GetNameInfo([Security.Cryptography.X509Certificates.X509NameType]::SimpleName,$false) -ne 'namazso.eu') {
    throw 'Firma del programma di installazione PawnIO non valida.'
}
"/resource:$setup,EX.PawnIO_setup.exe"
$null=$notices.AppendLine('PawnIO Setup 2.2.0 - namazso.eu - https://pawnio.eu/')
$null=$notices.AppendLine('Installer ufficiale facoltativo, incluso integralmente. This installer can be redistributed unmodified.')
$null=$notices.AppendLine($setupUrl)
$null = $notices.AppendLine('Le librerie sono incluse senza modifiche. I link identificano la versione dei sorgenti.')
foreach($spec in $specs) {
    $id,$version,$folder,$sha = $spec.Split(' ')
    $key = $id.ToLowerInvariant()
    $pkg = Get-PinnedSensorFile "https://api.nuget.org/v3-flatcontainer/$key/$version/$key.$version.nupkg" "$id.$version.nupkg" $sha
    $archive = [IO.Compression.ZipFile]::OpenRead($pkg)
    try {
        $path = Join-Path $Cache "$id.dll"
        $dll = $archive.GetEntry("$folder/$id.dll")
        [IO.Compression.ZipFileExtensions]::ExtractToFile($dll,$path,$true)
        if ($id -eq 'LibreHardwareMonitorLib') { "/r:$path" }
        "/resource:$path,EX.Sensor.$id.dll"
        $specEntry = $archive.Entries | Where-Object FullName -like '*.nuspec' | Select-Object -First 1
        $reader=[IO.StreamReader]::new($specEntry.Open())
        try { [xml]$meta=$reader.ReadToEnd() } finally { $reader.Dispose() }
        $m=$meta.package.metadata
        $null=$notices.AppendLine("$id $version - $($m.license.InnerText) - $($m.copyright)")
        $null=$notices.AppendLine("https://www.nuget.org/packages/$id/$version")
        if ($m.repository.commit) { $null=$notices.AppendLine("$($m.repository.url)/tree/$($m.repository.commit)") }
        if ($id -eq 'HidSharp') {
            $reader=[IO.StreamReader]::new($archive.GetEntry('LICENSE.txt').Open())
            try { $null=$notices.AppendLine($reader.ReadToEnd()) } finally { $reader.Dispose() }
        }
    } finally { $archive.Dispose() }
}
foreach($file in $licenses) {
    $null=$notices.AppendLine([IO.File]::ReadAllText($file))
}
$noticePath=Join-Path $Cache 'Licenze.txt'
[IO.File]::WriteAllText($noticePath,$notices.ToString())
"/resource:$noticePath,EX.Licenze.txt"
