param(
    [string]$BaseUrl = "http://localhost:5041",
    [switch]$Demo
)

$endpoints = @(
    "$BaseUrl/api/orders/discount?amount=100&divisor=0",
    "$BaseUrl/api/users/profile?name=",
    "$BaseUrl/api/reports/parse?date=invalid"
)

function Invoke-FaultEndpoint {
    param([string]$Url)
    $timestamp = Get-Date -Format "yyyy-MM-dd HH:mm:ss"
    Write-Host "[$timestamp] Calling endpoint: $Url" -ForegroundColor Cyan
    try {
        $response = Invoke-WebRequest -Uri $Url -Method Get -UseBasicParsing -ErrorAction Stop
        Write-Host "[$timestamp] Response Status: $($response.StatusCode)" -ForegroundColor Green
    } catch {
        if ($_.Exception.Response) {
            $statusCode = [int]$_.Exception.Response.StatusCode
            Write-Host "[$timestamp] Handled expected error: HTTP $statusCode for $Url" -ForegroundColor Yellow
        } else {
            Write-Host "[$timestamp] Request failed: $_" -ForegroundColor Red
        }
    }
}

if ($Demo) {
    Write-Host "=== SIMULATE-FAULTS DEMO MODE ===" -ForegroundColor Magenta
    Write-Host "Hitting all 3 endpoints 10 seconds apart..." -ForegroundColor Magenta
    foreach ($ep in $endpoints) {
        Invoke-FaultEndpoint -Url $ep
        Write-Host "Waiting 10 seconds..." -ForegroundColor DarkGray
        Start-Sleep -Seconds 10
    }
    Write-Host "=== DEMO MODE COMPLETED ===" -ForegroundColor Magenta
} else {
    Write-Host "=== SIMULATE-FAULTS DEFAULT MODE (6 hours, interval: 35 minutes) ===" -ForegroundColor Magenta
    $duration = New-TimeSpan -Hours 6
    $interval = New-TimeSpan -Minutes 35
    $stopwatch = [System.Diagnostics.Stopwatch]::StartNew()
    $index = 0

    while ($stopwatch.Elapsed -lt $duration) {
        $ep = $endpoints[$index % $endpoints.Length]
        Invoke-FaultEndpoint -Url $ep
        $index++

        Write-Host "Waiting 35 minutes until next fault..." -ForegroundColor DarkGray
        Start-Sleep -Seconds $interval.TotalSeconds
    }
    $stopwatch.Stop()
    Write-Host "=== DEFAULT MODE COMPLETED (6 hours elapsed) ===" -ForegroundColor Magenta
}
