# Запускає WebApi на http://localhost:5080. Ctrl+C зупиняє сервер.
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
dotnet run --project src/HotelManagement.WebApi -- --urls http://localhost:5080
exit $LASTEXITCODE
