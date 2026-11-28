. "$PSScriptRoot/Lab10-Common.ps1"
Assert-Context
K @('rollout','status','deployment/catalog-api','--timeout=180s')
$before=(& kubectl --context docker-desktop -n $Namespace get pods -l app=catalog-api -o json | ConvertFrom-Json).items
if(@($before).Count -ne 2 -or @($before|Where-Object{$_.status.containerStatuses[0].ready}).Count -ne 2){throw 'Expected two ready Catalog Pods'}
$victim=$before[0].metadata.name
K @('delete','pod',$victim,'--wait=true','--timeout=120s')
K @('rollout','status','deployment/catalog-api','--timeout=300s')
$after=(& kubectl --context docker-desktop -n $Namespace get pods -l app=catalog-api -o json | ConvertFrom-Json).items
if(@($after).Count -ne 2 -or @($after|Where-Object{$_.status.containerStatuses[0].ready}).Count -ne 2 -or $victim -in $after.metadata.name){throw 'Replacement not verified'}
K @('get','pods','-l','app=catalog-api')
& "$PSScriptRoot/Verify-Lab10.ps1"
