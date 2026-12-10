# Запускає консольні перевірки Domain, Application та SQLite. Сервер API не потрібен.
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
dotnet run --project tests/HotelManagement.Checks
exit $LASTEXITCODE
