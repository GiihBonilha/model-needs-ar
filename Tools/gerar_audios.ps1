<#
.SYNOPSIS
  Gera os áudios das falas do Data Needs no ElevenLabs (um .mp3 por fala).

.DESCRIPTION
  Lê Assets/Resources/DataNeeds/data_needs.json e grava cada fala em
  Assets/Resources/DataNeeds/Audio/<chave>.mp3. A chave vem da posição da fala no roteiro:
    abertura_0, DN-M1_contexto_0, DN-M1-A_0 (resposta da opção A), encerramento_0, intro_convocacao_0 ...
  Uma fala só é gerada de novo se o texto mudou (Audio/manifest.json guarda o texto de cada chave).
  A chave da API vem da variável de ambiente ELEVENLABS_API_KEY (nunca fica no projeto).

.EXAMPLE
  .\Tools\gerar_audios.ps1 -ClienteVoice <id> -MarinaVoice <id> -Listar          # só mostra o que seria gerado e quantos caracteres gasta
  .\Tools\gerar_audios.ps1 -ClienteVoice <id> -MarinaVoice <id> -Limite 2        # gera só 2 falas, para ouvir antes
  .\Tools\gerar_audios.ps1 -ClienteVoice <id> -MarinaVoice <id>                  # gera o resto
  .\Tools\gerar_audios.ps1 -ClienteVoice <id> -MarinaVoice <id> -Chaves abertura_0 -Refazer   # refaz uma fala
#>
param(
    [Parameter(Mandatory = $true)][string]$ClienteVoice,
    [Parameter(Mandatory = $true)][string]$MarinaVoice,
    [string]$MascoteVoice,                       # vazio = mascote fica sem áudio por enquanto
    [string[]]$Chaves,                           # gera só estas chaves
    [int]$Limite = 0,                            # 0 = sem limite
    [switch]$Refazer,                            # gera de novo mesmo sem mudança no texto
    [switch]$Listar,                             # não chama a API
    [string]$Modelo = 'eleven_multilingual_v2'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$jsonPath = Join-Path $root 'Assets\Resources\DataNeeds\data_needs.json'
$outDir = Join-Path $root 'Assets\Resources\DataNeeds\Audio'
$manifestPath = Join-Path $outDir 'manifest.json'

$key = [Environment]::GetEnvironmentVariable('ELEVENLABS_API_KEY', 'User')
if (-not $key) { $key = $env:ELEVENLABS_API_KEY }
if (-not $Listar -and -not $key) { Write-Error 'Variável ELEVENLABS_API_KEY não encontrada. Rode o comando que guarda a chave.'; exit 2 }

if ($Chaves) { $Chaves = @($Chaves | ForEach-Object { $_ -split "," } | ForEach-Object { $_.Trim() } | Where-Object { $_ }) }
$voices = @{ cliente = $ClienteVoice; marina = $MarinaVoice; mascote = $MascoteVoice }

$content = [IO.File]::ReadAllText($jsonPath, [Text.Encoding]::UTF8) | ConvertFrom-Json

# ---------- monta a lista de falas na mesma ordem do roteiro
$falas = New-Object System.Collections.Generic.List[object]
function Add-Lines($prefix, $lines) {
    if ($null -eq $lines) { return }
    $i = 0
    foreach ($l in $lines) {
        if ($l.speaker -and $l.text) { $falas.Add([pscustomobject]@{ key = "${prefix}_$i"; speaker = $l.speaker; text = $l.text }) }
        $i++
    }
}
foreach ($s in $content.introSteps) { Add-Lines "intro_$($s.id)" $s.lines }
Add-Lines 'abertura' $content.meetingOpening
foreach ($m in $content.moments) {
    Add-Lines "$($m.momentId)_contexto" $m.contextLines
    foreach ($o in $m.options) { Add-Lines $o.optionId $o.responseLines }
}
Add-Lines 'encerramento' $content.meetingClosing

# ---------- o que precisa gerar
New-Item -ItemType Directory -Force $outDir | Out-Null
$manifest = @{}
if (Test-Path $manifestPath) {
    ([IO.File]::ReadAllText($manifestPath, [Text.Encoding]::UTF8) | ConvertFrom-Json).PSObject.Properties | ForEach-Object { $manifest[$_.Name] = $_.Value }
}

$todo = $falas | Where-Object {
    $v = $voices[$_.speaker]
    $file = Join-Path $outDir "$($_.key).mp3"
    $v -and (-not $Chaves -or $Chaves -contains $_.key) -and
        ($Refazer -or -not (Test-Path $file) -or $manifest[$_.key] -ne $_.text)
}
if ($Limite -gt 0) { $todo = $todo | Select-Object -First $Limite }

$chars = ($todo | ForEach-Object { $_.text.Length } | Measure-Object -Sum).Sum
Write-Host ("Falas no roteiro: {0}. A gerar agora: {1} ({2} caracteres)." -f $falas.Count, @($todo).Count, [int]$chars)

if ($Listar) {
    $todo | ForEach-Object { Write-Host ("  {0,-22} {1,-8} {2}" -f $_.key, $_.speaker, $_.text.Substring(0, [Math]::Min(60, $_.text.Length))) }
    exit 0
}

# ---------- chama a API
$ok = 0
foreach ($f in $todo) {
    $file = Join-Path $outDir "$($f.key).mp3"
    $body = @{ text = ($f.text -replace "<[^>]+>", ""); model_id = $Modelo } | ConvertTo-Json -Compress
    $uri = "https://api.elevenlabs.io/v1/text-to-speech/$($voices[$f.speaker])?output_format=mp3_44100_128"
    try {
        Invoke-WebRequest -Uri $uri -Method Post -UseBasicParsing -OutFile $file `
            -Headers @{ 'xi-api-key' = $key; 'Accept' = 'audio/mpeg' } `
            -ContentType 'application/json; charset=utf-8' -Body ([Text.Encoding]::UTF8.GetBytes($body))
        $manifest[$f.key] = $f.text
        $ok++
        Write-Host "  ok  $($f.key)"
    }
    catch {
        $msg = $_.Exception.Message
        if ($_.ErrorDetails -and $_.ErrorDetails.Message) { $msg = $_.ErrorDetails.Message }
        Write-Host "  ERRO $($f.key): $msg" -ForegroundColor Red
        if (Test-Path $file) { Remove-Item $file -Force }
        if ($msg -match 'quota|credits|401|unauthorized|not available for free') { break }
    }
    # grava o manifesto a cada fala, para não perder o que já foi gerado se algo parar no meio
    $ordered = [ordered]@{}; $manifest.Keys | Sort-Object | ForEach-Object { $ordered[$_] = $manifest[$_] }
    [IO.File]::WriteAllText($manifestPath, ($ordered | ConvertTo-Json), (New-Object Text.UTF8Encoding $false))
}

Write-Host "Geradas: $ok de $(@($todo).Count). Pasta: $outDir"
if ($ok -ne @($todo).Count) { exit 1 }
