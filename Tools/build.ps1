# Builds do projeto pela linha de comando (Windows / PowerShell).
#   .\Tools\build.ps1 -Config dev      -Platform windows
#   .\Tools\build.ps1 -Config release  -Platform linux
#   .\Tools\build.ps1 -Config all      -Platform all        # os 4 de uma vez
# Config:   dev (com cheats) | release (mercado, sem cheats) | all
# Platform: windows | linux | all
# Saida em Builds\{Dev|Release}-{Windows|Linux}. O Unity precisa estar FECHADO neste projeto.
# Build de Linux exige o modulo "Linux Build Support" instalado no Unity Hub.
param(
    [ValidateSet('dev', 'release', 'all')][string]$Config = 'all',
    [ValidateSet('windows', 'linux', 'all')][string]$Platform = 'all',
    [string]$UnityPath = $env:UNITY_PATH
)

$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $PSScriptRoot

if (-not $UnityPath) {
    $version = (Get-Content (Join-Path $project 'ProjectSettings\ProjectVersion.txt') |
        Select-String 'm_EditorVersion:\s*(\S+)').Matches[0].Groups[1].Value
    $UnityPath = "C:\Program Files\Unity\Hub\Editor\$version\Editor\Unity.exe"
}
if (-not (Test-Path $UnityPath)) {
    throw "Unity nao encontrado em '$UnityPath'. Passe -UnityPath ou defina a variavel UNITY_PATH."
}

$suffix = @{ 'windows' = 'Windows'; 'linux' = 'Linux'; 'all' = 'All' }[$Platform]
$prefix = @{ 'dev' = 'BuildDev'; 'release' = 'BuildRelease'; 'all' = 'Build' }[$Config]
$method = if ($Config -eq 'all' -and $Platform -eq 'all') { 'BuildAll' } else { "$prefix$suffix" }

$log = Join-Path $project "Logs\build-$Config-$Platform.log"
New-Item -ItemType Directory -Force (Split-Path $log) | Out-Null

Write-Host "Unity: $UnityPath"
Write-Host "Metodo: BuildMenu.$method   (log: $log)"

# Start-Process -Wait: Unity.exe e um app de janela e, chamado direto, o PowerShell nao espera ele acabar.
$proc = Start-Process -FilePath $UnityPath -Wait -PassThru -ArgumentList @(
    "-batchmode", "-nographics", "-quit", "-projectPath", "`"$project`"",
    "-executeMethod", "ProceduralHappy.EditorTools.BuildMenu.$method", "-logFile", "`"$log`"")
$LASTEXITCODE = $proc.ExitCode

if ($LASTEXITCODE -ne 0) {
    Write-Error "Build falhou (codigo $LASTEXITCODE). Veja $log"
    exit $LASTEXITCODE
}
Write-Host "Build concluida. Saida em $project\Builds"
