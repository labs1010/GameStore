"""Independent checks for regression-sensitive structures and the 52-case permission model.
Does not execute C#, T-SQL, HTTP, MongoDB, Pulumi or Kubernetes.
"""
from pathlib import Path
from collections import defaultdict
import re, csv, json, xml.etree.ElementTree as ET
root=Path(__file__).resolve().parent.parent
checks=[]
def read(path): return (root/path).read_text(encoding='utf-8-sig')
def check(name,ok):
    checks.append(bool(ok));print(('PASS ' if ok else 'FAIL ')+name)
projects=list(root.rglob('*.csproj')); pkgs=defaultdict(set)
for p in projects:
    for x in ET.parse(p).findall('.//PackageReference'): pkgs[x.attrib['Include']].add(x.attrib.get('Version',''))
check(f'{len(projects)} project files, {len(pkgs)} direct package names, one declared version per package',all(len(v)==1 for v in pkgs.values()))
# SQL transaction ownership and historical price preservation: inspect actual procedure bodies.
sql=read('db/p1/procedures.sql')
procs=dict(re.findall(r'CREATE OR ALTER PROCEDURE dbo\.(\w+)(.*?)(?=\nGO\s*(?:\n|$))',sql,re.S))
check('Lab01 six stored procedures',set(procs)=={'usp_CreateOrder','usp_GetOrder','usp_UpdateOrder','usp_SoftDeleteOrder','usp_AddOrderItem','usp_ChangeOrderStatus'})
for name,body in procs.items():
    check(name+' transaction ownership',all(x in body for x in ('SET XACT_ABORT ON','@@TRANCOUNT','BEGIN TRY','BEGIN CATCH','IF @OwnsTransaction = 1 COMMIT','IF @OwnsTransaction = 1 AND XACT_STATE() <> 0 ROLLBACK','THROW')))
check('Order projections do not rewrite history', 'UPDATE dbo.OrderItems' not in read('Services/Orders/Orders.Dal/UnitOfWork.cs') and 'UnitPrice' in procs['usp_AddOrderItem'])
contract=read('Services/Orders/Orders.Dal/Contracts.cs');repo=read('Services/Orders/Orders.Dal/OrderRepository.cs')
base=read('Services/Orders/Orders.Dal/RepositoryBase.cs');uow=read('Services/Orders/Orders.Dal/UnitOfWork.cs')
check('Lab02 generic CRUD shared by two Dapper repositories; stored procedure and RowVersion preserved', all(x in contract for x in ('IGenericRepository<T>', 'Task<long> AddAsync(T entity', 'Task UpdateAsync(T entity', 'Task DeleteAsync(T entity', 'IOrderRepository : IMutableRepository<Order>', 'IGameSnapshotRepository : IGenericRepository<GameSnapshot>')) and all(x in base for x in ('BaseDapperRepository<T>','Connection.ExecuteScalarAsync<long>(Insert','Connection.ExecuteAsync(Change','SourceVersion < @SourceVersion','Transaction is null','CheckAffectedRows')) and all(x in repo for x in ('BaseDapperRepository<Order>','dbo.usp_CreateOrder','dbo.usp_UpdateOrder','dbo.usp_SoftDeleteOrder','entity.RowVersion')) and all(x in uow for x in ('Games.AddAsync(projection','Games.UpdateAsync(projection','Games.DeleteAsync(projection','INSERT dbo.ProcessedEvents')) and 'UPDATE dbo.OrderItems' not in base)
check('Lab03 publication EF model and snapshot aligned',all('IsPublished' in read(p) and 'ValueGeneratedNever' in read(p) for p in ('Services/Catalog/Catalog.Dal/Configurations/GameConfiguration.cs','Services/Catalog/Catalog.Dal/Migrations/AppDbContextModelSnapshot.cs','Services/Catalog/Catalog.Dal/Migrations/20261128000900_GamePublication.cs')))
# Source model of Pulumi permissions vs the instructor matrix recorded independently in CSV.
pulumi=read('infra/keycloak/Program.cs')
servers={}
for server,body in re.findall(r'\["([a-z]+-api)"\]=new\(\)\{([^}]+)\}',pulumi):
    servers[server]={role:set(re.findall(r'"([^\"]+)"',actions)) for role,actions in re.findall(r'\["([\w-]+)"\]=\[([^\]]+)\]',body)}
rows=list(csv.DictReader((root/'docs/lab09/permission-results.csv').open(encoding='utf-8')))
controllers={}
for folder,name in [('Orders/Orders.Api','orders'),('Catalog/Catalog.Api','products'),('Payments/Payments.Api','payments')]:
    controllers[name]='\n'.join(p.read_text() for p in (root/'Services'/folder/'Controllers').glob('*.cs'))
matched=0
for row in rows:
    resource,action=row['permission'].split(':'); allowed=action in servers.get(resource+'-api',{}).get(row['role'],set())
    expected=int(row['expected'])!=403
    if allowed==expected and f'RequirePermission("{row["permission"]}")' in controllers[resource]:matched+=1
check(f'Lab09 Pulumi role/grant model and endpoint attributes: {matched}/52 expected cases',len(rows)==52 and matched==52)
check('Pulumi service role composites',all(x in pulumi for x in ('CompositeRoles=composite','reader.Id','ServiceAccountUserId=aggregator.ServiceAccountUserId')))
validator=read('Platform.IdentityServer/Configuration/RoleScopeValidator.cs')
check('IdP token-time role and live user scope validation',all(x in validator for x in ('FindByIdAsync','IsInRoleAsync','invalid_scope','orders.create','client_credentials','aggregator_service')) and 'orders.write' not in validator and 'payments.refund' not in validator)
check('Scope split and role validator registration','"orders:create" => "orders.create"' in read('Platform.Security/Security.cs') and 'AddCustomTokenRequestValidator' in read('Platform.IdentityServer/Program.cs'))
cache=read('Platform.Caching/TwoLevelCache.cs')
check('Cross-replica generation lookup before L1 hit',cache.index('await RemoteVersion(scope,ct)')<cache.index('Local.TryGetValue') and 'canUseLocal &&' in cache and 'remoteVersion}:{key}' in cache)
projection=read('Services/Reviews/Reviews.Infrastructure/Persistence/GameNameProjection.cs')
check('Mongo transactional path plus standalone recovery',all(x in projection for x in ('hello.Contains("setName")','WithTransactionAsync','WriteConcern.WMajority','ApplyCoreAsync','session is null','catalogSourceVersion','ProcessedEvents.InsertOneAsync(session')))
print(f'Final static assertions: {sum(checks)}/{len(checks)}; HTTP matrix NOT executed.')
raise SystemExit(0 if all(checks) else 1)
