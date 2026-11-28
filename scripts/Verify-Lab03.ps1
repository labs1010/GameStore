param([string]$BaseUrl='http://localhost:5083')
$ErrorActionPreference = 'Stop'
function Call-Api([string]$Method,[string]$Path,[int]$Expected,$Body=$null) {
    $request = @{Uri="$BaseUrl$Path";Method=$Method;UseBasicParsing=$true;ErrorAction='Stop'}
    if ($null -ne $Body) { $request.Body=($Body | ConvertTo-Json -Depth 8 -Compress); $request.ContentType='application/json' }
    try { $response=Invoke-WebRequest @request; $status=[int]$response.StatusCode }
    catch { if (!$_.Exception.Response) { throw }; $status=[int]$_.Exception.Response.StatusCode; $response=$null }
    if ($status -ne $Expected) { throw "$Method $Path expected $Expected, got $status" }
    Write-Host "PASS $status $Method $Path"
    if ($response -and $response.Content) { return ($response.Content | ConvertFrom-Json) }
}
$page=Call-Api GET '/api/games?page=2&pageSize=5' 200
if ($page.page -ne 2 -or $page.pageSize -ne 5 -or $page.totalCount -lt $page.items.Count) { throw 'Invalid pagination' }
$sku='QA-'+[Guid]::NewGuid().ToString('N').ToUpperInvariant()
$body=@{name='QA Catalog Game';sku=$sku;price=15.25;developerId=1;publisherId=1;description='QA description';releaseDate='2025-01-01';genreIds=@(1,2)}
$created=Call-Api POST '/api/games' 201 $body
$id=$created.id
try {
    $game=Call-Api GET "/api/games/$id" 200
    if ($game.sku -ne $sku) { throw 'Unexpected SKU' }
    $detail=Call-Api GET "/api/games/$id/details" 200
    if ($detail.genres.Count -ne 2) { throw 'Missing genres' }
    $null=Call-Api GET '/api/genres/1/games' 200
    $null=Call-Api GET '/api/games/recently-added?genreId=1&since=2020-01-01T00:00:00Z' 200
    $null=Call-Api GET '/api/games?search=QA&minPrice=10&maxPrice=20&genreId=1&developerId=1&publisherId=1&sortBy=price&sortDir=desc' 200
    $null=Call-Api GET '/api/games?sortBy=name&sortDir=asc&pageSize=1' 200
    $null=Call-Api GET '/api/games/by-genre/1?page=1&pageSize=5' 200
    $empty=Call-Api GET '/api/games?search=DOES-NOT-EXIST-QQQQ' 200
    if ($empty.totalCount -ne 0) { throw 'Expected empty page' }
    $null=Call-Api POST '/api/games' 409 $body
    $bad=$body.Clone(); $bad.name=''; $null=Call-Api POST '/api/games' 400 $bad
    $bad=$body.Clone(); $bad.sku='invalid sku'; $null=Call-Api POST '/api/games' 400 $bad
    $bad=$body.Clone(); $bad.price=0; $null=Call-Api POST '/api/games' 400 $bad
    $null=Call-Api GET '/api/games?page=0' 400
    $null=Call-Api GET '/api/games?minPrice=20&maxPrice=10' 400
    $null=Call-Api GET '/api/games?sortBy=unknown' 400
    $null=Call-Api GET '/api/games/9223372036854775807' 404
    $updated=$body.Clone(); $updated.Remove('sku'); $updated.name='QA Updated'; $updated.rowVersion=$game.rowVersion; $updated.genreIds=@(1)
    $after=Call-Api PUT "/api/games/$id" 200 $updated
    $new=Call-Api PATCH "/api/games/$id/price" 200 @{price=22.50;rowVersion=$after.rowVersion}
    if ($new.price -ne 22.50) { throw 'Price not updated' }
    $null=Call-Api PATCH "/api/games/$id/price" 409 @{price=33.00;rowVersion=$after.rowVersion}
} finally { $null=Call-Api DELETE "/api/games/$id" 204 }
$null=Call-Api GET "/api/games/$id" 404
Write-Host 'Catalog HTTP verification complete.'
