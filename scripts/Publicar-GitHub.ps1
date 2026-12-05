$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$portableGh = Join-Path $projectRoot '.tools\github\bin\gh.exe'
$ghCommand = Get-Command gh -ErrorAction SilentlyContinue
$gh = if ($ghCommand) { $ghCommand.Source } elseif (Test-Path $portableGh) { $portableGh } else { throw 'Instala GitHub CLI: winget install --id GitHub.cli --exact' }
Push-Location $projectRoot
try {
    & $gh auth status
    if ($LASTEXITCODE -ne 0) { throw "Autoriza primero: & '$gh' auth login --hostname github.com --git-protocol https --web" }
    $remoteNames = @(git remote)
    if ($remoteNames -contains 'origin') { throw 'Ya existe origin. Se detuvo para no modificar un repositorio anterior.' }
    $owner = & $gh api user --jq '.login'
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo consultar la cuenta autenticada.' }
    $repositories = @(& $gh api 'user/repos?per_page=100&affiliation=owner' --paginate --jq '.[].name')
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo consultar la disponibilidad de nombres.' }
    $name = 'medired-demo'
    $suffix = 2
    while ($repositories -contains $name) { $name = "medired-demo-$suffix"; $suffix++ }
    & $gh repo create "$owner/$name" --private --source . --remote origin --push --description 'MediRed: demo académica Tecsup de historial médico y permisos por registro. ASP.NET Core 10, Razor Pages, EF Core y SQLite.'
    if ($LASTEXITCODE -ne 0) { throw 'La creación o la subida no se completó. Revisa el resultado antes de reintentar.' }
    & $gh repo view "$owner/$name" --json url,isPrivate
} finally { Pop-Location }
