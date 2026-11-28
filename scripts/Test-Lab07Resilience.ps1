param([long]$OrderId=0,[string]$BaseUrl='http://localhost:5000',[string]$ReviewsUrl='http://localhost:5084',[int]$Count=6,[string]$OutputDir=(Join-Path $PSScriptRoot '../docs/lab07/evidence'))
$ErrorActionPreference='Stop'
if($OrderId -eq 0){$OrderId=@(Invoke-RestMethod "$BaseUrl/api/orders"|Where-Object{$_.id -gt 0})[0].id}
if(!$OrderId){throw 'Select an order containing games'}
$order=Invoke-RestMethod "$BaseUrl/api/orders/$OrderId"
if(!@($order.items).Count){throw 'Select an order containing games'}
function Set-Fault($mode){Invoke-RestMethod "$ReviewsUrl/lab07/fault/$mode" -Method Post -TimeoutSec 5|Out-Null}
function Probe($transport,$scenario){
    $sw=[Diagnostics.Stopwatch]::StartNew();$code=0;$partial=$false;$cid=[Guid]::NewGuid().ToString()
    try{$r=Invoke-WebRequest "$BaseUrl/api/aggregator/orders/$OrderId/full?bypassCache=true&transport=$transport" -Headers @{'X-Correlation-Id'=$cid} -UseBasicParsing -TimeoutSec 90;$code=[int]$r.StatusCode;$partial=@(($r.Content|ConvertFrom-Json).warnings|Where-Object{$_}).Count -gt 0}
    catch{if($_.Exception.Response){$code=[int]$_.Exception.Response.StatusCode}}
    $sw.Stop();[pscustomobject]@{scenario=$scenario;transport=$transport;status=$code;partial=$partial;ms=$sw.Elapsed.TotalMilliseconds;correlationId=$cid}
}
$rows=@()
try{
    Set-Fault once;1..$Count|ForEach-Object{$rows+=Probe 'http-baseline' 'transient'}
    Set-Fault once;1..$Count|ForEach-Object{$rows+=Probe 'http' 'transient'}
    Set-Fault fail;1..([Math]::Max(8,$Count))|ForEach-Object{$rows+=Probe 'http' 'persistent'}
    Set-Fault off;Start-Sleep -Seconds 16;$rows+=Probe 'http' 'recovery'
    Set-Fault delay;$rows+=Probe 'http' 'timeout'
}finally{Set-Fault off}
New-Item -ItemType Directory -Path $OutputDir -Force|Out-Null
$rows|Export-Csv (Join-Path $OutputDir 'resilience-requests.csv') -NoTypeInformation
$summary=$rows|Group-Object scenario,transport|ForEach-Object{$v=@($_.Group.ms|Sort-Object);$n=$v.Count;$ok=@($_.Group|Where-Object{$_.status -eq 200 -and !$_.partial}).Count;$part=@($_.Group|Where-Object{$_.status -eq 200 -and $_.partial}).Count;[pscustomobject]@{scenario=$_.Name;requests=$n;full=$ok;partial=$part;errors=$n-$ok-$part;fullPct=100*$ok/$n;partialPct=100*$part/$n;avgMs=($v|Measure-Object -Average).Average;p95Ms=$v[[Math]::Ceiling(.95*$n)-1]}}
$summary|Export-Csv (Join-Path $OutputDir 'resilience-summary.csv') -NoTypeInformation
$summary|Format-Table -AutoSize
Write-Host 'Use correlation IDs and Dashboard Polly events for measured retry/circuit counts; CSV does not infer them.'
