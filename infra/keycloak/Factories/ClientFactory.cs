using Pulumi;
using Pulumi.Keycloak;
using Pulumi.Keycloak.OpenId;
using Pulumi.Keycloak.OpenId.Inputs;
namespace GameStore.Keycloak;
public static class ClientFactory {
 public static Client Create(Realm realm,string name,bool publicClient,bool machine,Input<string>? secret=null)=>new(name,new ClientArgs{RealmId=realm.Id,ClientId=name,AccessType=publicClient?"PUBLIC":"CONFIDENTIAL",ClientSecret=secret!,StandardFlowEnabled=!machine,DirectAccessGrantsEnabled=false,ServiceAccountsEnabled=machine,PkceCodeChallengeMethod=machine?null!:"S256",ValidRedirectUris=machine?new InputList<string>():name=="postman"?new InputList<string>{"https://oauth.pstmn.io/v1/callback","https://oauth.pstmn.io/v1/browser-callback"}:new InputList<string>{"http://localhost:5082/swagger/oauth2-redirect.html","http://localhost:5083/swagger/oauth2-redirect.html","http://localhost:5084/swagger/oauth2-redirect.html"}});
 public static Client Resource(Realm realm,string name)=>new(name,new ClientArgs{RealmId=realm.Id,ClientId=name,AccessType="CONFIDENTIAL",StandardFlowEnabled=false,DirectAccessGrantsEnabled=false,ServiceAccountsEnabled=true,Authorization=new ClientAuthorizationArgs{PolicyEnforcementMode="ENFORCING",DecisionStrategy="UNANIMOUS",KeepDefaults=false,AllowRemoteResourceManagement=false}});
}
