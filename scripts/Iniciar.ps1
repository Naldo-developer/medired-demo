param([switch]$SinCompilar)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
Push-Location $projectRoot
try {
    if (Test-Path '.runtime\server.json') {
        $saved = Get-Content '.runtime\server.json' -Raw | ConvertFrom-Json
        $running = Get-CimInstance Win32_Process -Filter "ProcessId = $($saved.ProcessId)" -ErrorAction SilentlyContinue
        if ($running -and $running.CommandLine -like '*MediRed.dll*' -and $running.CommandLine -like "*$projectRoot*") {
            Write-Host 'MediRed ya está ejecutándose: http://localhost:5180'
            return
        }
    }
    if (-not $SinCompilar) {
        dotnet build --nologo
        if ($LASTEXITCODE -ne 0) { throw 'No se pudo compilar MediRed.' }
    }
    New-Item -ItemType Directory -Path '.runtime' -Force | Out-Null
    $dll = Join-Path $projectRoot 'bin\Debug\net10.0\MediRed.dll'
    if (-not (Test-Path $dll)) { throw 'Compila primero el proyecto con dotnet build.' }
    $serverProcess = Start-Process -FilePath (Get-Command dotnet).Source -ArgumentList @('"' + $dll + '"', '--urls', 'http://localhost:5180') -WorkingDirectory $projectRoot -WindowStyle Hidden -RedirectStandardOutput '.runtime\server.log' -RedirectStandardError '.runtime\server-error.log' -PassThru
    @{ ProcessId = $serverProcess.Id; Url = 'http://localhost:5180' } | ConvertTo-Json | Set-Content '.runtime\server.json'
    for ($attempt = 0; $attempt -lt 40; $attempt++) {
        if ($serverProcess.HasExited) { throw "MediRed terminó al iniciar. Revisa .runtime\server-error.log" }
        try {
            $response = Invoke-WebRequest 'http://localhost:5180/Login' -UseBasicParsing -TimeoutSec 2
            if ($response.StatusCode -eq 200 -and $response.Content -match 'Entrar como Luc') {
                Write-Host "MediRed disponible en http://localhost:5180 (PID $($serverProcess.Id))"
                return
            }
        } catch { Start-Sleep -Milliseconds 300 }
    }
    throw 'La aplicación no respondió. Revisa los archivos .runtime\server*.log.'
} finally { Pop-Location }
