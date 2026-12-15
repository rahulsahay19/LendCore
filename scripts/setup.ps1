$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
Set-Location $repo

docker compose up --build --detach --wait
docker compose ps
Write-Host 'LendCore is ready at http://localhost:4200'
