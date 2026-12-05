$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
& (Join-Path $PSScriptRoot 'Detener.ps1')
Push-Location $projectRoot
try {
    dotnet build --nologo
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo compilar.' }
    dotnet 'bin\Debug\net10.0\MediRed.dll' --reset-demo
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo restaurar la demo.' }
} finally { Pop-Location }
& (Join-Path $PSScriptRoot 'Iniciar.ps1') -SinCompilar
