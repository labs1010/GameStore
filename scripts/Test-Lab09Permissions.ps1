param([string]$Gateway='http://localhost:5000',[long]$CustomerId=1)
. "$PSScriptRoot/Lab09.Common.ps1"
$permissionMatrix=Import-Csv "$Root/docs/lab09/permission-results.csv"
$roles='admin','manager','user','guest';$tokens=@{};$baseTokens=@{}
foreach($role in $roles){$baseTokens[$role]=Read-Token "Paste $role access token from Authorization Code Flow";foreach($resource in 'orders-api','products-api','payments-api'){
 $expected=@($permissionMatrix | Where-Object {$_.role -eq $role -and $_.permission.StartsWith(($resource -replace '-api$','')+':') -and [int]$_.expected -ne 403} | ForEach-Object {$_.permission} | Sort-Object -Unique)
 try{$tokens["$role/$resource"]=(Get-Rpt $baseTokens[$role] $resource).access_token}catch{if(-not $_.Exception.Response -or [int]$_.Exception.Response.StatusCode -notin 400,403 -or $expected.Count){throw};$tokens["$role/$resource"]=$baseTokens[$role]}
 $claims=Decode-Token $tokens["$role/$resource"]
 $granted=@($claims.authorization.permissions | Where-Object {$_.rsname -eq $resource} | ForEach-Object {$_.scopes} | Where-Object {$_} | Sort-Object -Unique)
 if(($expected -join '|') -ne ($granted -join '|')){throw "Unexpected UMA permission set for $role / $resource"}
}}
function Send($method,$path,$token,$body=$null){$args=@{Uri="$Gateway$path";Method=$method;Headers=@{Authorization="Bearer $token"};ErrorAction='Stop'};if($null -ne $body){$args.ContentType='application/json';$args.Body=($body|ConvertTo-Json -Depth 10 -Compress)};Invoke-WebRequest @args}
function Json($response){$response.Content|ConvertFrom-Json}
function NewOrder {Json (Send POST '/orders' $tokens['admin/orders-api'] @{customerId=$CustomerId;items=@(@{gameId=1;quantity=1})})}
function NewGame {Json (Send POST '/products' $tokens['admin/products-api'] @{name='Lab09 fixture';sku=('L9-'+[Guid]::NewGuid().ToString('N').ToUpper());price=10;developerId=1;publisherId=1;genreIds=@(1);description='Demo fixture';releaseDate='2025-01-01'})}
$spec=@(
 @{m='GET';p='/orders';r='orders-api';roles=@('admin','manager','user');ok=200},
 @{m='POST';p='/orders';r='orders-api';roles=@('admin','user');ok=201},
 @{m='PUT';p='/orders/{id}';r='orders-api';roles=@('admin','manager');ok=200},
 @{m='DELETE';p='/orders/{id}';r='orders-api';roles=@('admin');ok=204},
 @{m='POST';p='/orders/{id}/approve';r='orders-api';roles=@('admin','manager');ok=204},
 @{m='GET';p='/products';r='products-api';roles=$roles;ok=200},
 @{m='POST';p='/products';r='products-api';roles=@('admin');ok=201},
 @{m='PUT';p='/products/{id}';r='products-api';roles=@('admin','manager');ok=200},
 @{m='DELETE';p='/products/{id}';r='products-api';roles=@('admin');ok=204},
 @{m='POST';p='/products/{id}/publish';r='products-api';roles=@('admin','manager');ok=200},
 @{m='GET';p='/payments';r='payments-api';roles=@('admin');ok=200},
 @{m='POST';p='/payments/process';r='payments-api';roles=@('admin');ok=200},
 @{m='POST';p='/payments/refund';r='payments-api';roles=@('admin');ok=200})
$results=foreach($entry in $spec){foreach($role in $roles){
 $path=$entry.p;$body=$null;$expected=if($role -in $entry.roles){$entry.ok}else{403};$status='NOT_RUN';$note=''
 try{
  if($path -like '/orders*' -and $path.Contains('{id}')){$fixture=NewOrder;$path=$path.Replace('{id}',[string]$fixture.id);$body=@{rowVersion=$fixture.rowVersion};if($entry.m -eq 'PUT'){$body.contactEmail='demo@example.test';$body.comment='Lab09'}}
  elseif($path -eq '/orders' -and $entry.m -eq 'POST'){$body=@{customerId=$CustomerId;items=@(@{gameId=1;quantity=1})}}
  elseif($path -like '/products*' -and $path.Contains('{id}')){$fixture=NewGame;$path=$path.Replace('{id}',[string]$fixture.id);if($entry.m -eq 'PUT'){$body=@{name='Updated fixture';price=11;developerId=1;publisherId=1;genreIds=@(1);description='Demo';releaseDate='2025-01-01';rowVersion=$fixture.rowVersion}}}
  elseif($path -eq '/products' -and $entry.m -eq 'POST'){$body=@{name='Lab09 fixture';sku=('L9-'+[Guid]::NewGuid().ToString('N').ToUpper());price=10;developerId=1;publisherId=1;genreIds=@(1);description='Demo fixture';releaseDate='2025-01-01'}}
 }catch{$note='Fixture creation failed'}
 if(-not $note){try{$status=[int](Send $entry.m $path $tokens["$role/$($entry.r)"] $body).StatusCode}catch{if($_.Exception.Response){$status=[int]$_.Exception.Response.StatusCode}else{$note='Network or client failure'}}}
 [pscustomobject]@{Role=$role;Method=$entry.m;Endpoint=$entry.p;Expected=$expected;Actual=$status;Pass=($status -eq $expected);Note=$note}
}}
$outDir=Join-Path $Root 'TestResults/lab09'
New-Item -ItemType Directory -Path $outDir -Force|Out-Null
$results|Export-Csv "$outDir/permission-results.actual.csv" -NoTypeInformation -Encoding UTF8
$results|Format-Table -AutoSize
if(@($results|Where-Object {-not $_.Pass}).Count){throw 'One or more matrix cases did not pass'}
