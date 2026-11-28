param([string]$Authority='https://localhost:5091',[string]$Gateway='https://localhost:5001')
. "$PSScriptRoot/Lab09.Common.ps1"
$secrets=Get-Lab09Secrets
$discovery=Invoke-RestMethod "$Authority/.well-known/openid-configuration"
if($discovery.issuer -ne $Authority){throw 'Discovery issuer mismatch'}
$token=Invoke-RestMethod -Uri $discovery.token_endpoint -Method Post -Body @{grant_type='client_credentials';client_id='aggregator_service';client_secret=$secrets['Parameters:oauth-aggregator'];scope='orders.read products.read reviews.read'}
$claims=Decode-Token $token.access_token
if($claims.sub){throw 'Machine token contains user sub'}
if('orders_api' -notin @($claims.aud)){throw 'Incorrect audience'}
Invoke-RestMethod "$Gateway/api/orders/1" -Headers @{Authorization="Bearer $($token.access_token)"}|Out-Null
Write-Host 'Discovery and client credentials validated. Authorization Code + PKCE: complete in Postman using collection and record real responses.'
