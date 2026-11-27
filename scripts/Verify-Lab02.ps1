#requires -Version 7.0
param([string]$BaseUrl='http://localhost:5082')
$ErrorActionPreference = 'Stop'
$script:count = 0
function Request($method, $path, $expected, $body=$null) {
    $params = @{ Method=$method; Uri="$BaseUrl/api/$path"; SkipHttpErrorCheck=$true }
    if ($null -ne $body) { $params.Body=$body | ConvertTo-Json -Depth 6; $params.ContentType='application/json' }
    $response = Invoke-WebRequest @params
    if ([int]$response.StatusCode -ne $expected) { throw "$method $path expected $expected; got $($response.StatusCode): $($response.Content)" }
    $data = if ($response.Content) { $response.Content | ConvertFrom-Json -NoEnumerate }
    if ($expected -ge 400 -and ($data.status -ne $expected -or !$data.traceId)) { throw 'Invalid ProblemDetails' }
    if ($expected -eq 201 -and ([string]$response.Headers.Location -notmatch "/$($data.id)$")) { throw 'Invalid Location' }
    $script:count++
    Write-Host "$method $path -> $expected"
    return ,$data
}
$email = "lab02-$([guid]::NewGuid().ToString('N'))@example.test"
$buyer = @{fullName="O'Brien";email=$email}
$c = Request POST customers 201 $buyer
Request POST customers 409 $buyer | Out-Null
$cid = $c.id
$c = Request GET "customers/$cid" 200
if ($c.fullName -cne "O'Brien") { throw 'ADO.NET name mismatch' }
Request PUT "customers/$cid" 204 @{fullName="O'Brien Jr.";email=$email;rowVersion=$c.rowVersion} | Out-Null
$games = Request GET games 200
$first = @{gameId=$games[0].gameId;quantity=1}
$second = @{gameId=$games[1].gameId;quantity=2}
$create = @{customerId=$cid;items=@($first,$second)}
$o = Request POST orders 201 $create
if ($o.items.Count -ne 2 -or $o.items[0].unitPrice -ne $games[0].price) { throw 'Snapshot mismatch' }
$id = $o.id
Request PUT "orders/$id" 204 @{rowVersion=$o.rowVersion;contactEmail=$email;comment='demo'} | Out-Null
Request POST "orders/$id/confirm" 409 @{rowVersion=$o.rowVersion} | Out-Null
$o = Request GET "orders/$id" 200
Request POST "orders/$id/items" 204 @{rowVersion=$o.rowVersion;gameId=$games[2].gameId;quantity=1} | Out-Null
$o = Request GET "orders/$id" 200
Request POST "orders/$id/confirm" 204 @{rowVersion=$o.rowVersion} | Out-Null
$o = Request GET "orders/$id" 200
Request POST "orders/$id/confirm" 409 @{rowVersion=$o.rowVersion} | Out-Null
$history = Request GET "orders/$id/history" 200
if ($history.Count -ne 1 -or $history[0].newStatus -ne 'Submitted') { throw 'History mismatch' }
Request PATCH "orders/$id/status" 204 @{rowVersion=$o.rowVersion;status='Paid'} | Out-Null
Request GET 'orders/9223372036854775807' 404 | Out-Null
Request POST orders 404 @{customerId=[long]::MaxValue;items=@($first)} | Out-Null
Request POST orders 400 @{customerId=0;items=@()} | Out-Null
Request POST orders 404 @{customerId=$cid;items=@($first,@{gameId=[long]::MaxValue;quantity=1})} | Out-Null
$orders = Request GET orders 200
if (@($orders | Where-Object customerId -eq $cid).Count -ne 1) { throw 'Partial order persisted' }
$draft = Request POST orders 201 $create
Request DELETE "orders/$($draft.id)" 204 @{rowVersion=$draft.rowVersion} | Out-Null
Request GET "orders/$($draft.id)" 404 | Out-Null
$c = Request GET "customers/$cid" 200
Request DELETE "customers/$cid" 204 @{rowVersion=$c.rowVersion} | Out-Null
Request GET "customers/$cid" 404 | Out-Null
Request GET "orders/$id" 200 | Out-Null
Write-Host "PASS: $script:count HTTP checks. For database-level rollback evidence run scripts/Test-Sql.ps1."
