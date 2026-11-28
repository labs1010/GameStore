param([switch]$ReuseImages)
. "$PSScriptRoot/Lab10-Common.ps1"
Assert-Context
Assert-OtherProfileStopped $AutoNamespace
& "$PSScriptRoot/Build-Lab10Images.ps1" -Reuse:$ReuseImages
& "$PSScriptRoot/New-Lab10Secrets.ps1"
$base = "$Root/deploy/k8s"
K @('apply','-f',"$base/configmap.yaml")
foreach($name in 'sql','mongo','redis','messaging') { K @('apply','-f',"$base/infrastructure/$name.yaml") }
foreach($name in 'sql','mongo','redis','messaging') { K @('rollout','status',"deployment/$name",'--timeout=600s') }
# A completed Job stays completed, a failed Job requires inspection and explicit removal.
K @('apply','-f',"$base/infrastructure/database-init.yaml")
K @('wait','--for=condition=complete','job/database-init','--timeout=1200s')
foreach($name in 'orders-api','reviews-api','auth-api','payments-api','aggregator') { K @('apply','-f',"$base/infrastructure/$name.yaml") }
K @('apply','-f',"$base/catalog-api-deployment.yaml",'-f',"$base/catalog-api-service.yaml",'-f',"$base/gateway-deployment.yaml",'-f',"$base/gateway-service.yaml")
foreach($name in 'orders-api','catalog-api','reviews-api','auth-api','payments-api','aggregator','gateway') { K @('rollout','status',"deployment/$name",'--timeout=600s') }
K @('get','pods,services')
K @('get','deployments,pvc,jobs')
