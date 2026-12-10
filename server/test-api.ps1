param([string]$BaseUrl = 'http://localhost:5309')
$ErrorActionPreference = 'Stop'
function Assert-True([bool]$Condition, [string]$Message) {
    if (-not $Condition) {
        throw "FAIL: $Message"
    }
    Write-Host "PASS: $Message" -ForegroundColor Green
}
function Invoke-Api([string]$Method, [string]$Path, $Body = $null, [int]$ExpectedStatus = 200) {
    $parameters = @{
        Uri = "$BaseUrl$Path"
        Method = $Method
        TimeoutSec = 20
        ErrorAction = 'Stop'
    }
    if ($null -ne $Body) {
        $parameters.ContentType = 'application/json'
        $parameters.Body = $Body | ConvertTo-Json -Depth 8
    }
    try {
        $result = Invoke-RestMethod @parameters
    } catch {
        if ($null -eq $_.Exception.Response) {
            throw
        }
        $status = [int]$_.Exception.Response.StatusCode
        if ($status -ne $ExpectedStatus) {
            throw
        }
        return
    }
    if ($ExpectedStatus -ne 200) {
        throw "Expected $ExpectedStatus, but $Method $Path succeeded."
    }
    return $result
}
# This script only changes the dedicated learning table. It never resets or deletes rows.
$null = Invoke-Api 'GET' '/health'
$null = Invoke-Api 'POST' '/api/demo/initialize'
$rows = @(Invoke-Api 'GET' '/api/obligations')
$historyBefore = @(Invoke-Api 'GET' '/api/obligations/history').Count
$items = @($rows | Where-Object {
    $_.id -in 1, 2
} | ForEach-Object {
    @{
        id = $_.id
        expectedVersion = $_.version
    }
})
Assert-True ($items.Count -eq 2) 'seed rows exist'
$request = @{
    items = $items
    status = 2
    user = 'smoke-Alice'
}
$result = Invoke-Api 'POST' '/api/obligations/batch/optimistic' $request
Assert-True ($result.updated -eq 2) 'UNNEST updates both rows'
foreach ($item in $items) {
    $saved = $result.items | Where-Object {
        $_.id -eq $item.id
    }
    Assert-True ($saved.version -eq $item.expectedVersion + 1) "version increments for row $($item.id)"
}
Assert-True (@(Invoke-Api 'GET' '/api/obligations/history').Count -eq $historyBefore + 2) 'history is written with the update'
$null = Invoke-Api 'POST' '/api/obligations/batch/optimistic' $request 409
Assert-True (@(Invoke-Api 'GET' '/api/obligations/history').Count -eq $historyBefore + 2) 'stale request returns 409 without extra history'
$before = @(Invoke-Api 'GET' '/api/obligations')
$row1 = $before | Where-Object {
    $_.id -eq 1
}
$row2 = $before | Where-Object {
    $_.id -eq 2
}
$mixed = @{
    items = @(@{
        id = 1
        expectedVersion = $row1.version - 1
    }, @{
        id = 2
        expectedVersion = $row2.version
    })
    status = 3
    user = 'smoke-Bob'
}
$null = Invoke-Api 'POST' '/api/obligations/batch/optimistic' $mixed 409
$after = @(Invoke-Api 'GET' '/api/obligations')
Assert-True (($before | ConvertTo-Json -Depth 5 -Compress) -eq ($after | ConvertTo-Json -Depth 5 -Compress)) 'one stale row rolls back even the matching row'
Assert-True (@(Invoke-Api 'GET' '/api/obligations/history').Count -eq $historyBefore + 2) 'whole-batch rollback leaves no audit entries'
$duplicate = @{
    items = @(@{
        id = 1
        expectedVersion = 1
    }, @{
        id = 1
        expectedVersion = 1
    })
    status = 2
    user = 'smoke'
}
$null = Invoke-Api 'POST' '/api/obligations/batch/optimistic' $duplicate 400
$missing = @{
    items = @(@{
        id = 9223372036854775807
        expectedVersion = 1
    })
    status = 2
    user = 'smoke'
}
$null = Invoke-Api 'POST' '/api/obligations/batch/optimistic' $missing 409
Write-Host 'PASS: duplicate input rejected and missing record conflicts' -ForegroundColor Green
# Two independent clients submit the same version. Exactly one may commit.
$row = @(Invoke-Api 'GET' '/api/obligations') | Where-Object {
    $_.id -eq 3
}
$payload = @{
    items = @(@{
        id = 3
        expectedVersion = $row.version
    })
    status = 2
    user = 'concurrent-demo'
} | ConvertTo-Json -Depth 5
$jobs = @()
try {
    foreach ($index in 1..2) {
        $jobs += Start-Job -ArgumentList "$BaseUrl/api/obligations/batch/optimistic", $payload -ScriptBlock {
            param($Url, $Json)
            try {
                $null = Invoke-RestMethod -Uri $Url -Method Post -ContentType 'application/json' -Body $Json -TimeoutSec 15
                200
            } catch {
                if ($null -eq $_.Exception.Response) {
                    throw
                }
                [int]$_.Exception.Response.StatusCode
            }
        }
    }
    $null = $jobs | Wait-Job -Timeout 25
    if (@($jobs | Where-Object {
        $_.State -ne 'Completed'
    }).Count -gt 0) {
        throw 'Concurrent requests did not complete.'
    }
    $statuses = @($jobs | Receive-Job -ErrorAction Stop | Sort-Object)
    Assert-True (($statuses -join ',') -eq '200,409') 'two clients using one version produce exactly one successful commit'
} finally {
    $jobs | Stop-Job -ErrorAction SilentlyContinue
    $jobs | Remove-Job -Force -ErrorAction SilentlyContinue
}
$result = Invoke-Api 'POST' '/api/obligations/batch/pessimistic' @{
    ids = @(3)
    status = 1
    user = 'smoke-pessimistic'
    nowait = $true
}
Assert-True ($result.updated -eq 1) 'pessimistic update succeeds without a competing lock'
$result = Invoke-Api 'POST' '/api/obligations/batch/overwrite' @{
    items = @(@{
        id = 3
        expectedVersion = 1
    })
    status = 3
    user = 'smoke-overwrite'
}
Assert-True ($result.updated -eq 1) 'control endpoint accepts a stale version deliberately'
Write-Host 'API tests passed. For lock blocking/NOWAIT, run sql/lock-session-a.sql and sql/lock-session-b.sql in two connections.'
