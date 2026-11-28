using Pulumi;
using Pulumi.Keycloak;
using Pulumi.Keycloak.OpenId;
using Pulumi.Keycloak.OpenId.Inputs;
using GameStore.Keycloak;
return await Deployment.RunAsync(()=>{
 var config=new Config();var realm=new Realm("realm",new RealmArgs{Realm="DevRealmDrivers",Enabled=true,RegistrationAllowed=false,ResetPasswordAllowed=true,RememberMe=true,LoginTheme="keycloak",AccessTokenLifespan="15m",SslRequired="external"});
 var roleNames=new[]{"admin","manager","user","guest","aggregator-service"};
 var roles=roleNames.Take(4).ToDictionary(x=>x,x=>new Role(x,new RoleArgs{RealmId=realm.Id,Name=x}));
 var servers=new[]{"orders-api","products-api","payments-api","reviews-api","aggregator-api"}.ToDictionary(x=>x,x=>ClientFactory.Resource(realm,x));
 var readerRoles=new[]{"orders-api","products-api","reviews-api"}.Select(server=>new Role(server+"-reader",new RoleArgs{RealmId=realm.Id,ClientId=servers[server].Id,Name="service-reader"})).ToArray();
 var composite=new InputList<string>();foreach(var reader in readerRoles)composite.Add(reader.Id);
 roles["aggregator-service"]=new Role("aggregator-service",new RoleArgs{RealmId=realm.Id,Name="aggregator-service",CompositeRoles=composite});
 var postman=ClientFactory.Create(realm,"postman",false,false,config.RequireSecret("postmanSecret"));var swagger=ClientFactory.Create(realm,"swagger",true,false);var aggregator=ClientFactory.Create(realm,"aggregator_service",false,true,config.RequireSecret("aggregatorSecret"));
 _=new ClientServiceAccountRealmRole("aggregator-reader",new ClientServiceAccountRealmRoleArgs{RealmId=realm.Id,ServiceAccountUserId=aggregator.ServiceAccountUserId,Role=roles["aggregator-service"].Name});
 postman.Defaults(realm,"postman");swagger.Defaults(realm,"swagger");aggregator.Defaults(realm,"aggregator");
 var matrix=new Dictionary<string,Dictionary<string,string[]>>{
 ["orders-api"]=new(){["admin"]=["read","create","update","delete","approve"],["manager"]=["read","update","approve"],["user"]=["read","create"],["aggregator-service"]=["read"]},
 ["products-api"]=new(){["admin"]=["read","create","update","delete","publish"],["manager"]=["read","update","publish"],["user"]=["read"],["guest"]=["read"],["aggregator-service"]=["read"]},
 ["payments-api"]=new(){["admin"]=["read","process","refund"]},
 ["reviews-api"]=new(){["admin"]=["read","write"],["manager"]=["read","write"],["user"]=["read","write"],["guest"]=["read"],["aggregator-service"]=["read"]},
 ["aggregator-api"]=new(){["admin"]=["read"],["manager"]=["read"],["user"]=["read"]}};
 foreach(var (server,grants) in matrix){
  var client=servers[server];
  var prefix=server.Replace("-api","");var actions=grants.Values.SelectMany(x=>x).Distinct().ToArray();
  var scopes=actions.ToDictionary(x=>x,x=>new ClientAuthorizationScope(server+"-"+x,new ClientAuthorizationScopeArgs{RealmId=realm.Id,ResourceServerId=client.ResourceServerId,Name=prefix+":"+x}));
  var scopeNames=new InputList<string>();foreach(var s in scopes.Values)scopeNames.Add(s.Name);
  var resource=new ClientAuthorizationResource(server+"-resource",new ClientAuthorizationResourceArgs{RealmId=realm.Id,ResourceServerId=client.ResourceServerId,Name=server,Scopes=scopeNames});
  var policies=grants.Keys.ToDictionary(x=>x,x=>new ClientRolePolicy(server+"-"+x,new ClientRolePolicyArgs{RealmId=realm.Id,ResourceServerId=client.ResourceServerId,Name=server+"-"+x,Type="role",Logic="POSITIVE",Roles={new ClientRolePolicyRoleArgs{Id=roles[x].Id,Required=true}}}));
  foreach(var action in actions){var allowed=new InputList<string>();foreach(var role in grants.Where(x=>x.Value.Contains(action)))allowed.Add(policies[role.Key].Id);_=new ClientAuthorizationPermission(server+"-permit-"+action,new ClientAuthorizationPermissionArgs{RealmId=realm.Id,ResourceServerId=client.ResourceServerId,Name=prefix+":"+action,Type="scope",DecisionStrategy="AFFIRMATIVE",Resources={resource.Id},Scopes={scopes[action].Id},Policies=allowed});}
  postman.Audience(realm,"postman",server);swagger.Audience(realm,"swagger",server);if(server is "orders-api" or "products-api" or "reviews-api")aggregator.Audience(realm,"aggregator",server);
 }
 foreach(var name in roleNames.Take(4)){var user=new User(name,new UserArgs{RealmId=realm.Id,Username=name,Email=name+"@example.test",FirstName=name,LastName="Demo",Enabled=true,EmailVerified=true,InitialPassword=new Pulumi.Keycloak.Inputs.UserInitialPasswordArgs{Value=config.RequireSecret("userPassword"),Temporary=true}});_=new UserRoles(name+"-roles",new UserRolesArgs{RealmId=realm.Id,UserId=user.Id,RoleIds={roles[name].Id}});}
 return new Dictionary<string,object?>{["RealmUrl"]="http://localhost:8080/realms/DevRealmDrivers",["AdminConsoleUrl"]="http://localhost:8080/admin/",["ResourceServerIds"]=servers.Keys.ToArray(),["PermissionScopes"]=matrix.SelectMany(pair=>pair.Value.Values.SelectMany(actions=>actions).Distinct().Select(action=>pair.Key.Replace("-api","")+":"+action)).ToArray(),["ClientIds"]=new[]{"postman","swagger","aggregator_service"},["ClientSecrets"]=Output.CreateSecret(Output.Tuple(postman.ClientSecret,aggregator.ClientSecret).Apply(x=>new Dictionary<string,string>{{"postman",x.Item1},{"aggregator_service",x.Item2}}))};
});
