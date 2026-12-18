$ErrorActionPreference = 'Stop'
$services = 'IdentityService', 'StoreService', 'CommunityService', 'StatisticsService'
foreach ($service in $services) {
    dotnet build (Join-Path $PSScriptRoot "$service/$service.csproj") --ignore-failed-sources -v quiet
    if ($LASTEXITCODE -ne 0) { throw "Build failed: $service" }
    dotnet (Join-Path $PSScriptRoot "$service/bin/Debug/net9.0/$service.dll") --export (Join-Path $PSScriptRoot "openapi/$service.json")
    if ($LASTEXITCODE -ne 0) { throw "Export failed: $service" }
}
