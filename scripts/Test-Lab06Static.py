#!/usr/bin/env python3
"""Structural assertions only: no C# compiler, NuGet restore or runtime."""
from pathlib import Path
import sys, json, re, zipfile, xml.etree.ElementTree as ET, hashlib
root=Path(__file__).resolve().parent.parent
checks=[]
def read(p): return (root/p).read_text(encoding='utf-8-sig')
def check(name,passed):
    passed=bool(passed);checks.append(passed);print(('PASS ' if passed else 'FAIL ')+name)
def contains(p,*terms): return all(x in read(p) for x in terms)
projects=set(root.rglob('*.csproj'));solution={root/x.attrib['Path'] for x in ET.parse(root/'Platform.slnx').getroot().iter('Project')}
check(f'Project inventory ({len(projects)} projects)',projects==solution)
graph={p:{(p.parent/r.attrib['Include']).resolve() for r in ET.parse(p).getroot().iter('ProjectReference')} for p in projects}
check('Project references resolve',all(t in projects for refs in graph.values() for t in refs))
def cycle(p,seen):return p in seen or any(cycle(t,seen|{p}) for t in graph.get(p,[]))
check('No project cycles',not any(cycle(p,set()) for p in projects))
for p in root.rglob('*.json'):json.loads(p.read_text(encoding='utf-8-sig'))
check('JSON documents parse',True)
app='Platform.AppHost/AppHost.cs';cache='Platform.Caching/TwoLevelCache.cs';agg='Platform.Aggregator/Services/OrderAggregator.cs';defaults='Platform.ServiceDefaults/Extensions.cs'
services=[('Orders','Orders.Api','Orders.Bll',5082,5182),('Catalog','Catalog.Api','Catalog.Bll',5083,5183),('Reviews','Reviews.WebApi','Reviews.Application',5084,5184)]
programs=[f'Services/{d}/{a}/Program.cs' for d,a,_,_,_ in services]+['Platform.Aggregator/Program.cs']
check('01 Redis volume + four references',contains(app,'AddRedis("redis")','WithDataVolume("gamestore-lab06-redis")') and read(app).count('WithReference(redis)')==4 and all(f'{name}.WaitFor(redis)' in read(app) for name in ('orders','catalog','reviews')))
for d,a,b,r,g in services:
    p=f'Services/{d}/{a}';proto=f'{p}/Protos/{d.lower()}.proto'
    check(f'02 {d} shared Server/Client proto',contains(f'{p}/{a}.csproj','GrpcServices="Server"',f'Protos/{d.lower()}.proto') and contains('Platform.Aggregator/Platform.Aggregator.csproj',proto,'GrpcServices="Client"'))
    check(f'08 {d} proto3 with int64 and unique field tags',contains(proto,'syntax = "proto3"','int64','csharp_namespace','service') and all(len(tags)==len(set(tags)) for tags in [re.findall(r'=\s*(\d+)\s*;',x) for x in re.findall(r'message\s+\w+\s*\{([^}]*)\}',read(proto))]))
    check(f'09 {d} server adapter',contains(f'{p}/Grpc/{d}GrpcService.cs','RpcException','ServerCallContext','CancellationToken','InvalidArgument') and contains(f'{p}/Program.cs','AddGrpc','MapGrpcService'))
    check(f'HTTP/2 {d} separate endpoints',contains(f'{p}/Program.cs',f'ListenLocalhost({r}',f'ListenLocalhost({g}','HttpProtocols.Http2','HttpProtocols.Http1') and contains(app,f'targetPort: {g}', 'name: "grpc"'))
    if d=='Reviews':
        check(f'04 {d} cache integration path',contains(f'Services/{d}/{b}/Caching/CacheKeys.cs','IReviewCache','ReadAsync','InvalidateAsync') and contains(f'{p}/Caching/ReviewCache.cs','IReviewCache','GetOrCreateAsync','InvalidateWithAggregatorAsync') and contains(f'{p}/Program.cs','AddSingleton<Reviews.Application.Caching.IReviewCache, Reviews.WebApi.Caching.ReviewCache>'))
    else:
        check(f'04 {d} cache integration path',contains(f'Services/{d}/{b}/Caching/CacheKeys.cs','GetOrCreateAsync','InvalidateWithAggregatorAsync'))
check('03 bounded memory + eviction + per-entry size',contains(cache,'IMemoryCache','SizeLimit = 10_000','Size =','SlidingExpiration','AbsoluteExpirationRelativeToNow','CacheItemPriority','RegisterPostEvictionCallback'))
def ordered(text, first, second):
    return first in text and second in text and text.index(first) < text.index(second)
def method(text, name):
    start=re.search(r'public async Task(?:<[^>]+>)? '+name+r'\(',text).start()
    next_method=re.search(r'\n    (?:public|private) ',text[start+1:])
    return text[start:start+1+next_method.start()] if next_method else text[start:]
catalog=read('Services/Catalog/Catalog.Bll/GameService.cs')
orders=read('Services/Orders/Orders.Bll/OrderService.cs')
check('05 invalidation after commit/save/acknowledged writes',all(ordered(method(catalog,n),'SaveChangesAsync(ct)','CacheKeys.InvalidateAsync') for n in ('CreateAsync','UpdateAsync','ChangePriceAsync','PublishAsync','DeleteAsync')) and ordered(method(orders,'CreateAsync'),'CommitAsync(ct)','CacheKeys.InvalidateAsync') and all(ordered(p.read_text(),'await reviews.'+op,'CacheKeys.InvalidateAsync') for op in ('AddAsync','UpdateAsync','DeleteAsync') for p in (root/'Services/Reviews/Reviews.Application/Reviews/Commands').rglob({'AddAsync':'CreateReviewCommand.cs','UpdateAsync':'UpdateReviewCommand.cs','DeleteAsync':'DeleteReviewCommand.cs'}[op])))
check('06 distributed Redis registrations',all(contains(p,'AddOptionalRedis()') for p in programs) and contains('Platform.ServiceDefaults/OptionalRedis.cs','AddRedisDistributedCache("redis"','DisableHealthChecks = true') and contains(cache,'IDistributedCache'))
check('07 L1/L2/factory/expiry/fallback',contains(cache,'Local.TryGetValue','redis!.GetAsync','await factory(ct)','redis!.SetAsync','ExpiresAt','LocalVersion','pending','ct.ThrowIfCancellationRequested()'))
check('10 named typed clients',read('Platform.Aggregator/Program.cs').count('AddGrpcClient<')==6 and read('Platform.Aggregator/Program.cs').count('AddGrpcClient<Health.HealthClient>')==3 and all('http://_grpc.'+d.lower()+'-api' in read('Platform.Aggregator/Program.cs') for d,*_ in services))
check('11 parallelism/partial failures',contains(agg,'Task.WhenAll','RpcException','OrdersUnavailableException','SafeAsync','CancellationToken','Warnings'))
check('12 aggregate Redis TTL / no partial caching',contains(agg,'aggregator:order:','TimeSpan.Zero','TimeSpan.FromSeconds(30)','Warnings.Count==0'))
check('13 grpc interceptor / registration',contains('Platform.ServiceDefaults/LoggingInterceptor.cs','Interceptor','UnaryServerHandler','CorrelationId','rpc.method') and all(contains(p,'Interceptors.Add<LoggingInterceptor>') for p in programs[:3]))
check('14 Meter / export',contains('Platform.Caching/CacheMetrics.cs','IMeterFactory','cache.hits','cache.misses','cache.level') and contains(defaults,'AddMeter("GameStore.Gateway", "GameStore.Cache")'))
check('Lab05 gateway routes preserved',{'orders','customers','games','genres','developers','publishers','reviews','discussions','messages','aggregator','orders-games','products-alias'} <= set(json.loads(read('Platform.ApiGateway/appsettings.json'))['ReverseProxy']['Routes']))
check('Lab05 database initialization barriers retained',read(app).count('WaitForCompletion(init)')==3 and contains(app,'gamestore-lab05-sql','gamestore-lab05-mongo','User ID=gs_orders','User ID=gs_catalog','gs_reviews:'))
check('Lab03 SQL command logs restored',contains(defaults,'Microsoft.EntityFrameworkCore.Database.Command','LogEventLevel.Information'))
check('Clean architecture domain layers not coupled to shared platform',not any('Platform.Caching' in p.read_text() for p in projects if p.stem.endswith('.Domain')))
if len(sys.argv)>1:
    with zipfile.ZipFile(sys.argv[1]) as z:
        missing=[];changed=[];unchanged=[]
        for n in z.namelist():
            if n.endswith('/'):continue
            f=root/Path(n).relative_to('GameStore')
            if not f.is_file():missing.append(n)
            elif f.read_bytes()==z.read(n):unchanged.append(n)
            else:changed.append(n)
        check('All original files retained',not missing)
        print(f'Original files: {len(unchanged)+len(changed)+len(missing)}; unchanged: {len(unchanged)}; modified: {len(changed)}; missing: {len(missing)}')
        check('Original DB scripts, migrations, mapping and tests unchanged',not any('/db/' in n or '/Migrations/' in n or 'MongoMappings.cs' in n or (n.endswith('Tests.cs') and '/Tests/' in n) for n in changed))
        for n in changed:print('MODIFIED '+n)
check('No .env/bin/obj',not (root/'.env').exists() and not any(p.is_dir() for name in ('bin','obj') for p in root.rglob(name)))
print(f'Structural checks {sum(checks)}/{len(checks)}; runtime NOT verified.')
sys.exit(0 if all(checks) else 1)
