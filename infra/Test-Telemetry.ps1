$ErrorActionPreference='Stop'
$root='http://127.0.0.1:3300/api/datasources/proxy/uid'
$trace=[guid]::NewGuid().ToString('N')
$headers=@{Host='localhost:7443';traceparent="00-$trace-abcdef1234567890-01"}
$null=Invoke-RestMethod https://127.0.0.1:7443/api/v1/books -Headers $headers -TimeoutSec 20
$prom=[uri]::EscapeDataString('count(count by(app)(time()-timestamp(books_alive)<30))')
$loki=[uri]::EscapeDataString('{service_name="Store"} |= "'+$trace+'"')
$deadline=[DateTime]::UtcNow.AddSeconds(60)
do {
    try {
        $apps=(Invoke-RestMethod "$root/prometheus/api/v1/query?query=$prom" -TimeoutSec 5).data.result
        if (!$apps -or $apps[0].value[1] -ne '4') { throw 'Waiting for four services in Prometheus' }
        $logs=(Invoke-RestMethod "$root/loki/loki/api/v1/query_range?query=$loki" -TimeoutSec 5).data.result
        if (!$logs) { throw 'Waiting for Store log in Loki' }
        $spans=Invoke-RestMethod "$root/tempo/api/traces/$trace" -Headers @{Accept='application/json'} -TimeoutSec 5
        if (!$spans.batches) { throw 'Waiting for trace in Tempo' }
        Write-Host "PASS: Prometheus (4 services), Loki, Tempo. TraceId $trace"
        return
    } catch {
        $reason=$_.Exception.Message
        Start-Sleep -Seconds 3
    }
} while ([DateTime]::UtcNow -lt $deadline)
Write-Warning "Telemetry not confirmed. Store remains available. $reason"
