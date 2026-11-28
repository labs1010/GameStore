using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Text.Json;
using Grpc.Core;
using Platform.Security;
namespace Platform.Aggregator.Clients;
public sealed class ServiceTokenProvider(IConfiguration configuration,IHttpContextAccessor accessor,IHttpClientFactory clients){
 private readonly ConcurrentDictionary<string,(string Token,DateTimeOffset Expires)> cache=new();
 private readonly SemaphoreSlim gate=new(1,1);
 public async Task<string?> Get(string resource,CancellationToken ct){
  var mode=Security.Mode(configuration);if(mode=="Development")return null;
  if(mode=="Identity"){
   var header=accessor.HttpContext?.Request.Headers.Authorization.ToString();
   return header?.StartsWith("Bearer ",StringComparison.OrdinalIgnoreCase)==true?header[7..]:throw new UnauthorizedAccessException("Missing user token");
  }
  if(cache.TryGetValue(resource,out var cached)&&cached.Expires>DateTimeOffset.UtcNow.AddSeconds(30))return cached.Token;
  await gate.WaitAsync(ct);
  try{
   if(cache.TryGetValue(resource,out cached)&&cached.Expires>DateTimeOffset.UtcNow.AddSeconds(30))return cached.Token;
   var authority=configuration["Authentication:Authority"]??throw new InvalidOperationException("Missing authority");
   var endpoint=authority.TrimEnd('/')+(mode=="Keycloak"?"/protocol/openid-connect/token":"/connect/token");
   var secret=configuration["OAuth:AggregatorSecret"]??throw new InvalidOperationException("Missing service secret");
   using var http=clients.CreateClient("oauth-token");
   var form=new Dictionary<string,string>{{"grant_type","client_credentials"},{"client_id","aggregator_service"},{"client_secret",secret}};
   if(mode=="IdentityServer")form["scope"]=resource.Replace("-api","")+".read";
   var result=await Request(http,endpoint,form,null,ct);
   if(mode=="Keycloak")result=await Request(http,endpoint,new(){["grant_type"]="urn:ietf:params:oauth:grant-type:uma-ticket",["audience"]=resource,["response_include_resource_name"]="true",["permission"]=resource+"#"+resource.Replace("-api","")+":read"},result.Token,ct);
   cache[resource]=(result.Token,DateTimeOffset.UtcNow.AddSeconds(result.Seconds));return result.Token;
  }finally{gate.Release();}
 }
 private static async Task<(string Token,int Seconds)> Request(HttpClient http,string url,Dictionary<string,string> form,string? bearer,CancellationToken ct){
  using var message=new HttpRequestMessage(HttpMethod.Post,url){Content=new FormUrlEncodedContent(form)};if(bearer!=null)message.Headers.Authorization=new AuthenticationHeaderValue("Bearer",bearer);
  using var response=await http.SendAsync(message,ct);if(!response.IsSuccessStatusCode)throw new UnauthorizedAccessException("Service token request rejected");
  using var doc=JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));return (doc.RootElement.GetProperty("access_token").GetString()??throw new UnauthorizedAccessException(),doc.RootElement.GetProperty("expires_in").GetInt32());
 }
 public async Task<Metadata> Metadata(string resource,CancellationToken ct){var token=await Get(resource,ct);var metadata=new Metadata();if(token!=null)metadata.Add("authorization","Bearer "+token);return metadata;}
}
public sealed class ServiceBearerHandler(ServiceTokenProvider tokens,string resource):DelegatingHandler{
 protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct){var token=await tokens.Get(resource,ct);if(token!=null)request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",token);return await base.SendAsync(request,ct);}
}
