[CmdletBinding()]
param(
    [string]$SoundDirectory
)

$ErrorActionPreference = 'Stop'
if ($SoundDirectory) {
    $SoundDirectory = (Resolve-Path -LiteralPath $SoundDirectory).Path
    $soundFiles = @('ballkicked.vsnd_c', 'ballgot.vsnd_c', 'ballbounce.vsnd_c')
    if (Test-Path -LiteralPath (Join-Path $SoundDirectory 'sounds') -PathType Container) {
        $SoundDirectory = Join-Path $SoundDirectory 'sounds'
    }
    foreach ($name in $soundFiles) {
        $file = Join-Path $SoundDirectory $name
        if (-not (Test-Path -LiteralPath $file -PathType Leaf)) { throw "Missing sound: $file" }
        if ((Get-Item -LiteralPath $file).Length -eq 0) { throw "Empty sound: $file" }
    }
}

Push-Location $PSScriptRoot
try {
    dotnet build SoccerBall.csproj -c Release
    if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
    $dll = Join-Path $PSScriptRoot 'bin/Release/net10.0/SoccerBall.dll'
    if (-not (Test-Path -LiteralPath $dll -PathType Leaf)) { throw 'Plugin DLL missing.' }
    $version = ([xml](Get-Content -LiteralPath 'SoccerBall.csproj' -Raw)).Project.PropertyGroup.Version
    $artifacts = Join-Path $PSScriptRoot 'artifacts'
    New-Item -ItemType Directory -Force -Path $artifacts | Out-Null
    $stage = Join-Path $artifacts ('stage-' + [guid]::NewGuid().ToString('N'))
    try {
        $pluginStage = Join-Path $stage 'SoccerBall'
        New-Item -ItemType Directory -Force -Path $pluginStage | Out-Null
        Copy-Item -LiteralPath $dll -Destination $pluginStage
        $zip = Join-Path $artifacts "SoccerBall-v$version.zip"
        Compress-Archive -Path $pluginStage -DestinationPath $zip -Force
        Write-Host "Release: $zip"
        if ($SoundDirectory) {
            $soundStage = Join-Path $stage 'sounds'
            New-Item -ItemType Directory -Force -Path $soundStage | Out-Null
            foreach ($name in $soundFiles) {
                Copy-Item -LiteralPath (Join-Path $SoundDirectory $name) -Destination $soundStage
            }
            $soundZip = Join-Path $artifacts "SoccerBall-sounds-v$version.zip"
            Compress-Archive -Path $soundStage -DestinationPath $soundZip -Force
            Write-Host "Sound resources: $soundZip"
        }
    } finally {
        if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
    }
} finally { Pop-Location }
