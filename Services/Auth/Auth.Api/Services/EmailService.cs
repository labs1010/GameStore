using System.Collections.Concurrent;
namespace Auth.Api.Services;
public sealed class EmailService(IWebHostEnvironment environment,IConfiguration configuration) {
 private readonly ConcurrentDictionary<string,(string Token,DateTimeOffset Expires)> mailbox=new();
 public void Send(string email,string purpose,string token) {
  if(!environment.IsDevelopment()||!configuration.GetValue<bool>("Lab09:MockEmail"))throw new InvalidOperationException("Development email delivery is not configured");
  mailbox[email.ToUpperInvariant()+":"+purpose]=(token,DateTimeOffset.UtcNow.AddHours(1));
 }
 public string? Read(string email,string purpose)=>mailbox.TryGetValue(email.ToUpperInvariant()+":"+purpose,out var item)&&item.Expires>DateTimeOffset.UtcNow?item.Token:null;
 public void Consume(string email,string purpose)=>mailbox.TryRemove(email.ToUpperInvariant()+":"+purpose,out _);
}
