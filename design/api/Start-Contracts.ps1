$ErrorActionPreference = 'Stop'
$runtime = Join-Path $PSScriptRoot '.runtime'
New-Item -ItemType Directory -Path $runtime -Force | Out-Null
$services = 'IdentityService', 'StoreService', 'CommunityService', 'StatisticsService'
function Get-ContractDocument([string] $Url) {
    try { return Invoke-RestMethod -Uri $Url -TimeoutSec 5 }
    catch { return $null }
}
function Test-ContractDocument($Document, [string] $Service) {
    # ASCII checks also work when Windows PowerShell 5.1 reads UTF-8 without BOM.
    return $Document -and ([string]$Document.info.title).StartsWith($Service + ' ') -and ([string]$Document.info.description).StartsWith('TASK 2.4.') -and $Document.info.version -eq 'v1'
}
foreach ($service in $services) {
    $dll = Join-Path $PSScriptRoot "$service/bin/Debug/net9.0/$service.dll"
    if (-not (Test-Path -LiteralPath $dll)) { throw 'Run Build-Contracts.ps1 first.' }
}
for ($i = 0; $i -lt $services.Count; $i++) {
    $service = $services[$i]
    # Match the IPv4 loopback address configured by DesignHost.
    $url = "http://127.0.0.1:$($i + 5181)/swagger/v1/swagger.json"
    $existing = Get-ContractDocument $url
    if ($existing) {
        if (Test-ContractDocument $existing $service) { Write-Output "Already running: http://127.0.0.1:$($i + 5181)/swagger"; continue }
        throw "Port in use by another application: $url"
    }
    if (Get-NetTCPConnection -LocalPort ($i + 5181) -State Listen -ErrorAction SilentlyContinue) { throw "Port $($i + 5181) is in use; existing process was not changed." }
    $dll = Join-Path $PSScriptRoot "$service/bin/Debug/net9.0/$service.dll"
    $process = Start-Process dotnet -ArgumentList @('"' + $dll + '"') -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $runtime "$service.log") -RedirectStandardError (Join-Path $runtime "$service.err.log")
    @{ id=$process.Id; startedTicks=$process.StartTime.ToUniversalTime().Ticks.ToString(); dll=$dll } | ConvertTo-Json | Set-Content (Join-Path $runtime "$service.process.json")
    $ready = $false
    for ($attempt = 0; $attempt -lt 10; $attempt++) {
        if ($process.HasExited) { break }
        if (Test-ContractDocument (Get-ContractDocument $url) $service) { $ready = $true; break }
        Start-Sleep -Milliseconds 250
    }
    if (-not $ready) { throw "$service did not become ready. See logs in $runtime." }
    Write-Output "Started $service : http://127.0.0.1:$($i + 5181)/swagger"
}
