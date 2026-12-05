$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
Push-Location $projectRoot
try {
    # Explicit test command: starts and ends with the original disposable demo scenario.
    & "$PSScriptRoot\Restaurar-Demo.ps1"
    node tests/workflow.mjs initial
    if ($LASTEXITCODE -ne 0) { throw 'Fallo en el recorrido inicial.' }
    & "$PSScriptRoot\Detener.ps1"
    & "$PSScriptRoot\Iniciar.ps1" -SinCompilar
    node tests/workflow.mjs persist
    if ($LASTEXITCODE -ne 0) { throw 'Fallo de persistencia o revocacion.' }
    & "$PSScriptRoot\Detener.ps1"
    & "$PSScriptRoot\Iniciar.ps1" -SinCompilar
    node tests/workflow.mjs revoked-restart
    if ($LASTEXITCODE -ne 0) { throw 'Fallo de revocacion tras reinicio.' }
    & "$PSScriptRoot\Restaurar-Demo.ps1"
    Write-Host 'Todas las pruebas pasaron. Escenario restaurado y MediRed activo.'
} finally { Pop-Location }
