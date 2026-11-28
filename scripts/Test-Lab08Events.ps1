param([string]$Catalog='http://localhost:5083',[string]$Orders='http://localhost:5082',[string]$Reviews='http://localhost:5084',[int]$TimeoutSeconds=150,[switch]$KeepDemoData)
$ErrorActionPreference='Stop'
function Call($method,$url,$body=$null){$p=@{Method=$method;Uri=$url;TimeoutSec=20;Headers=@{'X-Correlation-Id'='lab08-'+[guid]::NewGuid().ToString('N')}};if($null -ne $body){$p.ContentType='application/json';$p.Body=($body|ConvertTo-Json -Depth 10 -Compress)};Invoke-RestMethod @p}
function Eventually([scriptblock]$probe,[string]$description){$end=[datetime]::UtcNow.AddSeconds($TimeoutSeconds);do{try{if(& $probe){Write-Host "PASS: $description";return}}catch{Write-Verbose $_};Start-Sleep -Seconds 2}while([datetime]::UtcNow -lt $end);throw "Timeout: $description"}
$source=(Call GET "$Catalog/api/games?pageSize=100").items|Select-Object -First 1
if(!$source){throw 'Catalog has no seed games'}
$details=Call GET "$Catalog/api/games/$($source.id)/details"
$tag=[guid]::NewGuid().ToString('N').Substring(0,12)
$input=@{name="Lab08-$tag";sku="LAB08-$($tag.ToUpperInvariant())";price=10;developerId=$source.developerId;publisherId=$source.publisherId;description='Lab08 event demonstration';releaseDate='2025-01-01';genreIds=@($details.genres|ForEach-Object {$_.id})}
$game=$null;$review=$null;$discussion=$null;$order=$null
try{
 $game=Call POST "$Catalog/api/games" $input;$id=$game.id
 Eventually { @((Call GET "$Orders/api/games")|Where-Object {$_.gameId -eq $id -and $_.price -eq 10}).Count -eq 1 } 'Created snapshot'
 $review=Call POST "$Reviews/api/reviews" @{gameId=$id;gameName=$input.name;authorId="lab08-$tag";authorName='Lab08 QA';rating=5;text='Event test'}
 $discussion=Call POST "$Reviews/api/discussions" @{gameId=$id;gameName=$input.name;title='Lab08 QA';authorId="lab08-$tag";authorName='Lab08 QA'}
 $customer=(Call GET "$Orders/api/customers")|Select-Object -First 1
 if(!$customer){throw 'No seeded customers'}
 $order=Call POST "$Orders/api/orders" @{customerId=$customer.id;items=@(@{gameId=$id;quantity=1})}
 $order=Call GET "$Orders/api/orders/$($order.id)"
 if([decimal]$order.items[0].unitPrice -ne 10){throw 'Initial order price mismatch'}
 $game=Call PATCH "$Catalog/api/games/$id/price" @{price=17;rowVersion=$game.rowVersion}
 Eventually { @((Call GET "$Orders/api/games")|Where-Object {$_.gameId -eq $id -and $_.price -eq 17}).Count -eq 1 } 'Price replicated'
 $update=@{name="$($input.name)-Renamed";price=19;developerId=$input.developerId;publisherId=$input.publisherId;description=$input.description;releaseDate=$input.releaseDate;genreIds=$input.genreIds;rowVersion=$game.rowVersion}
 $game=Call PUT "$Catalog/api/games/$id" $update
 Eventually { @((Call GET "$Orders/api/games")|Where-Object {$_.gameId -eq $id -and $_.name -eq $update.name -and $_.price -eq 19}).Count -eq 1 } 'Combined rename/price replicated'
 Eventually { (Call GET "$Reviews/api/reviews/$($review.id)").gameName -eq $update.name -and (Call GET "$Reviews/api/discussions/$($discussion.id)").gameName -eq $update.name } 'Review and discussion names replicated'
 $history=Call GET "$Orders/api/orders/$($order.id)"
 if($history.items[0].unitPrice -ne 10 -or $history.items[0].gameName -ne $input.name){throw 'Historical order item changed'}
 Write-Host 'PASS: historical order item preserved'
 $newOrder=Call POST "$Orders/api/orders" @{customerId=$customer.id;items=@(@{gameId=$id;quantity=1})}
 if((Call GET "$Orders/api/orders/$($newOrder.id)").items[0].unitPrice -ne 19){throw 'New order price mismatch'}
 Write-Host 'PASS: new order has current price'
 if(!$KeepDemoData){Call DELETE "$Catalog/api/games/$id"|Out-Null;Eventually { @((Call GET "$Orders/api/games")|Where-Object {$_.gameId -eq $id}).Count -eq 0 } 'Deleted game hidden';if((Call GET "$Orders/api/orders/$($order.id)").items[0].unitPrice -ne 10){throw 'History lost'};Write-Host 'PASS: deletion preserves history'}
 Write-Host "Demo game ID: $id; historical order: $($order.id); review: $($review.id); discussion: $($discussion.id)"
}finally{if(!$KeepDemoData -and $null -ne $game){try{Call DELETE "$Catalog/api/games/$($game.id)"|Out-Null}catch{Write-Verbose 'Game already soft-deleted or cleanup requires manual retry'}}}
