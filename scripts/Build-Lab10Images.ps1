param([switch]$Reuse)
. "$PSScriptRoot/Lab10-Common.ps1"
Run docker @('info','--format','{{.ServerVersion}}')
$drive = (Get-Item $Root).PSDrive
if ($null -ne $drive.Free -and $drive.Free -lt 12GB) { throw 'Less than 12 GB free on project drive. Check Docker Desktop disk location as well.' }
$images = [ordered]@{
 'catalog-api'='Services/Catalog/Catalog.Api/Dockerfile'; 'gateway'='Platform.ApiGateway/Dockerfile';
 'orders-api'='Services/Orders/Orders.Api/Dockerfile'; 'reviews-api'='Services/Reviews/Reviews.WebApi/Dockerfile';
 'aggregator'='Platform.Aggregator/Dockerfile'; 'auth-api'='Services/Auth/Auth.Api/Dockerfile';
 'payments-api'='Services/Payments/Payments.Api/Dockerfile'; 'database-init'='Platform.DatabaseInit/Dockerfile'
}
Push-Location $Root
try { foreach ($name in $images.Keys) {
 $tag = "${name}:v1"
 if ($Reuse) { & docker image inspect $tag 2>$null | Out-Null; if ($LASTEXITCODE -eq 0) { continue } }
 Run docker @('build','-t',$tag,'-f',$images[$name],'.')
} } finally { Pop-Location }
