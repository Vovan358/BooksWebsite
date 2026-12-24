$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
    Add-Type -AssemblyName System.Net.Http
    $client = [Net.Http.HttpClient]::new()
    $client.Timeout=[TimeSpan]::FromSeconds(15)
    function Request-Stage($method,$url,$expected) {
        $request=[Net.Http.HttpRequestMessage]::new([Net.Http.HttpMethod]::new($method),$url)
        $null=$request.Headers.TryAddWithoutValidation('traceparent',('00-'+[guid]::NewGuid().ToString('N')+'-abcdef1234567890-01'))
        $response=$null
        try {
            # Compose binds IPv4 only. Keep the HTTPS name for TLS and nginx.
            if ($request.RequestUri.Scheme -eq 'https') {
                $request.Headers.Host="localhost:$($request.RequestUri.Port)"
            }
            $response=$client.SendAsync($request).GetAwaiter().GetResult()
            $body=$response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
            if ([int]$response.StatusCode -ne $expected) {
                throw "$method $url expected $expected, got $([int]$response.StatusCode) $($body.Substring(0,[Math]::Min(180,$body.Length)))"
            }
            return $body
        } catch {
            throw "Stand check failed: $method $url - $($_.Exception.GetBaseException().Message)"
        } finally {
            if ($response) { $response.Dispose() }
            $request.Dispose()
        }
    }
    $base='https://127.0.0.1:7443'
    $diag='https://127.0.0.1:7444'
    $page=Request-Stage GET "$base/" 200
    if ($page -notmatch 'src="(/assets/[^"]+\.js)"') { throw 'Missing React bundle' }
    $null=Request-Stage GET "$base$($Matches[1])" 200
    foreach ($asset in 'swagger-ui.css','swagger-ui-bundle.js') {
        $null=Request-Stage GET "$diag/store/swagger/$asset" 200
    }
    foreach ($service in 'identity','store','community','statistics') {
        $ready=Request-Stage GET "$diag/$service/health/ready" 200 | ConvertFrom-Json
        if ($ready.service -ne $service -or !$ready.checks.rabbit) { throw "Unexpected service $service" }
        $ui=Request-Stage GET "$diag/$service/swagger/index.html" 200
        $doc=Request-Stage GET "$diag/$service/swagger/openapi.json" 200 | ConvertFrom-Json
        if (!$doc.openapi -or $ui -notmatch 'Swagger') { throw "Missing Swagger for $service" }
        Write-Host "$service ready, Swagger OK, $($ready.checks | ConvertTo-Json -Compress)"
    }
    $routes=Get-Content ../design/api/routes.json -Encoding UTF8 -Raw | ConvertFrom-Json
    $private=0
    foreach ($route in $routes | Where-Object access -eq 'Service') {
        $path=$route.path -replace '\{\w+\}','1'
        $null=Request-Stage GET "$base$path" 404
        $private++
    }
    if ($private -ne 5) { throw 'Internal route counts changed' }
    $null=Request-Stage GET "$base/api/v1/profile" 401
    $null=Request-Stage GET "$base/api/v1/books" 200
    $null=Request-Stage GET "$base/api/v1/admin/orders" 401
    $null=Request-Stage GET "$base/api/v1/favorites" 401
    $null=Request-Stage GET "$base/api/v1/leaderboard" 200
    foreach ($bad in '/internal/v1/users','//internal/v1/users','/api/v1/books/1/unknown','/api/v1/books%2F1','/api/v1/unknown') {
        $null=Request-Stage GET "$base$bad" 404
    }
    $null=Request-Stage DELETE "$base/api/v1/books" 404
    $null=Request-Stage GET "$diag/internal/v1/users" 404
    Write-Host "PASS: React, four services, $private blocked internal routes, invalid paths"
    foreach ($owner in 'Identity','Store','Community') {
        $statement = "SET NOCOUNT ON; SELECT ISNULL(HAS_DBACCESS('IdentityDb'),0)+ISNULL(HAS_DBACCESS('StoreDb'),0)+ISNULL(HAS_DBACCESS('CommunityDb'),0);"
        $probe = 'export SQLCMDPASSWORD=$BOOKS_' + $owner.ToUpperInvariant() + '; exec /opt/mssql-tools18/bin/sqlcmd -S sql -C -U ' + $owner + 'App -d ' + $owner + 'Db -b -h -1 -W'
        $result = $statement | docker compose --env-file images.env --env-file .env run --rm -T --no-deps --entrypoint /bin/bash init -c $probe
        if ($LASTEXITCODE -ne 0 -or ($result -join '').Trim() -ne '1') { throw "SQL isolation: $owner" }
        Write-Host "$owner SQL access: own database only"
    }
    $grafana=Request-Stage GET 'http://127.0.0.1:3300/api/health' 200 | ConvertFrom-Json
    if ($grafana.database -ne 'ok') { throw 'Grafana DB not ready' }
    $dashboard=Request-Stage GET 'http://127.0.0.1:3300/api/dashboards/uid/books-overview' 200 | ConvertFrom-Json
    if ($dashboard.dashboard.panels.Count -lt 13) { throw 'BooksWebsite dashboard incomplete' }
    Write-Host "PASS: Grafana dashboard"
    & ./Test-Telemetry.ps1
} finally {
    if ($client) { $client.Dispose() }
    Pop-Location
}
