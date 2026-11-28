#!/usr/bin/env python3
"""Structural verification only; does not compile or execute C#. Python 3 stdlib."""
import json, re, sys, zipfile, hashlib, xml.etree.ElementTree as ET
from pathlib import Path
from collections import defaultdict
root = Path(__file__).resolve().parent.parent
checks = []
def check(label, condition):
    checks.append((label, bool(condition)))
    print(('PASS' if condition else 'FAIL') + ' ' + label)
def read(path): return (root/path).read_text(encoding='utf-8')
projects = set(root.rglob('*.csproj'))
solution = {root / x.attrib['Path'] for x in ET.parse(root/'Platform.slnx').getroot().iter('Project')}
check('01 All projects in solution', projects == solution)
graph = {}
for p in projects:
    graph[p] = {(p.parent/x.attrib['Include']).resolve() for x in ET.parse(p).getroot().iter('ProjectReference')}
check('02 Project references resolve', all(target in projects for refs in graph.values() for target in refs))
def cycle(p, stack):
    return p in stack or any(cycle(t,stack|{p}) for t in graph.get(p,()))
check('03 No dependency cycles', not any(cycle(p,set()) for p in projects))
def project(name): return next(p for p in projects if p.stem == name)
api = ['Orders.Api','Catalog.Api','Reviews.WebApi','Platform.ApiGateway','Platform.Aggregator']
defaults=project('Platform.ServiceDefaults')
check('04 All five API references + defaults independent', all(defaults in graph[project(a)] for a in api) and graph[defaults] == {project('Platform.Caching')} and not graph[project('Platform.Caching')])
check('05 Aggregator HTTP only, AppHost references all five', {defaults} <= graph[project('Platform.Aggregator')] and graph[project('Platform.Aggregator')] <= {defaults,project('Platform.Security')} and {project(a) for a in api} <= graph[project('Platform.AppHost')])
for a in api:
    program=(project(a).parent/'Program.cs').read_text()
    check('06 '+a+' middleware/defaults/health', all(x in program for x in ['AddServiceDefaults()','UseMiddleware<CorrelationIdMiddleware>()','MapDefaultEndpoints()']))
apphost=read('Platform.AppHost/AppHost.cs')
check('07 DB resources, volumes, secret parameters, initialization barrier', all(x in apphost for x in ['AddSqlServer','AddMongoDB','WithDataVolume','GameStoreOrders','GameStoreCatalog','GameStoreReviews','secret: true','WaitForCompletion(init)']) and bool(re.search(r'AddSqlServer\("sql"[^\n]+WithDataVolume',apphost)) and bool(re.search(r'AddMongoDB\("mongo"[^\n]+WithDataVolume',apphost)) and apphost.count('WaitForCompletion(init)')==3)
check('08 Runtime limited credentials', all(x in apphost for x in ['User ID=gs_orders','User ID=gs_catalog','mongodb://gs_reviews:','WithReference(ordersLimited)','WithReference(catalogLimited)','WithReference(reviewsLimited)']))
init=read('Platform.DatabaseInit/Program.cs')
check('09 DB initialization operations', all(x in init for x in ['schema.sql','procedures.sql','seed.sql','orders-access.sql','MigrateAsync','DbInitializer.SeedAsync','catalog-access.sql','IndexCreationService','gs_reviews_crud']))
proxy=json.loads(read('Platform.ApiGateway/appsettings.json'))['ReverseProxy']
routes=proxy['Routes']; clusters=proxy['Clusters']
check('10 Logical cluster destinations', {d['Address'] for c in clusters.values() for d in c['Destinations'].values()} >= {'http://orders-api/','http://catalog-api/','http://reviews-api/','http://aggregator/'})
check('11 All public routes / unique patterns', set(routes) >= {'orders','customers','games','genres','developers','publishers','reviews','discussions','messages','aggregator','orders-games'} and len({r['Match']['Path'] for r in routes.values()})==len(routes) and all(r['ClusterId'] in clusters for r in routes.values()))
# Model segment catch-all and transform behavior for representative paths (not live YARP routing).
def match(path,pattern):
    prefix=pattern.split('/{**')[0]; return path==prefix or path.startswith(prefix+'/')
def route(path):
    selected=min((r for r in routes.values() if match(path,r['Match']['Path'])),key=lambda r:r.get('Order',0))
    for tr in selected.get('Transforms',[]):
        if 'PathRemovePrefix' in tr: path=path[len(tr['PathRemovePrefix']):]
        if 'PathPrefix' in tr: path=tr['PathPrefix']+path
    return selected['ClusterId'],path
for path,expected in {'/api/games':('catalog','/api/games'),'/api/orders/games':('orders','/api/games'),'/api/orders/1':('orders','/api/orders/1'),'/api/products/1':('catalog','/api/games/1'),'/api/aggregator/orders/1/full':('aggregator','/api/aggregator/orders/1/full')}.items():
    check('12 Route model '+path,route(path)==expected)
telemetry=read('Platform.ServiceDefaults/Extensions.cs')
check('13 Telemetry wiring', all(x in telemetry for x in ['CompactJsonFormatter','writeToProviders: true','AddOpenTelemetry','UseOtlpExporter','AddSqlClientInstrumentation','AddAspNetCoreInstrumentation','AddHttpClientInstrumentation','MongoDB.Driver.Core.Extensions.DiagnosticSources','AddRuntimeInstrumentation','GameStore.Business','GameStore.Aggregator','CorrelationIdHandler','DisableForUnsafeHttpMethods']))
check('14 Mongo actual subscriber', 'new DiagnosticsActivityEventSubscriber()' in read('Services/Reviews/Reviews.Infrastructure/Persistence/MongoDbContext.cs'))
agg=read('Platform.Aggregator/Services/OrderAggregator.cs')
check('15 Aggregation static contract', all(x in agg for x in ['GameId','Task.WhenAll','CancellationToken','OrdersUnavailableException','BrokenCircuitException','TimeoutRejectedException','Warning','Distinct()']) and not any(x in agg for x in ['.Result','Task.WaitAll','.Wait()']))
check('16 No missing database scripts', all((root/p).is_file() for p in ['db/p1/schema.sql','db/p1/procedures.sql','db/p1/seed.sql','db/p2/schema.sql','db/p2/seed.sql','db/p3/collections.js','db/p3/seed.js']))
# Parse all JSON except possible commented/extended BSON examples; input fixtures are valid JSON.
for p in root.rglob('*.json'):
    try: json.loads(p.read_text(encoding='utf-8-sig'))
    except Exception as e: check('JSON '+str(p.relative_to(root)),False)
check('17 No .env, bin or obj', not (root/'.env').exists() and not any(p.is_dir() for n in ['bin','obj'] for p in root.rglob(n)))
if len(sys.argv)>1:
    with zipfile.ZipFile(sys.argv[1]) as z:
        entries=[n for n in z.namelist() if not n.endswith('/')]
        missing=[]; modified=[]; unchanged=[]
        for n in entries:
            p=root/Path(n).relative_to('GameStore')
            if not p.is_file(): missing.append(n)
            elif hashlib.sha256(p.read_bytes()).digest()!=hashlib.sha256(z.read(n)).digest(): modified.append(n)
            else: unchanged.append(n)
        check('18 Prior archive files preserved',not missing)
        print(f'Original files: {len(entries)}; unchanged: {len(unchanged)}; modified: {len(modified)}; missing: {len(missing)}')
        for n in modified: print('MODIFIED '+n)
print(f'Structural assertions: {sum(v for _,v in checks)}/{len(checks)}. Runtime verification NOT performed.')
sys.exit(0 if all(v for _,v in checks) else 1)
