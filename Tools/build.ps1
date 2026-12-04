# Builds do projeto pela linha de comando (Windows / PowerShell).
#   .\Tools\build.ps1 -Config dev      -Platform windows
#   .\Tools\build.ps1 -Config release  -Platform linux
#   .\Tools\build.ps1 -Config all      -Platform all        # Windows e Linux (dev/release)
# Config:     dev (com cheats) | release (mercado, sem cheats) | cheats (release com cheats, sem logs de dev) | all
# Platform:   windows | linux | all
# MaxThreads: limita nucleos/prioridade da CPU (padrao: sem limite)
# Saida em Builds\{Dev|Release}-{Windows|Linux}. O Unity precisa estar FECHADO neste projeto.
# Build de Linux exige o modulo "Linux Build Support" instalado no Unity Hub.
param(
    [ValidateSet('dev', 'release', 'cheats', 'all')][string]$Config = 'all',
    [ValidateSet('windows', 'linux', 'all')][string]$Platform = 'all',
    [int]$MaxThreads = -1,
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
$prefix = @{ 'dev' = 'BuildDev'; 'release' = 'BuildRelease'; 'cheats' = 'BuildCheats'; 'all' = 'Build' }[$Config]
if ($Config -eq 'all' -and $Platform -eq 'all') {
    $method = 'BuildAll'
} else {
    $method = "$prefix$suffix"
}

$log = Join-Path $project "Logs\build-$Config-$Platform.log"
New-Item -ItemType Directory -Force (Split-Path $log) | Out-Null

Write-Host "Unity: $UnityPath"
Write-Host "Metodo: BuildMenu.$method   (log: $log)"

if ($MaxThreads -lt 0) {
    $MaxThreads = 0
}

$prevProcs = $env:NUMBER_OF_PROCESSORS
try {
    if ($MaxThreads -gt 0) {
        $totalProcs = [int]$env:NUMBER_OF_PROCESSORS
        $capped = [Math]::Min($MaxThreads, $totalProcs)
        # Alterna bits pares primeiro (0, 2, 4...) para usar 1 thread por nucleo fisico e esquentar menos.
        [long]$mask = 0
        $picked = 0
        for ($i = 0; $i -lt $totalProcs -and $picked -lt $capped; $i += 2) {
            $mask = $mask -bor (1L -shl $i)
            $picked++
        }
        for ($i = 1; $i -lt $totalProcs -and $picked -lt $capped; $i += 2) {
            $mask = $mask -bor (1L -shl $i)
            $picked++
        }

        $env:NUMBER_OF_PROCESSORS = "$capped"
        Write-Host "Modo termico: limitado a $capped thread(s) (afinidade 0x$($mask.ToString('X')), prioridade BelowNormal)"
    }

    # Start-Process: Unity.exe e um app de janela e, chamado direto, o PowerShell nao espera ele acabar.
    $proc = Start-Process -FilePath $UnityPath -PassThru -ArgumentList @(
        "-batchmode", "-nographics", "-quit", "-projectPath", "`"$project`"",
        "-executeMethod", "ProceduralHappy.EditorTools.BuildMenu.$method", "-logFile", "`"$log`"")

    if ($MaxThreads -gt 0) {
        try {
            $proc.PriorityClass = 'BelowNormal'
            $proc.ProcessorAffinity = [IntPtr]$mask
        } catch {
            Write-Warning "Nao foi possivel aplicar afinidade/prioridade: $_"
        }
    }

    $proc.WaitForExit()
    $LASTEXITCODE = $proc.ExitCode
} finally {
    $env:NUMBER_OF_PROCESSORS = $prevProcs
}

if ($LASTEXITCODE -ne 0) {
    Write-Error "Build falhou (codigo $LASTEXITCODE). Veja $log"
    exit $LASTEXITCODE
}
Write-Host "Build concluida. Saida em $project\Builds"
