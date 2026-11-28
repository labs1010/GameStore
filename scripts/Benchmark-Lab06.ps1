param([ValidateSet('Protocol','Cache')][string]$Mode='Protocol',[string]$BaseUrl='http://localhost:5000',[long]$OrderId=0,[ValidateRange(5,1000)][int]$Samples=30,[string]$OutputPath=(Join-Path $PSScriptRoot '../TestResults/lab06/benchmark-local.csv'))
$ErrorActionPreference='Stop'
if($OrderId -eq 0){$first=@(Invoke-RestMethod "$BaseUrl/api/orders")|Select-Object -First 1;if(!$first){throw 'No order';};$OrderId=$first.id}
$path="$BaseUrl/api/aggregator/orders/$OrderId/full"
$servicePorts=@{orders=5082;catalog=5083;reviews=5084;aggregator=5085}
foreach($scope in $servicePorts.Keys){$stats=Invoke-RestMethod "http://localhost:$($servicePorts[$scope])/health/cache";if($Mode -eq 'Protocol' -and $stats.enabled){throw 'Restart using Start-Lab06.ps1 -DisableCache before protocol benchmark.'};if($Mode -eq 'Cache' -and !$stats.enabled){throw 'Restart without -DisableCache.'}}
function Sample([string]$url){$sw=[Diagnostics.Stopwatch]::StartNew();$result=Invoke-RestMethod -Uri $url -TimeoutSec 90;$sw.Stop();if($result.order.id -ne $OrderId -or @($result.warnings|Where-Object{$_}).Count){throw 'Incomplete result; benchmark aborted'};[pscustomobject]@{Ms=$sw.Elapsed.TotalMilliseconds;Result=$result}}
$rows=[Collections.Generic.List[object]]::new()
if($Mode -eq 'Protocol'){
    $http="$path`?transport=http&bypassCache=true";$grpc="$path`?bypassCache=true"
    1..5|ForEach-Object{Sample $http|Out-Null;Sample $grpc|Out-Null}
    $a=(Sample $http).Result|ConvertTo-Json -Depth 30 -Compress;$b=(Sample $grpc).Result|ConvertTo-Json -Depth 30 -Compress
    if($a -ne $b){throw 'REST and gRPC JSON differ; inspect data before benchmarking (including ordering/nulls).'}
    for($i=1;$i -le $Samples;$i++){
        $sequence=if($i%2){@('http','grpc')}else{@('grpc','http')}
        foreach($transport in $sequence){$url=if($transport -eq 'http'){$http}else{$grpc};$rows.Add([pscustomobject]@{Mode=$transport;Sample=$i;Ms=(Sample $url).Ms})}
    }
}else{
    # Warm the connections, then invalidate data keys in all services without restarting.
    Sample "$path`?bypassCache=true"|Out-Null
    for($i=1;$i -le $Samples;$i++){
        foreach($scope in $servicePorts.Keys){$state=Invoke-RestMethod -Method Post "http://localhost:$($servicePorts[$scope])/health/cache/reset/$scope";if($state.pending -or $state.degraded -or !$state.redisConfigured){throw 'Redis invalidation not confirmed; cannot measure cold cache'}}
        $rows.Add([pscustomobject]@{Mode='grpc-cold-cache';Sample=$i;Ms=(Sample $path).Ms})
        $rows.Add([pscustomobject]@{Mode='grpc-hot-cache';Sample=$i;Ms=(Sample $path).Ms})
    }
}
$outputParent=Split-Path -Parent $OutputPath
if($outputParent){New-Item -ItemType Directory -Path $outputParent -Force|Out-Null}
$rows|Export-Csv -Path $OutputPath -NoTypeInformation -Encoding UTF8
$rows|Group-Object Mode|ForEach-Object{
    $values=@($_.Group.Ms|Sort-Object);$n=$values.Count;$middle=[int][Math]::Floor($n/2);$median=if($n%2){$values[$middle]}else{($values[$middle-1]+$values[$middle])/2};$p95=$values[[int][Math]::Ceiling(.95*$n)-1]
    [pscustomobject]@{Mode=$_.Name;N=$n;MeanMs=[Math]::Round(($values|Measure-Object -Average).Average,3);MedianMs=[Math]::Round($median,3);P95Ms=[Math]::Round($p95,3)}
}|Format-Table -AutoSize
Write-Host "Raw measurements: $OutputPath"
