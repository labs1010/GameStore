#!/usr/bin/env python3
"""Source structure assertions only: never claims C# compile or runtime verification."""
from pathlib import Path
import sys, json, zipfile, xml.etree.ElementTree as ET
root=Path(__file__).resolve().parent.parent
checks=[]
def check(name,ok):
    checks.append(bool(ok));print(('PASS ' if ok else 'FAIL ')+name)
def read(f):return (root/f).read_text(encoding='utf-8-sig')
def has(f,*terms):return all(x in read(f) for x in terms)
projects=set(root.rglob('*.csproj')); solution={root/x.attrib['Path'] for x in ET.parse(root/'Platform.slnx').getroot().iter('Project')}
check('All projects in solution, at least 23 Lab08 projects',projects==solution and len(projects)>=23)
graph={p:{(p.parent/x.attrib['Include']).resolve() for x in ET.parse(p).getroot().iter('ProjectReference')} for p in projects}
check('Project references resolve',all(x in projects for targets in graph.values() for x in targets))
def cycle(p,seen):return p in seen or any(cycle(q,seen|{p}) for q in graph.get(p,()))
check('No dependency cycle',not any(cycle(p,set()) for p in graph))
check('EventBus independent, no API refs in BLL/Application',not graph[root/'Platform.EventBus/Platform.EventBus.csproj'] and not any(q.stem.endswith(('.Api','.WebApi')) for p,targets in graph.items() if p.stem.endswith(('.Bll','.Application')) for q in targets))
for p in root.rglob('*.json'):json.loads(p.read_text(encoding='utf-8-sig'))
check('JSON syntax',True)
check('01 Aspire broker + volume + management + refs',has('Platform.AppHost/AppHost.cs','AddRabbitMQ("messaging")','.WithDataVolume().WithManagementPlugin()','catalog.WithReference(rabbit).WaitFor(rabbit)','orders.WithReference(rabbit).WaitFor(rabbit)','reviews.WithReference(rabbit).WaitFor(rabbit)'))
check('02 compatible package declarations',has('Platform.EventBus/Platform.EventBus.csproj','Aspire.RabbitMQ.Client.v7" Version="9.5.2"','RabbitMQ.Client" Version="7.1.2"') and has('Platform.AppHost/Platform.AppHost.csproj','Aspire.Hosting.RabbitMQ" Version="9.5.2"'))
for service,api in [('Orders','Orders.Api'),('Catalog','Catalog.Api'),('Reviews','Reviews.WebApi')]:
    check(f'02 {service} client registration',has(f'Services/{service}/{api}/Program.cs','AddRabbitMQClient("messaging"','AutomaticRecoveryEnabled = true','AddHostedService<TopologyService>'))
check('02 Aspire automatic health check included in ready/startup',has('Platform.ServiceDefaults/Extensions.cs','r.Name == "RabbitMQ.Client"'))
check('03 durable exchange/queues/bindings/DLX',has('Platform.EventBus/Topology/Topology.cs','ExchangeType.Topic','ExchangeType.Direct','durable: true','QueueDeclareAsync','QueueBindAsync','game.*','x-dead-letter-exchange','x-dead-letter-routing-key','orders.catalog-sync','reviews.catalog-sync'))
check('03 declare before publish',has('Platform.EventBus/Publishing/RabbitMqEventPublisher.cs','await Topology.DeclareTopologyAsync') and read('Platform.EventBus/Publishing/RabbitMqEventPublisher.cs').index('DeclareTopologyAsync') < read('Platform.EventBus/Publishing/RabbitMqEventPublisher.cs').index('BasicPublishAsync'))
check('04 event record types and metadata',has('Platform.EventBus/Events/IntegrationEvent.cs','abstract record IntegrationEvent','record GameCreatedEvent','record GamePriceChangedEvent','record GameRenamedEvent','record GameDeletedEvent','record OrderStatusChangedEvent','EventId','CorrelationId','SchemaVersion','SourceVersion'))
check('05 persistent JSON and publisher confirms',has('Platform.EventBus/Publishing/RabbitMqEventPublisher.cs','IEventPublisher','Persistent = true','ContentType = "application/json"','MessageId = e.EventId','SerializeToUtf8Bytes','publisherConfirmationsEnabled: true','publisherConfirmationTrackingEnabled: true','mandatory: e is GameEvent'))
cat=read('Services/Catalog/Catalog.Bll/GameService.cs'); orders=read('Services/Orders/Orders.Bll/OrderService.cs')
for method,event in [('CreateAsync','GameCreatedEvent'),('UpdateAsync','GameRenamedEvent'),('ChangePriceAsync','GamePriceChangedEvent'),('DeleteAsync','GameDeletedEvent')]:
    fragment=cat[cat.index(' '+method+'(',cat.index('public sealed class GameService')):]; fragment=fragment.split('    public ',1)[0]
    check(f'06 {method} save before event', 'SaveChangesAsync' in fragment and event in fragment and fragment.index('SaveChangesAsync')<fragment.index(event))
check('06 order status commit before publish',orders.index('await work.Orders.ChangeStatusAsync')<orders.index('new OrderStatusChangedEvent'))
consumer='Platform.EventBus/Consumers/CatalogEventsConsumer.cs'
check('07 live scoped consumer with manual ack',has(consumer,'BackgroundService','AsyncEventingBasicConsumer','BasicQosAsync(0, 10','autoAck: false','CreateAsyncScope','ended.Task.WaitAsync','stoppingToken'))
check('07 typed dispatch',has('Platform.EventBus/Consumers/GameEventRouter.cs','GameCreatedHandler','GamePriceChangedHandler','GameRenamedHandler','GameDeletedHandler','GetRequiredService<ITypedGameHandler'))
check('08 Ack / Nack false',has(consumer,'await ch.BasicAckAsync','await ch.BasicNackAsync','requeue: false','HandleAsync(e, ct)'))
check('09 SQL PK and transactional handler',has('db/p1/lab08-events.sql','EventId UNIQUEIDENTIFIER PRIMARY KEY','SourceVersion','IsDeleted') and has('Services/Orders/Orders.Dal/UnitOfWork.cs','UPDLOCK,HOLDLOCK','INSERT dbo.ProcessedEvents','SequenceCompareTo','Games.UpdateAsync(projection','Games.DeleteAsync(projection') and has('Services/Orders/Orders.Dal/RepositoryBase.cs','UPDATE dbo.GameSnapshots','SourceVersion < @SourceVersion','Transaction is null') and has('Services/Orders/Orders.Api/IntegrationEvents/GameProjectionHandler.cs','BeginTransactionAsync','ApplyGameSnapshotAsync','CommitAsync','RollbackAsync'))
check('09 Mongo uniqueness and replay-safe update',has('Services/Reviews/Reviews.Infrastructure/Persistence/GameNameProjection.cs','processedEvents','gameNameSnapshots','catalogSourceVersion','UpdateManyAsync','DuplicateKey') and has('db/p3/collections.js','processed_event_id_unique','unique:true'))
check('10 history retained and deleted game blocked',has('db/p1/procedures.sql','GameSnapshots WITH (UPDLOCK,HOLDLOCK) WHERE GameId=@GameId AND IsDeleted=0') and 'UPDATE dbo.OrderItems' not in read('Services/Orders/Orders.Dal/UnitOfWork.cs') and has('Services/Orders/Orders.Dal/RepositoryBase.cs','"IsDeleted=0"'))
check('10 review/discussion snapshots patch',has('Services/Reviews/Reviews.Infrastructure/Persistence/GameNameProjection.cs','"reviews", "discussions"','"gameName"','catalogSourceVersion') and has('Services/Reviews/Reviews.Infrastructure/Persistence/ReviewRepository.cs','RepairNewDocumentAsync'))
check('10 both handlers invalidate existing cache',all(has(f'Services/{s}/{a}/IntegrationEvents/GameProjectionHandler.cs','CacheKeys.InvalidateAsync') for s,a in [('Orders','Orders.Api'),('Reviews','Reviews.WebApi')]))
check('11 retry limit and confirmed queue-specific republish',has(consumer,'MaxRetries = 3','x-retry-count','BasicPublishAsync("", queue, mandatory: true','await ch.BasicAckAsync') and read(consumer).index('await retry.BasicPublishAsync')<read(consumer).index('await ch.BasicAckAsync'))
check('12 propagation and ActivitySource',has('Platform.EventBus/Tracing/TracePropagation.cs','TextMapPropagator','TraceContextPropagator','BaggagePropagator','Propagator.Inject','Propagator.Extract','Platform.Messaging') and has(consumer,'ActivityKind.Consumer') and has('Platform.EventBus/Publishing/RabbitMqEventPublisher.cs','ActivityKind.Producer') and has('Platform.ServiceDefaults/Extensions.cs','.AddSource("Platform.Messaging")'))
check('13 logs business context and elapsed',has(consumer,'LogContext.PushProperty','EventType','EventId','CorrelationId','TraceId','Queue','RoutingKey','RetryCount','GameId','ElapsedMs','logger.LogError(ex'))
check('13 actual DLQ ready count gauge not counter',has('Platform.EventBus/Consumers/TopologyService.cs','QueueDeclarePassiveAsync','info.MessageCount') and has('Platform.EventBus/Consumers/MessagingMetrics.cs','CreateObservableGauge','messaging.dlq.depth'))
check('Redis Aspire and graceful fallback configuration',has('Platform.ServiceDefaults/OptionalRedis.cs','AddRedisDistributedCache("redis"','DisableHealthChecks = true','DisableAutoActivation = true','AbortOnConnectFail = false','BacklogPolicy.FailFast'))
check('SQL upgrade and permissions wired',has('Platform.DatabaseInit/Program.cs','db/p1/lab08-events.sql','processedEvents','gameNameSnapshots') and has('scripts/orders-access.sql','GRANT SELECT, INSERT ON dbo.ProcessedEvents','GRANT UPDATE (Name, Price, SourceVersion, IsDeleted)'))
check('Required documentation and scripts',all((root/p).is_file() for p in ['docs/lab08/'+n+'.md' for n in ['implementation','acceptance-checklist','event-contracts','messaging-topology','defense','test-results']]+['docs/lab08/screenshots/README.md','scripts/Start-Lab08.ps1','scripts/Verify-Lab08.ps1','scripts/Test-Lab08Events.ps1']))
check('No .env/bin/obj',not (root/'.env').exists() and not any(p.is_dir() for n in ['bin','obj'] for p in root.rglob(n)))
if len(sys.argv)>1:
    with zipfile.ZipFile(sys.argv[1]) as z:
        names=[n for n in z.namelist() if not n.endswith('/')]; missing=[]; modified=[]
        for n in names:
            p=root/Path(n).relative_to('GameStore')
            if not p.is_file(): missing.append(n)
            elif p.read_bytes()!=z.read(n):modified.append(n)
        check('Every original file retained',not missing)
        check('Existing C# test sources and EF migrations retained unchanged',not any(n.endswith('Tests.cs') or '/Migrations/' in n for n in modified))
        print(f'Original files: {len(names)}; identical: {len(names)-len(modified)-len(missing)}; modified: {len(modified)}; missing: {len(missing)}')
print(f'Structural checks: {sum(checks)}/{len(checks)}; compile/runtime NOT verified.')
sys.exit(0 if all(checks) else 1)
