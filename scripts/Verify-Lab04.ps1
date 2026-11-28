# Запускається у другому терміналі, поки Start-Lab04.ps1 працює.
param([string]$BaseUrl='http://localhost:5084')
$ErrorActionPreference = 'Stop'
function Check($condition, [string]$message) { if (!$condition) { throw $message } }
function Call([string]$Method,[string]$Path,$Body=$null) {
    $params = @{Method=$Method;Uri="$BaseUrl$Path";UseBasicParsing=$true;ErrorAction='Stop'}
    if ($null -ne $Body) { $params.ContentType='application/json'; $params.Body=($Body | ConvertTo-Json -Compress) }
    try { $r=Invoke-WebRequest @params; return @{Status=[int]$r.StatusCode;Body=$r.Content;Headers=$r.Headers} }
    catch { if ($_.Exception.Response) { return @{Status=[int]$_.Exception.Response.StatusCode;Body=$_.ErrorDetails.Message;Headers=@{}} }; throw }
}
function Expect([string]$Method,[string]$Path,[int]$Status,$Body=$null) {
    $r=Call $Method $Path $Body; Check ($r.Status -eq $Status) "$Method $Path expected $Status, got $($r.Status)"; Write-Host "PASS $Method $Path -> $Status"; return $r
}
$null=Expect GET '/health' 200
$null=Expect GET '/api/reviews?gameId=1&page=1&pageSize=1' 200
$null=Expect GET '/api/reviews?search=тактика' 200
$null=Expect GET '/api/reviews/000000000000000000000003' 200
$null=Expect GET '/api/reviews/invalid' 400
$null=Expect GET '/api/reviews/ffffffffffffffffffffffff' 404
$body=@{gameId=1;gameName='Ashen Vale';authorId=('qa-'+[guid]::NewGuid());authorName='QA';rating=10;text='Lab04 validation test'}
$null=Expect POST '/api/reviews' 400 $body
$body.rating=5
$id=$null
try {
    $created=Expect POST '/api/reviews' 201 $body
    $dto=$created.Body | ConvertFrom-Json; $id=$dto.id; $version=$dto.version
    Check ($id -match '^[a-f0-9]{24}$') 'Invalid ObjectId'; Check ([string]$created.Headers.Location -match $id) 'Missing Location'
    $path="/api/reviews/$id"
    $null=Expect GET $path 200
    $null=Expect POST '/api/reviews' 409 $body
    $edit=@{rating=4;text='Updated';expectedVersion=$version}
    $null=Expect PUT $path 204 $edit
    $null=Expect PUT $path 409 $edit
    $null=Expect DELETE "${path}?expectedVersion=$version" 409
    $null=Expect DELETE "${path}?expectedVersion=$($version+1)" 204
    $null=Expect GET $path 404
    $id=$null
    $null=Expect GET '/api/discussions/000000000000000000000001' 200
    $null=Expect GET '/api/messages/000000000000000000000007' 200
} finally {
    if ($id) { $found=Call GET "/api/reviews/$id"; if ($found.Status -eq 200) { $v=($found.Body | ConvertFrom-Json).version; $null=Call DELETE "/api/reviews/${id}?expectedVersion=$v" } }
}
Write-Host 'PASS Lab04 HTTP smoke checks'
