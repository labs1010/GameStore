using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using Platform.Aggregator.DTOs;
namespace Platform.Aggregator.Clients;
public interface IOrdersClient { Task<OrderDto?> GetOrderAsync(long id,CancellationToken ct); }
public interface ICatalogClient { Task<GameDto?> GetGameAsync(long id,CancellationToken ct); }
public interface IReviewsClient { Task<IReadOnlyList<ReviewDto>> GetForGameAsync(long id,CancellationToken ct); }
public abstract class ServiceClient(HttpClient http, ILogger logger, string service)
{
    protected async Task<T?> GetAsync<T>(string path, bool allowNotFound, CancellationToken ct) where T : class
    {
        var sw = Stopwatch.StartNew();
        logger.LogInformation("Calling {Service} {Path}", service, path);
        try
        {
            using var response = await http.GetAsync(path, ct);
            if (allowNotFound && response.StatusCode == HttpStatusCode.NotFound) return null;
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<T>(cancellationToken: ct) ?? throw new System.Text.Json.JsonException("Upstream returned null JSON.");
        }
        finally { logger.LogInformation("Call {Service} finished in {ElapsedMs} ms", service, sw.Elapsed.TotalMilliseconds); }
    }
}
public sealed class OrdersClient(HttpClient http, ILogger<OrdersClient> logger) : ServiceClient(http, logger, "orders-api"), IOrdersClient
{
    public Task<OrderDto?> GetOrderAsync(long id, CancellationToken ct) => GetAsync<OrderDto>($"/api/orders/{id}", true, ct);
}
public sealed class CatalogClient(HttpClient http, ILogger<CatalogClient> logger) : ServiceClient(http, logger, "catalog-api"), ICatalogClient
{
    public Task<GameDto?> GetGameAsync(long id, CancellationToken ct) => GetAsync<GameDto>($"/api/games/{id}", true, ct);
}
public sealed class ReviewsClient(HttpClient http, ILogger<ReviewsClient> logger) : ServiceClient(http, logger, "reviews-api"), IReviewsClient
{
    public async Task<IReadOnlyList<ReviewDto>> GetForGameAsync(long id, CancellationToken ct)
    {
        var reviews = new List<ReviewDto>();
        for (int page = 1; ; page++)
        {
            var result = await GetAsync<ReviewPage>($"/api/reviews?gameId={id}&page={page}&pageSize=100", false, ct) ?? throw new InvalidOperationException();
            if (result.Items is null || result.PageSize <= 0 || result.Page != page || result.Total < 0) throw new System.Text.Json.JsonException("Invalid upstream pagination.");
            reviews.AddRange(result.Items.Where(r => r.GameId == id));
            if (result.Items.Count == 0 || (long)page * result.PageSize >= result.Total) return reviews.DistinctBy(r => r.Id).ToArray();
        }
    }
}
