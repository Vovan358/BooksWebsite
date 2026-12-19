@echo off
pushd "%~dp0"
powershell.exe -NoProfile -Command "$line = Get-Content -LiteralPath '.env' -ErrorAction Stop | Where-Object { $_ -like 'BOOTSTRAP_ADMIN=*' }; if (!$line) {throw 'Start the stand first'}; Set-Clipboard -Value ($line -split '=',2)[1] -ErrorAction Stop; Write-Host 'Password copied. Sign in as admin.'"
popd
pause
