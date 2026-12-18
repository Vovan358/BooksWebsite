$ErrorActionPreference = 'Stop'
foreach ($file in Get-ChildItem (Join-Path $PSScriptRoot '.runtime') -Filter '*.process.json' -ErrorAction SilentlyContinue) {
    $saved = Get-Content -LiteralPath $file.FullName | ConvertFrom-Json
    $process = Get-Process -Id $saved.id -ErrorAction SilentlyContinue
    if ($process -and $process.ProcessName -eq 'dotnet' -and $process.StartTime.ToUniversalTime().Ticks.ToString() -eq $saved.startedTicks) {
        Stop-Process -Id $process.Id
        $process.WaitForExit(5000) | Out-Null
    }
    Remove-Item -LiteralPath $file.FullName
}
