$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$statePath = Join-Path $projectRoot '.runtime\server.json'
if (-not (Test-Path $statePath)) { Write-Host 'No hay un proceso administrado por Iniciar.ps1.'; return }
$saved = Get-Content $statePath -Raw | ConvertFrom-Json
$processExists = Get-Process -Id $saved.ProcessId -ErrorAction SilentlyContinue
if ($processExists) {
    $running = Get-CimInstance Win32_Process -Filter "ProcessId = $($saved.ProcessId)" -ErrorAction Stop
    if (-not $running) { throw 'No se pudo comprobar el proceso guardado. No se ha detenido.' }
    if ($running.CommandLine -notlike '*MediRed.dll*' -or $running.CommandLine -notlike "*$projectRoot*") {
        throw 'El PID guardado pertenece a otro proceso. No se ha detenido.'
    }
    Stop-Process -Id $saved.ProcessId
    Wait-Process -Id $saved.ProcessId -ErrorAction SilentlyContinue
    Write-Host 'MediRed detenido.'
} else { Write-Host 'MediRed ya estaba detenido.' }
Remove-Item -LiteralPath $statePath
