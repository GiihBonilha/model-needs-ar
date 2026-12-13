<#
.SYNOPSIS
  Compila o projeto Unity pela linha de comando (batchmode).

.EXAMPLE
  .\build.ps1                 # modo "check": só verifica se os scripts compilam
  .\build.ps1 -Mode apk       # gera o APK em Builds\Android\
  .\build.ps1 -Mode setup     # configura as cenas do Data Needs + autoteste
  .\build.ps1 -Mode apk -Development -Output Builds\Android\teste.apk

  O Editor da Unity precisa estar FECHADO com este projeto.
  Log completo: Logs\build-<modo>.log  (erros resumidos no final da saída)
#>
param(
    [ValidateSet('check', 'apk', 'setup')]
    [string]$Mode = 'check',
    [string]$Output,
    [switch]$Development,
    [string]$Scenes,
    [string]$UnityPath = 'C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe'
)

$ErrorActionPreference = 'Stop'
$projectPath = $PSScriptRoot

if (-not (Test-Path $UnityPath)) {
    Write-Error "Unity não encontrada em '$UnityPath'. Passe -UnityPath."
    exit 10
}

# Projeto aberto no Editor? (a Unity mantém Temp\UnityLockfile travado)
$lock = Join-Path $projectPath 'Temp\UnityLockfile'
if (Test-Path $lock) {
    try {
        $fs = [System.IO.File]::Open($lock, 'Open', 'ReadWrite', 'None'); $fs.Close()
    } catch {
        Write-Error "O projeto está aberto no Editor da Unity. Feche a Unity e rode de novo."
        exit 11
    }
}

$logDir = Join-Path $projectPath 'Logs'
New-Item -ItemType Directory -Force $logDir | Out-Null
$logFile = Join-Path $logDir "build-$Mode.log"
if (Test-Path $logFile) { Remove-Item $logFile -Force }

$unityArgs = @('-batchmode', '-quit', '-nographics',
    '-projectPath', "`"$projectPath`"",
    '-logFile', "`"$logFile`"")

if ($Mode -eq 'check') {
    $unityArgs += @('-executeMethod', 'BuildScript.CheckCompile')
} elseif ($Mode -eq 'setup') {
    # cria/atualiza as cenas e o tema do Data Needs e roda o autoteste de pontuação/sorteio
    $unityArgs += @('-executeMethod', 'RE4AI.DataNeeds.EditorTools.DataNeedsProjectSetup.RunBatch')
} else {
    $unityArgs += @('-buildTarget', 'Android', '-executeMethod', 'BuildScript.BuildAndroid')
    if ($Output) { $unityArgs += @('-buildOutput', "`"$Output`"") }
    if ($Development) { $unityArgs += '-development' }
    if ($Scenes) { $unityArgs += @('-scenes', "`"$Scenes`"") }
}

Write-Host "Rodando Unity ($Mode)... log em $logFile"
$sw = [Diagnostics.Stopwatch]::StartNew()
$proc = Start-Process -FilePath $UnityPath -ArgumentList $unityArgs -Wait -PassThru -NoNewWindow
$sw.Stop()
$code = $proc.ExitCode

Write-Host ("Unity terminou em {0:mm\:ss} com código {1}" -f $sw.Elapsed, $code)

if (Test-Path $logFile) {
    $patterns = 'error CS\d+', '\[BuildScript\]', '\[DataNeedsSetup\]', 'Scripts have compiler errors',
                'executeMethod class', 'Aborting batchmode', 'BuildFailedException',
                'Build Finished, Result'
    $hits = Select-String -Path $logFile -Pattern $patterns | Select-Object -ExpandProperty Line -Unique
    if ($hits) {
        Write-Host "`n--- Resumo do log ---"
        $hits | Select-Object -First 60 | ForEach-Object { Write-Host $_ }
    }
}

if ($code -eq 0) { Write-Host "`nRESULTADO: OK" -ForegroundColor Green }
else { Write-Host "`nRESULTADO: FALHOU (veja $logFile)" -ForegroundColor Red }
exit $code
