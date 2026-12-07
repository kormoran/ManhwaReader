# Costruisce l'installer MSI di ManhwaReader.
# Requisiti: .NET SDK 10, WiX Toolset v7 (wix.exe nel PATH).
#
#   .\build-msi.ps1                          -> ManhwaReader-<ver>.msi           (4 MB, serve .NET 10 Desktop Runtime)
#   .\build-msi.ps1 -SelfContained           -> ManhwaReader-<ver>-standalone.msi (55 MB, runtime incluso)
#   .\build-msi.ps1 -SelfContained -PacksFolder C:\packs
#                                            -> come sopra, prendendo i runtime pack da una cartella locale
#                                               (senza contattare nuget.org)
#
# Per il pacchetto autonomo servono i tre runtime pack di .NET 10 x64 (vedi README,
# sezione "Installer autonomo"): senza -PacksFolder vengono cercati nel NuGet cache.

param(
    [string]$Version = '1.0.0',
    [string]$Configuration = 'Release',
    [switch]$SelfContained,
    [string]$PacksFolder = ''
)

$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$repo = Split-Path -Parent $root

# Cartelle separate: così una build non riusa per sbaglio i file dell'altra.
$publish = Join-Path $root ($(if ($SelfContained) { 'publish-standalone' } else { 'publish' }))
$out = Join-Path $root 'out'
$msiName = "ManhwaReader-$Version" + ($(if ($SelfContained) { '-standalone' } else { '' })) + '.msi'

$mode = if ($SelfContained) { 'autonomo (runtime incluso)' } else { 'framework-dependent' }
Write-Host "Pubblicazione dell'app ($Configuration, win-x64, $mode)..."

$publishArgs = @(
    'publish', (Join-Path $repo 'src\ManhwaReader.App\ManhwaReader.App.csproj'),
    '-c', $Configuration,
    '-r', 'win-x64',
    '--self-contained', ($(if ($SelfContained) { 'true' } else { 'false' })),
    '-o', $publish,
    '--nologo', '-m:1', '-nr:false'
)

# Con -PacksFolder si usa un NuGet.config temporaneo con la sola cartella dei pack:
# così il restore non prova a contattare nuget.org (irraggiungibile in questo ambiente).
if ($SelfContained -and $PacksFolder) {
    if (-not (Test-Path $PacksFolder)) {
        throw "Cartella dei runtime pack non trovata: $PacksFolder"
    }

    $configPath = Join-Path $root 'NuGet.packs.config'
    @"
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="packs" value="$PacksFolder" />
  </packageSources>
</configuration>
"@ | Set-Content -Encoding utf8 $configPath

    $publishArgs += "-p:RestoreConfigFile=$configPath"
}

& dotnet @publishArgs
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish non riuscito (codice $LASTEXITCODE)."
}

# I simboli di debug non servono nel pacchetto (libSkiaSharp.pdb pesa decine di MB).
Get-ChildItem $publish -Recurse -Filter *.pdb -ErrorAction SilentlyContinue | Remove-Item -Force

# Un file di impostazioni finito per sbaglio nella cartella di publish non deve entrare nel MSI.
Get-ChildItem $publish -Recurse -Filter '*.settings.json' -ErrorAction SilentlyContinue | Remove-Item -Force

New-Item -ItemType Directory -Force -Path $out | Out-Null
Remove-Item (Join-Path $out $msiName) -ErrorAction SilentlyContinue
Remove-Item (Join-Path $out ([System.IO.Path]::ChangeExtension($msiName, '.wixpdb'))) -ErrorAction SilentlyContinue

Write-Host "Compilazione MSI ($msiName)..."
Push-Location $root
try {
    $publishFolderName = Split-Path -Leaf $publish
    wix build -arch x64 -acceptEula wix7 -d "PublishFolder=$publishFolderName" -o "out\$msiName" 'ManhwaReader.wxs'
}
finally {
    Pop-Location
}

$msi = Join-Path $out $msiName
$file = Get-Item $msi
Write-Host ("Creato: {0} ({1:N1} MB)" -f $file.FullName, ($file.Length / 1MB))
