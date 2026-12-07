# Compila ManhwaReader in modo affidabile anche in una shell confinata.
#
#   .\build.ps1                 -> Debug dell'app (e basta)
#   .\build.ps1 -Run            -> compila e avvia
#   .\build.ps1 -Release        -> Release
#   .\build.ps1 -Tools          -> compila anche SampleGen e SmokeTest
#
# Nota: `dotnet build ManhwaReader.sln` compila solo il progetto App (la solution
# contiene un solo progetto). I build multi-progetto di MSBuild falliscono in questa
# shell con "0 errori" e codice 1, quindi ogni progetto viene compilato separatamente
# con -m:1 -nr:false.

param(
    [switch]$Release,
    [switch]$Tools,
    [switch]$Run
)

$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$config = if ($Release) { 'Release' } else { 'Debug' }

function Build-Project([string]$relativePath) {
    $project = Join-Path $root $relativePath
    Write-Host "Compilazione $relativePath ($config)..."

    & dotnet build $project -c $config -m:1 -nr:false --nologo
    if ($LASTEXITCODE -ne 0) {
        throw "Compilazione di $relativePath non riuscita (codice $LASTEXITCODE)."
    }
}

Build-Project 'src\ManhwaReader.App\ManhwaReader.App.csproj'

if ($Tools) {
    Build-Project 'tools\SampleGen\SampleGen.csproj'
    Build-Project 'tools\SmokeTest\SmokeTest.csproj'
}

$exe = Join-Path $root "src\ManhwaReader.App\bin\$config\net10.0-windows\ManhwaReader.exe"
Write-Host "Eseguibile: $exe"

if ($Run) {
    Start-Process $exe
}
