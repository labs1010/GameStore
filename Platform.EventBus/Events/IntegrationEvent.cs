using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
namespace Platform.EventBus;
public abstract record IntegrationEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;
    public string? CorrelationId { get; init; } = CurrentCorrelation();
    public int SchemaVersion { get; init; } = 1;
    private static string? CurrentCorrelation()
    {
        for (var a = Activity.Current; a != null; a = a.Parent)
            if (a.GetTagItem("correlation.id") is string id) return id;
        return Activity.Current?.TraceId.ToString();
    }
}
public abstract record GameEvent(long GameId, string Name, decimal Price, string SourceVersion, bool IsDeleted) : IntegrationEvent;
public sealed record GameCreatedEvent(long GameId, string Name, decimal Price, string SourceVersion) : GameEvent(GameId, Name, Price, SourceVersion, false);
public sealed record GamePriceChangedEvent(long GameId, string Name, decimal OldPrice, decimal Price, string SourceVersion) : GameEvent(GameId, Name, Price, SourceVersion, false);
public sealed record GameRenamedEvent(long GameId, string Name, decimal Price, string SourceVersion) : GameEvent(GameId, Name, Price, SourceVersion, false);
public sealed record GameDeletedEvent(long GameId, string Name, decimal Price, string SourceVersion) : GameEvent(GameId, Name, Price, SourceVersion, true);
public sealed record OrderStatusChangedEvent(long OrderId, string OldStatus, string NewStatus) : IntegrationEvent;
public static class EventContracts
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, false) } };
    public static (string Exchange, string Key) Route(IntegrationEvent e) => e switch
    {
        GameCreatedEvent => ("catalog-events", "game.created"), GamePriceChangedEvent => ("catalog-events", "game.price_changed"),
        GameRenamedEvent => ("catalog-events", "game.renamed"), GameDeletedEvent => ("catalog-events", "game.deleted"),
        OrderStatusChangedEvent => ("orders-events", "order.status_changed"), _ => throw new JsonException("Unknown event type")
    };
    public static GameEvent ReadGame(string? type, ReadOnlySpan<byte> body)
    {
        using var document = JsonDocument.Parse(body.ToArray());
        var root = document.RootElement;
        foreach (var field in new[] { "eventId", "schemaVersion", "occurredAt", "gameId", "name", "price", "sourceVersion", "isDeleted" })
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty(field, out _)) throw new JsonException($"Missing {field}");
        GameEvent? e = type switch
        {
            nameof(GameCreatedEvent) => JsonSerializer.Deserialize<GameCreatedEvent>(body, Options),
            nameof(GamePriceChangedEvent) => JsonSerializer.Deserialize<GamePriceChangedEvent>(body, Options),
            nameof(GameRenamedEvent) => JsonSerializer.Deserialize<GameRenamedEvent>(body, Options),
            nameof(GameDeletedEvent) => JsonSerializer.Deserialize<GameDeletedEvent>(body, Options),
            _ => throw new JsonException("Unknown event type")
        };
        if (e is null || e.EventId == Guid.Empty || e.SchemaVersion != 1 || e.GameId <= 0 || string.IsNullOrWhiteSpace(e.Name) || e.Name.Length > 150 || e.Price <= 0 || e.Price > 9999999999.99m || decimal.Round(e.Price, 2) != e.Price || !ValidVersion(e.SourceVersion) || e.IsDeleted != (e is GameDeletedEvent) || e.OccurredAt.Kind != DateTimeKind.Utc)
            throw new JsonException("Invalid event data or version");
        if (e is GamePriceChangedEvent price && (!root.TryGetProperty("oldPrice", out _) || price.OldPrice <= 0 || price.OldPrice > 9999999999.99m || decimal.Round(price.OldPrice,2) != price.OldPrice)) throw new JsonException("Invalid previous price");
        return e;
    }
    public static bool ValidVersion(string? version) => version is { Length: 16 } && version != "0000000000000000" && version.All(c => c is >= '0' and <= '9' or >= 'A' and <= 'F');
}
