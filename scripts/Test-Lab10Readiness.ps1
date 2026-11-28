. "$PSScriptRoot/Lab10-Common.ps1"
Assert-Context
if((Read-Host 'Type STOP-LAB10-SQL to temporarily stop only Lab10 SQL') -ne 'STOP-LAB10-SQL'){throw 'Cancelled'}
K @('rollout','status','deployment/catalog-api','--timeout=180s')
$pod=(& kubectl --context docker-desktop -n $Namespace get pods -l app=catalog-api -o json | ConvertFrom-Json).items[0]
$name=$pod.metadata.name; $restarts=$pod.status.containerStatuses[0].restartCount
$p=Start-Forward "pod/$name" 18083 8080
try {
 K @('scale','deployment/sql','--replicas=0')
 K @('wait','--for=delete','pod','-l','app=sql','--timeout=180s')
 $end=(Get-Date).AddMinutes(3); $ready=200
 do { Start-Sleep 5; $ready=Get-HttpStatus 'http://127.0.0.1:18083/health/ready' } while($ready -ne 503 -and (Get-Date) -lt $end)
 $live=Get-HttpStatus 'http://127.0.0.1:18083/health/live'
 if($ready -ne 503 -or $live -ne 200){throw "Unexpected status: ready=$ready live=$live"}
 K @('wait','--for=condition=Ready=false','pod','-l','app=catalog-api','--timeout=180s')
 $now=(& kubectl --context docker-desktop -n $Namespace get pod $name -o json | ConvertFrom-Json)
 if($now.status.phase -ne 'Running' -or $now.status.containerStatuses[0].restartCount -ne $restarts){throw 'Catalog restarted or stopped'}
 $slices=(& kubectl --context docker-desktop -n $Namespace get endpointslice -l kubernetes.io/service-name=catalog-api -o json|ConvertFrom-Json).items
 if(@($slices.endpoints|Where-Object{$_.conditions.ready -eq $true}).Count -gt 0){throw 'Catalog still has ready endpoints'}
 Write-Host "Readiness=$ready Liveness=$live; Pod remains Running"
 K @('get','pods','-l','app=catalog-api')
} finally {
 if(!$p.HasExited){Stop-Process -Id $p.Id}
 K @('scale','deployment/sql','--replicas=1')
 K @('rollout','status','deployment/sql','--timeout=600s')
 K @('rollout','status','deployment/catalog-api','--timeout=600s')
}
& "$PSScriptRoot/Verify-Lab10.ps1"
