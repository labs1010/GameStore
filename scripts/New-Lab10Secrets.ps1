. "$PSScriptRoot/Lab10-Common.ps1"
Assert-Context
K @('apply','-f',"$Root/deploy/k8s/namespace.yaml")
# Atomic source of truth: credentials are generated only on first use. Never rotate against existing PVCs.
function Ensure-Secret([string]$Name,[hashtable]$Values) {
    # Pipe a locally assembled Secret to kubectl; no secret in command args, files or stdout.
    $manifest = @{apiVersion='v1';kind='Secret';metadata=@{name=$Name;namespace=$Namespace};type='Opaque';stringData=$Values} | ConvertTo-Json -Depth 8 -Compress
    # create on first use; replace without last-applied annotation on subsequent runs
    $existing = & kubectl --context docker-desktop -n $Namespace get secret $Name --ignore-not-found -o name
    if ($LASTEXITCODE -ne 0) { throw 'Secret lookup failed' }
    if ($existing) { $manifest | & kubectl --context docker-desktop -n $Namespace replace -f - | Out-Null }
    else { $manifest | & kubectl --context docker-desktop -n $Namespace create -f - | Out-Null }
    if ($LASTEXITCODE -ne 0) { throw "Cannot create $Name" }
}
$names = @('sql-admin','mongo-admin','orders-password','catalog-password','reviews-password','auth-password','rabbit-password','jwt','admin','mail')
$master = & kubectl --context docker-desktop -n $Namespace get secret lab10-credentials --ignore-not-found -o name
if ($LASTEXITCODE -ne 0) { throw 'Credential lookup failed' }
if (!$master) {
    $existingPvc = & kubectl --context docker-desktop -n $Namespace get pvc -o name
    if ($LASTEXITCODE -ne 0 -or $existingPvc) { throw 'Existing storage but credentials missing. Restore matching secrets, do not reset passwords.' }
    $fresh = @{}; foreach($key in $names){$fresh[$key]=New-RandomSecret}; $fresh['admin'] += '!'; Ensure-Secret 'lab10-credentials' $fresh
}
$v=@{}; foreach($key in $names){$v[$key]=Get-SecretValue 'lab10-credentials' $key}
function Sql([string]$Database,[string]$User,[string]$Password){"Server=sql,1433;Database=$Database;User ID=$User;Password=$Password;Encrypt=True;TrustServerCertificate=True;Connect Timeout=5"}
$rabbit = "amqp://gamestore:$($v['rabbit-password'])@messaging:5672/"
Ensure-Secret 'sql-secrets' @{'sql-admin'=$v['sql-admin']}
Ensure-Secret 'mongo-secrets' @{'mongo-admin'=$v['mongo-admin']}
Ensure-Secret 'rabbit-secrets' @{'rabbit-password'=$v['rabbit-password']}
Ensure-Secret 'initializer-secrets' @{
 'ConnectionStrings__OrdersAdmin'=(Sql 'GameStoreOrders' 'sa' $v['sql-admin']); 'ConnectionStrings__CatalogAdmin'=(Sql 'GameStoreCatalog' 'sa' $v['sql-admin']);
 'ConnectionStrings__ReviewsAdmin'="mongodb://root:$($v['mongo-admin'])@mongo:27017/GameStoreReviews?authSource=admin&serverSelectionTimeoutMS=5000&replicaSet=rs0&directConnection=true";
 'OrdersPassword'=$v['orders-password'];'CatalogPassword'=$v['catalog-password'];'ReviewsPassword'=$v['reviews-password'];'AuthPassword'=$v['auth-password']
}
Ensure-Secret 'catalog-secrets' @{'ConnectionStrings__CatalogDb'=(Sql 'GameStoreCatalog' 'gs_catalog' $v['catalog-password']);'ConnectionStrings__messaging'=$rabbit;'Jwt__SecretKey'=$v['jwt']}
Ensure-Secret 'orders-secrets' @{'ConnectionStrings__OrdersDb'=(Sql 'GameStoreOrders' 'gs_orders' $v['orders-password']);'ConnectionStrings__messaging'=$rabbit;'Jwt__SecretKey'=$v['jwt']}
Ensure-Secret 'reviews-secrets' @{'ConnectionStrings__ReviewsDb'="mongodb://gs_reviews:$($v['reviews-password'])@mongo:27017/GameStoreReviews?authSource=GameStoreReviews&serverSelectionTimeoutMS=5000&replicaSet=rs0&directConnection=true";'ConnectionStrings__messaging'=$rabbit;'Jwt__SecretKey'=$v['jwt']}
Ensure-Secret 'auth-secrets' @{'ConnectionStrings__IdentityDb'=(Sql 'GameStoreIdentity' 'gs_auth' $v['auth-password']);'Jwt__SecretKey'=$v['jwt'];'Lab09__AdminPassword'=$v['admin'];'Lab09__MailKey'=$v['mail']}
foreach($name in 'gateway','payments','aggregator'){Ensure-Secret "$name-secrets" @{'Jwt__SecretKey'=$v['jwt']}}
Write-Host 'Secrets prepared (values omitted).'
