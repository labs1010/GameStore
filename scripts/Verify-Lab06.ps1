param([string]$BaseUrl='http://localhost:5000',[long]$OrderId=0,[ValidateSet('None','Catalog','Reviews','Both','Redis')][string]$Failure='None',[switch]$PutDemo,[switch]$RunTests)
$ErrorActionPreference='Stop'
$cid=[Guid]::NewGuid().ToString()
function Request([string]$Method,[string]$Path,$Body=$null) {
    $p=@{Method=$Method;Uri="$BaseUrl$Path";Headers=@{'X-Correlation-Id'=$cid};UseBasicParsing=$true;TimeoutSec=90}
    if($null -ne $Body){$p.ContentType='application/json';$p.Body=$Body|ConvertTo-Json -Depth 15 -Compress}
    $response=Invoke-WebRequest @p
    if(@($response.Headers['X-Correlation-Id'])[0] -ne $cid){throw "CorrelationId mismatch: $Path"}
    Write-Host "$Method $Path => $($response.StatusCode)"
    if($response.Content -and $response.Headers['Content-Type'] -like '*json*'){return ($response.Content|ConvertFrom-Json)}
}
if($RunTests){Push-Location (Join-Path $PSScriptRoot '..');try {dotnet test Platform.slnx;if($LASTEXITCODE -ne 0){throw 'Tests failed'}}finally{Pop-Location}}
if($OrderId -eq 0){$order=@(Request GET '/api/orders')|Select-Object -First 1;if(!$order){throw 'No seeded order. Create one first.'};$OrderId=$order.id}
$order=Request GET "/api/orders/$OrderId"
$id=@($order.items|ForEach-Object{$_.gameId})|Select-Object -First 1
if(!$id){throw 'Choose an order containing games.'}
if($Failure -notin @('Catalog','Both')){
    $a=Request GET "/api/games/$id";$b=Request GET "/api/games/$id"
    if($a.id -ne $b.id -or $a.price -ne $b.price){throw 'Repeated GET mismatch'}
    if($PutDemo -and $Failure -eq 'None'){
        $detail=Request GET "/api/games/$id/details"
        $body=@{name=$a.name;price=([decimal]$a.price+0.01);developerId=$a.developerId;publisherId=$a.publisherId;description=$detail.description;releaseDate=$detail.releaseDate;genreIds=@($detail.genres|ForEach-Object{$_.id});rowVersion=$a.rowVersion}
        $original=[decimal]$a.price
        try {
            $updated=Request PUT "/api/games/$id" $body
            $fresh=Request GET "/api/games/$id"
            if([decimal]$fresh.price -ne [decimal]$body.price){throw 'Stale GET after PUT'}
            Write-Host 'PUT -> GET fresh value confirmed'
        }finally{
            $latest=Request GET "/api/games/$id";$body.price=$original;$body.rowVersion=$latest.rowVersion
            Request PUT "/api/games/$id" $body|Out-Null
        }
    }
}
$r=Request GET "/api/aggregator/orders/$OrderId/full?bypassCache=true"
if($r.order.id -ne $OrderId){throw 'Wrong order'}
$warnings=@($r.warnings|Where-Object{$_})
foreach($svc in @('Catalog','Reviews')){if($Failure -eq $svc -or $Failure -eq 'Both'){if(!($warnings -match "$($svc.ToLower())-api")){throw "Expected $svc warning"}}}
if($Failure -in @('None','Redis') -and $warnings.Count){throw ('Unexpected warnings: '+($warnings -join '; '))}
foreach($item in $order.items){$match=@($r.order.items|Where-Object{$_.gameId -eq $item.gameId})|Select-Object -First 1;if(!$match -or [decimal]$match.unitPrice -ne [decimal]$item.unitPrice){throw 'Historical price mismatch'}}
$r|ConvertTo-Json -Depth 15
Write-Host "CorrelationId: $cid; OrderId: $OrderId; GameId: $id. Inspect traces/logs/metrics in Aspire Dashboard."
if($Failure -eq 'None'){Request GET "/api/aggregator/orders/$OrderId/full"|Out-Null;Request GET "/api/aggregator/orders/$OrderId/full"|Out-Null}
