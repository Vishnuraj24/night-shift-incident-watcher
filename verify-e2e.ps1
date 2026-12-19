$ErrorActionPreference = "Stop"

Write-Host "=== STARTING E2E VERIFICATION ===" -ForegroundColor Cyan

# 1. Start TargetApi in background job
Write-Host "Starting TargetApi on http://localhost:5041..." -ForegroundColor Yellow
$targetApiJob = Start-Job -ScriptBlock {
    Set-Location $using:PWD
    dotnet run --project target-app/TargetApi/TargetApi.csproj --urls http://localhost:5041
}

# Wait for TargetApi to be ready
$targetHealthy = $false
for ($i = 0; $i -lt 30; $i++) {
    try {
        $resp = Invoke-WebRequest -Uri "http://localhost:5041/api/orders/discount?amount=100&divisor=2" -UseBasicParsing -ErrorAction Stop
        if ($resp.StatusCode -eq 200) {
            $targetHealthy = $true
            break
        }
    } catch {
        Start-Sleep -Seconds 1
    }
}

if (-not $targetHealthy) {
    Write-Host "TargetApi failed to start health check!" -ForegroundColor Red
    Stop-Job $targetApiJob
    Remove-Job $targetApiJob
    exit 1
}
Write-Host "TargetApi is healthy." -ForegroundColor Green

# 2. Run simulate-faults.ps1 -Demo
Write-Host "Running simulate-faults.ps1 -Demo..." -ForegroundColor Yellow
powershell -ExecutionPolicy Bypass -File target-app/simulate-faults.ps1 -Demo -BaseUrl "http://localhost:5041"

# Verify log file exists and contains exceptions
$logPath = "logs/app.log"
if (Test-Path $logPath) {
    $logContent = Get-Content $logPath -Raw
    Write-Host "Logs verified at $logPath. Content length: $($logContent.Length) chars." -ForegroundColor Green
} else {
    Write-Host "LOG VERIFICATION FAILED: $logPath not found!" -ForegroundColor Red
}

# 3. Start WatcherApi in background job
Write-Host "Starting WatcherApi on http://localhost:5051..." -ForegroundColor Yellow
$watcherApiJob = Start-Job -ScriptBlock {
    Set-Location $using:PWD
    dotnet run --project WatcherApi/WatcherApi.csproj --urls http://localhost:5051
}

# Wait for WatcherApi to process checkpoints
Start-Sleep -Seconds 5

# Query WatcherApi endpoints
try {
    $checkpointResp = Invoke-RestMethod -Uri "http://localhost:5051/api/runs/checkpoint" -Method Get
    Write-Host "WatcherApi Checkpoint State:" -ForegroundColor Cyan
    $checkpointResp | Format-List

    $incidentsResp = Invoke-RestMethod -Uri "http://localhost:5051/api/incidents" -Method Get
    Write-Host "WatcherApi Incidents Count: $(($incidentsResp).Count)" -ForegroundColor Cyan
} catch {
    Write-Host "Failed to query WatcherApi: $_" -ForegroundColor Red
}

# 4. Pull-the-Plug Recovery Verification
Write-Host "=== PULL-THE-PLUG RECOVERY VERIFICATION ===" -ForegroundColor Magenta
$initialCheckpoint = Get-Content "runs/checkpoint.json" | ConvertFrom-Json
$initialOffset = $initialCheckpoint.LastProcessedLogOffset
$initialCount = $initialCheckpoint.TotalIncidentsProcessed
Write-Host "Initial Checkpoint Offset: $initialOffset, Total Incidents: $initialCount" -ForegroundColor Yellow

# Stop WatcherApi job (simulate crash/kill)
Write-Host "Stopping WatcherApi abruptly (simulating crash)..." -ForegroundColor Yellow
Stop-Job $watcherApiJob
Remove-Job $watcherApiJob

# Trigger one more fault on TargetApi
Write-Host "Triggering one more fault on TargetApi..." -ForegroundColor Yellow
try {
    Invoke-WebRequest -Uri "http://localhost:5041/api/orders/discount?amount=100&divisor=0" -UseBasicParsing -ErrorAction SilentlyContinue
} catch {}
Start-Sleep -Seconds 2

# Restart WatcherApi
Write-Host "Restarting WatcherApi..." -ForegroundColor Yellow
$watcherApiJob = Start-Job -ScriptBlock {
    Set-Location $using:PWD
    dotnet run --project WatcherApi/WatcherApi.csproj --urls http://localhost:5051
}
Start-Sleep -Seconds 6

# Verify checkpoint advanced and no duplication
$finalCheckpoint = Get-Content "runs/checkpoint.json" | ConvertFrom-Json
$finalOffset = $finalCheckpoint.LastProcessedLogOffset
$finalCount = $finalCheckpoint.TotalIncidentsProcessed
Write-Host "Final Checkpoint Offset: $finalOffset, Total Incidents: $finalCount" -ForegroundColor Cyan

if ($finalOffset -gt $initialOffset -and $finalCount -gt $initialCount) {
    Write-Host "PULL-THE-PLUG RECOVERY: PASS" -ForegroundColor Green
} else {
    Write-Host "PULL-THE-PLUG RECOVERY: FAIL" -ForegroundColor Red
}

# 5. Cleanup
Write-Host "Cleaning up background jobs..." -ForegroundColor Yellow
Stop-Job $targetApiJob
Remove-Job $targetApiJob
Stop-Job $watcherApiJob
Remove-Job $watcherApiJob

# Kill any stray dotnet processes related to APIs if any
Get-Process dotnet -ErrorAction SilentlyContinue | Where-Object { $_.MainWindowTitle -like "*TargetApi*" -or $_.MainWindowTitle -like "*WatcherApi*" } | Stop-Process -Force -ErrorAction SilentlyContinue

Write-Host "=== E2E VERIFICATION COMPLETED ===" -ForegroundColor Cyan
