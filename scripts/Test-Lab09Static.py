#!/usr/bin/env python3
"""Static source checks only. These are not a compiler, integration tests or autograder."""
from pathlib import Path
import json, csv, re, sys, zipfile, xml.etree.ElementTree as ET
root=Path(__file__).resolve().parent.parent
checks=[]
def read(p):return (root/p).read_text(encoding='utf-8-sig')
def check(name,condition):checks.append(bool(condition));print(('PASS ' if condition else 'FAIL ')+name)
def has(p,*terms):return all(x in read(p) for x in terms)
projects=set(root.rglob('*.csproj'));solution={root/x.attrib['Path'] for x in ET.parse(root/'Platform.slnx').getroot().iter('Project')}
check('Solution inventory', projects==solution and len(projects)==28)
graph={p:{(p.parent/x.attrib['Include']).resolve() for x in ET.parse(p).getroot().iter('ProjectReference')} for p in projects}
check('All references resolve',all(t in projects for refs in graph.values() for t in refs))
def cycle(p,seen):return p in seen or any(cycle(t,seen|{p}) for t in graph.get(p,()))
check('No project cycles',not any(cycle(p,set()) for p in projects))
for p in root.rglob('*.json'):json.loads(p.read_text(encoding='utf-8-sig'))
check('All JSON parsed',True)
a='Services/Auth/Auth.Api/';h='Platform.AppHost/AppHost.cs';s='Platform.Security/Security.cs';c=a+'Controllers/AuthController.cs';u=a+'Controllers/UsersController.cs'
check('01 ASP.NET Identity and separate database',has(a+'Program.cs','AddIdentity<ApplicationUser,IdentityRole>','AddEntityFrameworkStores','AddDefaultTokenProviders','IdentityDb') and has(h,'AddDatabase("IdentityDb")','WithReference(authDb)'))
check('01 Migration, designer and snapshot',len(list((root/a/'Migrations').glob('*.cs')))==3 and has(a+'Migrations/20261128000900_InitialIdentity.cs','AspNetUsers','AspNetRoles','RefreshTokens','CREATE UNIQUE INDEX'))
check('02 Access/refresh lifetimes and SQL locking',has(a+'Services/JwtTokenService.cs','AddMinutes(15)','AddDays(7)','UPDLOCK,HOLDLOCK','BeginTransactionAsync','CommitAsync','FamilyId','SHA256.HashData'))
check('02 Cookie and CSRF',has(c,'HttpOnly=true','Secure=true','SameSiteMode.Strict','X-CSRF-Protection','Sec-Fetch-Site'))
check('03 Required auth endpoints',all(f'HttpPost("{ep}")' in read(c) for ep in ['register','login','refresh-token','revoke-token','logout','verify-email','resend-verification','forgot-password','reset-password','change-password']))
check('04 Identity email/password operations',has(c,'GenerateEmailConfirmationTokenAsync','ConfirmEmailAsync','GeneratePasswordResetTokenAsync','ResetPasswordAsync','ChangePasswordAsync','RevokeAll'))
check('05 User endpoints and role guards',len(re.findall(r'\[Http(Get|Put|Post|Delete)',read(u)))==8 and has(u,'Authorize(Roles="Admin")','Own(id)','GetRolesAsync','AddToRoleAsync','RemoveFromRoleAsync'))
proxy=json.loads(read('Platform.ApiGateway/appsettings.json'))['ReverseProxy']['Routes']
check('06 Gateway auth/users/aliases',all(x in proxy for x in ['auth','users','orders-short','products-short','payments']) and all(any(t.get('RequestHeaderRemove')=='X-User-Id' for t in route.get('Transforms',[])) for route in proxy.values()))
check('06 Local JWT and default secure mode',has(s,'AddJwtBearer','ValidateIssuer=true','ValidateAudience=true','ValidateLifetime=true','RequireSignedTokens=true','?? "Keycloak"','Development only'))
check('07 Duende EF stores',has('Platform.IdentityServer/Program.cs','AddIdentityServer','AddAspNetIdentity','AddConfigurationStore','AddOperationalStore') and has(h,'AddDatabase("IdentityServerDb")','identityserver-sql'))
check('07 UI and migration tooling',all((root/p).is_file() for p in ['Platform.IdentityServer/Views/Account/Login.cshtml','Platform.IdentityServer/Views/Account/Logout.cshtml','Platform.IdentityServer/Views/Consent/Index.cshtml','scripts/Initialize-Lab09Migrations.ps1']) and has('scripts/Initialize-Lab09Migrations.ps1','ConfigurationDbContext','PersistedGrantDbContext'))
check('08 Three OAuth clients and scope resources',has('Platform.IdentityServer/Configuration/OAuthConfig.cs','ApiResource','ApiScope','ClientId="postman"','ClientId="aggregator_service"','ClientId="swagger"','RequirePkce=true','GrantTypes.ClientCredentials'))
check('09 scope and roles checked',has(s,'FindAll("scope")','Scope(permission)','IsRole(user','Machine(user,mode)'))
check('09 REST/gRPC token delivery',has('Platform.Aggregator/Clients/ServiceTokenProvider.cs','client_credentials','uma-ticket','SemaphoreSlim','Expires','Authorization') and has('Platform.Aggregator/Clients/GrpcClients.cs','headers:headers'))
check('10 Aspire Keycloak integration',has(h,'AddKeycloak("keycloak",8080','WithDataVolume("gamestore-lab09-keycloak")','DevRealmDrivers','WithReference(keycloak)'))
check('11 Pulumi role matrix and resource policies',has('infra/keycloak/Program.cs','DevRealmDrivers','ClientAuthorizationScope','ClientAuthorizationResource','ClientRolePolicy','ClientAuthorizationPermission','orders-api','products-api','payments-api'))
check('12 Pulumi clients and users',has('infra/keycloak/Program.cs','ClientFactory.Create','new User(','new UserRoles','Temporary=true','RequireSecret','ClientSecrets'))
check('13 permission handler parses resource and scope',has(s,'PermissionRequirement','PermissionAuthorizationHandler','RequirePermissionAttribute','GetProperty("permissions")','GetProperty("rsname")','GetProperty("scopes")'))
for folder,kind,terms in [('Orders/Orders.Api','orders',['read','create','update','delete','approve']),('Catalog/Catalog.Api','products',['read','create','update','delete','publish']),('Payments/Payments.Api','payments',['read','process','refund'])]:
 controller='\n'.join(p.read_text() for p in (root/'Services'/folder/'Controllers').glob('*.cs'));check('13 '+kind+' permission attributes',all(f'RequirePermission("{kind}:{term}")' in controller for term in terms))
check('Ownership and secure aggregate bypass',has('Services/Orders/Orders.Api/Controllers/OrdersController.cs','Security.Owns','CustomerId') and has('Services/Orders/Orders.Api/Grpc/OrdersGrpcService.cs','Security.Owns','PermissionDenied') and has('Platform.Aggregator/Controllers/AggregatorController.cs','Security.Owns','ReadAsync') and has('Platform.Aggregator/Services/OrderAggregator.cs','authorizeCustomer(order.CustomerId)'))
with open(root/'docs/lab09/permission-results.csv') as f:matrix=list(csv.DictReader(f))
check('Matrix 52 unexecuted cases',len(matrix)==52 and len({(x['role'],x['method'],x['endpoint']) for x in matrix})==52 and all(x['status']=='NOT_RUN' and x['actual']=='' for x in matrix))
coll=json.loads(read('docs/lab09/postman/GameStore-Lab09.postman_collection.json'))
check('Postman all flows and matrix requests',len(coll['item'])==6 and sum(len(x['item']) for x in coll['item'])==94)
check('No actual credentials or token evidence in collection',all(not x['value'] for x in json.loads(read('docs/lab09/postman/GameStore-Lab09.postman_environment.json'))['values'] if x['type']=='secret'))
check('No built artifacts or local secrets',not(root/'.env').exists() and not any(p.is_dir() for n in ['bin','obj','.pulumi'] for p in root.rglob(n)))
if len(sys.argv)>1:
 with zipfile.ZipFile(sys.argv[1]) as z:
  original=[n for n in z.namelist() if not n.endswith('/')];missing=[];changed=[]
  for n in original:
   p=root/Path(n).relative_to('GameStore')
   if not p.is_file():missing.append(n)
   elif p.read_bytes()!=z.read(n):changed.append(n)
  check('All original Lab08 files retained',not missing)
  print(f'Original files: {len(original)}; modified: {len(changed)}; unchanged: {len(original)-len(missing)-len(changed)}; missing: {len(missing)}')
print(f'Structural checks: {sum(checks)}/{len(checks)}; compilation and runtime not verified.')
sys.exit(0 if all(checks) else 1)
