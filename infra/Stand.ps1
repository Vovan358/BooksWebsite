param([ValidateSet('start','check','stop','prepare','build','status')] [string]$Action='start')
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
function Assert-Exit([string]$step) {
    if ($LASTEXITCODE -ne 0) { throw "$step failed (exit $LASTEXITCODE)" }
}
function Invoke-Stack {
    docker compose --env-file images.env --env-file .env @args
    Assert-Exit 'Docker Compose'
}
try {
    if ($Action -in 'prepare','start') {
        docker info --format '{{.OSType}}'
        Assert-Exit 'Docker Desktop'
        if (!(Test-Path .env)) {
            $existing = docker volume ls --filter label=com.docker.compose.project=books-stage -q
            Assert-Exit 'Check existing volumes'
            if ($existing) { throw 'Existing volumes found. Restore infra/.env before restarting.' }
            $rng=[Security.Cryptography.RandomNumberGenerator]::Create()
            $secrets=foreach ($key in 'SA','IDENTITY','COMMUNITY','STORE','BROKER','INFLUX_PASS','INFLUX_TOKEN') {
                $bytes=New-Object byte[] 32
                $rng.GetBytes($bytes)
                "$key=Aa7_$([BitConverter]::ToString($bytes).Replace('-',''))"
            }
            $rng.Dispose()
            Set-Content .env $secrets -Encoding ascii
        }
        node prepare.mjs
        Assert-Exit 'Route generation'
        node verify-contracts.mjs
        Assert-Exit 'API contract verification'
        New-Item -ItemType Directory -Force .local/tls | Out-Null
        dotnet dev-certs https --check --trust
        Assert-Exit 'Trusted .NET localhost certificate'
        dotnet dev-certs https --export-path .local/tls/site.pem --format PEM --no-password
        Assert-Exit 'PEM export'
        Push-Location ../BooksFrontend
        try {
            if (!(Test-Path node_modules/.bin/vite.cmd)) { npm.cmd ci; Assert-Exit 'npm ci' }
            npm.cmd run build -- --outDir ../infra/.local/site --emptyOutDir
            Assert-Exit 'React build'
        } finally { Pop-Location }
        Invoke-Stack config --quiet
    }
    if ($Action -in 'build','start') {
        $images=Get-Content images.env -Raw | ConvertFrom-StringData
        docker build --build-arg "SDK=$($images.SDK_IMAGE)" --build-arg "RUNTIME=$($images.RUNTIME_IMAGE)" -t books-stage-app:local ../services
        Assert-Exit 'Service build'
    }
    if ($Action -eq 'start') {
        $running = Invoke-Stack ps --services --status running
        foreach ($port in 7443,7444,3300) {
            $owner = if ($port -eq 3300) { 'lgtm' } else { 'gateway' }
            if ($owner -notin $running -and $port -in [Net.NetworkInformation.IPGlobalProperties]::GetIPGlobalProperties().GetActiveTcpListeners().Port) {
                throw "Port $port already occupied. Other processes were left running."
            }
        }
        Invoke-Stack up -d --wait --wait-timeout 240
        Invoke-Stack exec -T gateway nginx -s reload
    }
    if ($Action -in 'check','start') {
        & ./Test-Stand.ps1
    }
    if ($Action -eq 'stop') { Invoke-Stack down }
    if ($Action -eq 'status') { Invoke-Stack ps -a }
} finally { Pop-Location }
