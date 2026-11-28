using System.Security.Cryptography;
using System.Text;
using Platform.Security;
using Microsoft.AspNetCore.Mvc;
using Platform.Aggregator.DTOs;
using Platform.Aggregator.Clients;
using Platform.Aggregator.Services;
namespace Platform.Aggregator.Controllers;
[ApiController, Route("api/aggregator/orders")]
public sealed class AggregatorController(OrderAggregator aggregator, IWebHostEnvironment environment, IServiceProvider services, IConfiguration configuration) : ControllerBase
{
    [RequirePermission("aggregator:read")]
    [HttpGet("{id:long}/full")]
    public async Task<ActionResult<FullOrderDto>> Full(long id, CancellationToken ct, [FromQuery] bool bypassCache=false, [FromQuery] string? transport=null)
    {
        if (id <= 0) return BadRequest();
        if(Security.Legacy(configuration) && environment.IsDevelopment() && transport=="http")
            aggregator=new OrderAggregator(services.GetRequiredService<OrdersClient>(),services.GetRequiredService<CatalogClient>(),services.GetRequiredService<ReviewsClient>(),services.GetRequiredService<ILogger<OrderAggregator>>());
        if(Security.Legacy(configuration) && environment.IsDevelopment() && transport=="http-baseline")
        {
            var factory=services.GetRequiredService<IHttpClientFactory>();
            aggregator=new OrderAggregator(new OrdersClient(factory.CreateClient("orders-baseline"),services.GetRequiredService<ILogger<OrdersClient>>()),new CatalogClient(factory.CreateClient("catalog-baseline"),services.GetRequiredService<ILogger<CatalogClient>>()),new ReviewsClient(factory.CreateClient("reviews-baseline"),services.GetRequiredService<ILogger<ReviewsClient>>()),services.GetRequiredService<ILogger<OrderAggregator>>());
        }
        try { var mode=Security.Mode(configuration); if(!Security.Legacy(configuration) && Security.Machine(User,mode))return Forbid();
            FullOrderDto? result;
            if (Security.Legacy(configuration)) result = await aggregator.GetFullOrderAsync(id, ct, environment.IsDevelopment() && bypassCache);
            else
            {
                bool Owns(long customerId) => Security.Owns(User, configuration, customerId);
                var authorization = Request.Headers.Authorization.ToString();
                // Only an authenticated bearer request gets a private cache partition.
                if (User.Identity?.IsAuthenticated == true && authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                {
                    var partition = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(mode + "\n" + authorization[7..].Trim())));
                    result = await aggregator.GetAuthorizedFullOrderAsync(id, partition, Owns, ct);
                }
                else result = await aggregator.ReadAsync(id, ct, Owns);
            }
            return result is null ? NotFound() : Ok(result); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (Grpc.Core.RpcException ex) when(ex.StatusCode==Grpc.Core.StatusCode.PermissionDenied || ex.StatusCode==Grpc.Core.StatusCode.Unauthenticated) { return StatusCode(ex.StatusCode==Grpc.Core.StatusCode.Unauthenticated?401:403); }
        catch (HttpRequestException ex) when(ex.StatusCode==System.Net.HttpStatusCode.Forbidden || ex.StatusCode==System.Net.HttpStatusCode.Unauthorized) { return StatusCode((int)ex.StatusCode.Value); }
        catch (OrdersUnavailableException) { return Problem(statusCode: 503, title: "Orders service unavailable"); }
    }
}
