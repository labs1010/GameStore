#!/usr/bin/env python3
"""Structural checks only; do not establish compilation or runtime correctness."""
from pathlib import Path
import sys, json, zipfile, xml.etree.ElementTree as ET
root=Path(__file__).resolve().parent.parent
checks=[]
def check(name,condition):
    checks.append(bool(condition));print(('PASS ' if condition else 'FAIL ')+name)
def read(p):return (root/p).read_text(encoding='utf-8-sig')
def has(p,*terms):return all(t in read(p) for t in terms)
projects=set(root.rglob('*.csproj'))
solution={root/x.attrib['Path'] for x in ET.parse(root/'Platform.slnx').getroot().iter('Project')}
check(f'Solution project inventory: {len(projects)}',projects==solution)
graph={p:{(p.parent/r.attrib['Include']).resolve() for r in ET.parse(p).getroot().iter('ProjectReference')} for p in projects}
check('Project references resolve',all(t in projects for refs in graph.values() for t in refs))
def cycle(p,seen):return p in seen or any(cycle(t,seen|{p}) for t in graph.get(p,[]))
check('No project-reference cycle',not any(cycle(p,set()) for p in projects))
for p in root.rglob('*.json'):json.loads(p.read_text(encoding='utf-8-sig'))
check('JSON parses',True)
agg='Platform.Aggregator/Program.cs';pol='Platform.Aggregator/Resilience/ClientPolicies.cs';defaults='Platform.ServiceDefaults/Extensions.cs';cache='Platform.Caching/TwoLevelCache.cs';app='Platform.AppHost/AppHost.cs'
check('01 Standard HTTP handler, remove before custom',has(defaults,'AddStandardResilienceHandler','DisableForUnsafeHttpMethods') and read(agg).count('RemoveAllResilienceHandlers().AddStandardResilienceHandler')==6)
check('02 native gRPC retry named methods',has(pol,'ServiceConfig','MethodConfig','RetryPolicy','StatusCode.Unavailable','StatusCode.ResourceExhausted','MaxAttempts','Names.Add') and read(agg).count('ConfigureChannel')==3)
check('03 resilience + circuit state',has(pol,'MaxRetryAttempts','FailureRatio','MinimumThroughput','SamplingDuration','BreakDuration','AttemptTimeout','TotalRequestTimeout','AddCircuitBreaker','OnHalfOpened','ConfigureTelemetry') and has(agg,'AddSingleton<GrpcResilience>'))
check('04 per-service policy and justification',has(pol,'3,.3,10,3,20,4,12','5,.3,10,3,40,4,15','1,.7,5,2,5,2,4') and has('README.md','gRPC deadline','Orders обов'))
check('05 Redis degradation + L1/L2 + cache bypass',has(cache,'RedisConnectionException','RedisTimeoutException','WaitAsync','IMemoryCache','IDistributedCache','SizeLimit','CacheItemPriority','await factory(ct)') and has('Platform.Aggregator/Services/OrderAggregator.cs','Warnings.Count==0','bypass:bypassCache'))
services=[('Orders','Api','Bll','OrderMetrics','orders','sql'),('Catalog','Api','Bll','CatalogMetrics','catalog','sql'),('Reviews','WebApi','Application','ReviewMetrics','reviews','mongodb')]
for name,api,layer,metrics,prefix,db in services:
    b=f'Services/{name}/{name}.{api}';p=b+'/Program.cs';m=b+'/Metrics/'+metrics+'.cs'
    configured=has('Platform.ServiceDefaults/Lab06Extensions.cs','AddOptions<MemoryCacheOptions>("GameStoreLocal")','SizeLimit = 10_000','TrackStatistics = true')
    if name=='Reviews':
        wired=has(p,'AddLab06Cache()','AddSingleton<Reviews.Application.Caching.IReviewCache, Reviews.WebApi.Caching.ReviewCache>') and has(b+'/Caching/ReviewCache.cs','GetOrCreateAsync','InvalidateWithAggregatorAsync') and has('Services/Reviews/Reviews.Application/Caching/CacheKeys.cs','IReviewCache','InvalidateAsync')
    else:
        wired=has(p,'AddLab06Cache('+name+'.'+layer+'.Caching.ServiceCache.Create') and has(f'Services/{name}/{name}.{layer}/Caching/ServiceCache.cs','IOptionsMonitor<MemoryCacheOptions>','GameStoreLocal','IDistributedCache','CacheMetrics') and has(f'Services/{name}/{name}.{layer}/Caching/CacheKeys.cs','GetOrCreateAsync','InvalidateWithAggregatorAsync')
    check(f'05 {name} used size-limited service cache and actual adapter', configured and wired)
    check(f'06 {name} counter registration and usage',has(m,'IMeterFactory','CreateCounter<long>') and has(p,'AddSingleton<'+name+'.'+api+'.Metrics.'+metrics+'>') and any('metrics.Begin(' in f.read_text() for f in (root/b/'Controllers').glob('*.cs')))
    check(f'07 {name} histogram/gauge',has(m,'CreateHistogram<double>','CreateObservableGauge','Stopwatch','Interlocked','"operation"','"status"'))
    check(f'08 {name} database health registration',has(p,prefix+'-db','HealthStatus.Unhealthy','"database"','"'+db+'"','"ready"','FromSeconds(5)') and (root/b/'HealthChecks').is_dir())
    check(f'09 {name} Redis health registration',has(p,'redis-cache','HealthStatus.Degraded','"redis", "ready"','FromSeconds(3)'))
    check(f'10 {name} standard gRPC server health',has(p,'AddGrpcHealthChecks','MapGrpcHealthChecksService','MapService') and has(b+'/'+name+'.'+api+'.csproj','Grpc.AspNetCore.HealthChecks'))
check('06 OTLP Meter export configuration',has(defaults,'AddMeter("Polly", "Orders.Api", "Catalog.Api", "Reviews.WebApi")','UseOtlpExporter','GameStore.Cache','GameStore.Gateway'))
check('09 Redis PING and no startup hard dependency',has('Platform.ServiceDefaults/OptionalRedis.cs','PingAsync','AbortOnConnectFail = false','ConnectTimeout','BacklogPolicy.FailFast') and has(app,'Lab07:WaitForRedis'))
check('10 named gRPC health clients',has(agg,'orders-health','catalog-health','reviews-health') and has('Platform.Aggregator/HealthChecks/GrpcHealthChecks.cs','Health.HealthClient','CheckAsync','AddSeconds(2)','context.Registration.FailureStatus'))
check('11 filtered probes and sanitized JSON',has(defaults,'/health/live','/health/ready','/health/startup','/alive','ResultStatusCodes','totalDurationMs','Predicate','durationMs'))
check('12 AppHost health and DB startup barriers',read(app).count('WithHttpHealthCheck("/health/ready"')>=5 and read(app).count('WaitForCompletion(init)')==3)
check('Previous parallel aggregate + partial',has('Platform.Aggregator/Services/OrderAggregator.cs','Task.WhenAll','SemaphoreSlim(4)','OrdersUnavailableException','CancellationToken'))
check('Prior routes retained',{'orders','customers','games','genres','developers','publishers','reviews','discussions','messages','aggregator','orders-games','products-alias'} <= set(json.loads(read('Platform.ApiGateway/appsettings.json'))['ReverseProxy']['Routes']))
check('No env, bin, obj',not (root/'.env').exists() and not any(p.is_dir() for n in ['bin','obj'] for p in root.rglob(n)))
if len(sys.argv)>1:
    with zipfile.ZipFile(sys.argv[1]) as z:
        original=[n for n in z.namelist() if not n.endswith('/')]; missing=[];modified=[]
        for n in original:
            f=root/Path(n).relative_to('GameStore')
            if not f.exists():missing.append(n)
            elif f.read_bytes()!=z.read(n):modified.append(n)
        check('All original files preserved',not missing)
        check('Original DB scripts and migrations preserved byte for byte',not any('/db/' in n or '/Migrations/' in n or n.endswith('MongoMappings.cs') for n in modified))
        check('Original tests preserved byte for byte',not any(n.endswith('Tests.cs') for n in modified))
        print(f'Original files: {len(original)}, identical: {len(original)-len(modified)-len(missing)}, modified: {len(modified)}, missing: {len(missing)}')
print(f'Structural checks: {sum(checks)}/{len(checks)}; runtime NOT verified.')
sys.exit(0 if all(checks) else 1)
