param([string]$BaseUrl='http://localhost:5000', [switch]$ExpectPartial, [switch]$Crud, [long]$OrderId=0)
$ErrorActionPreference='Stop'
$cid = [Guid]::NewGuid().ToString()
function Request([string]$Method,[string]$Path,$Body=$null) {
    $args = @{ Method=$Method; Uri="$BaseUrl$Path"; Headers=@{'X-Correlation-Id'=$cid}; UseBasicParsing=$true; TimeoutSec=90 }
    if ($null -ne $Body) { $args.ContentType='application/json'; $args.Body=($Body | ConvertTo-Json -Depth 12 -Compress) }
    $r=Invoke-WebRequest @args
    if (@($r.Headers['X-Correlation-Id'])[0] -ne $cid) { throw "CorrelationId mismatch: $Path" }
    Write-Host "$Method $Path => $($r.StatusCode)"
    if ($r.Content -and $r.Headers['Content-Type'] -like '*json*') { return ($r.Content | ConvertFrom-Json) }
}
Request GET '/health' | Out-Null
$orders=@(Request GET '/api/orders')
if ($OrderId -eq 0) {
    $first=$orders | Select-Object -First 1
    if (!$first) { throw 'No orders found. Seed or create an order.' }
    $OrderId=$first.id
}
$order=Request GET "/api/orders/$OrderId"
if (!$ExpectPartial) {
    Request GET '/api/games?page=1' | Out-Null
    Request GET '/api/products?page=1' | Out-Null
    Request GET '/api/orders/games' | Out-Null
    Request GET '/api/reviews?page=1' | Out-Null
    Request GET '/api/genres' | Out-Null
    Request GET '/api/developers' | Out-Null
    Request GET '/api/publishers' | Out-Null
}
$result=Request GET "/api/aggregator/orders/$OrderId/full"
if ($result.order.id -ne $OrderId) { throw 'Wrong order' }
$ids=@($order.items | ForEach-Object {$_.gameId})
foreach ($game in $result.games) { if ($game.id -notin $ids) { throw 'Unexpected game' } }
foreach ($review in $result.reviews) { if ($review.gameId -notin $ids) { throw 'Unexpected review' } }
$warnings=@($result.warnings | Where-Object {$_})
if ($ExpectPartial) { if (!($warnings -match 'reviews-api')) { throw 'Expected reviews-api warning' } }
elseif ($warnings.Count -gt 0) { throw ('Unexpected warnings: '+($warnings -join '; ')) }
if ($Crud -and !$ExpectPartial) {
    $suffix=[Guid]::NewGuid().ToString('N')
    $customer=Request POST '/api/customers' @{fullName='Lab05 Test';email="lab05-$suffix@example.test"}
    try {
        $updated=Request GET "/api/customers/$($customer.id)"
        Request PUT "/api/customers/$($customer.id)" @{fullName='Lab05 Updated';email=$updated.email;rowVersion=$updated.rowVersion} | Out-Null
        $updated=Request GET "/api/customers/$($customer.id)"
        if ($updated.fullName -ne 'Lab05 Updated') { throw 'PUT did not persist' }
    } finally {
        $latest=Request GET "/api/customers/$($customer.id)"
        Request DELETE "/api/customers/$($customer.id)" @{rowVersion=$latest.rowVersion} | Out-Null
    }
    try { Request GET "/api/customers/$($customer.id)" | Out-Null; throw 'Deleted customer still available' }
    catch { if (!$_.Exception.Response -or [int]$_.Exception.Response.StatusCode -ne 404) { throw } }
}
$result | ConvertTo-Json -Depth 12
Write-Host "CorrelationId: $cid; OrderId: $OrderId"
