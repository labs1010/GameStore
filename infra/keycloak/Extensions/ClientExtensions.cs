using Pulumi.Keycloak;
using Pulumi.Keycloak.OpenId;
namespace GameStore.Keycloak;
public static class ClientExtensions {
 public static void Defaults(this Client client,Realm realm,string name)=>_ = new ClientDefaultScopes(name+"-defaults",new ClientDefaultScopesArgs{RealmId=realm.Id,ClientId=client.Id,DefaultScopes={"profile","email","roles","web-origins"}});
 public static void Audience(this Client client,Realm realm,string name,string resource)=>_ = new AudienceProtocolMapper(name+"-aud-"+resource,new AudienceProtocolMapperArgs{RealmId=realm.Id,ClientId=client.Id,Name="aud-"+resource,IncludedClientAudience=resource,AddToAccessToken=true});
}
