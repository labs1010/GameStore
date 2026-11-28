using Microsoft.Extensions.DependencyInjection;
namespace Platform.EventBus;
public interface IProjectionHandler { Task ApplyAsync(GameEvent e, CancellationToken ct); }
public interface ITypedGameHandler<in T> where T : GameEvent { Task HandleAsync(T e, CancellationToken ct); }
public sealed class GameCreatedHandler(IProjectionHandler projection) : ITypedGameHandler<GameCreatedEvent> { public Task HandleAsync(GameCreatedEvent e, CancellationToken ct) => projection.ApplyAsync(e, ct); }
public sealed class GamePriceChangedHandler(IProjectionHandler projection) : ITypedGameHandler<GamePriceChangedEvent> { public Task HandleAsync(GamePriceChangedEvent e, CancellationToken ct) => projection.ApplyAsync(e, ct); }
public sealed class GameRenamedHandler(IProjectionHandler projection) : ITypedGameHandler<GameRenamedEvent> { public Task HandleAsync(GameRenamedEvent e, CancellationToken ct) => projection.ApplyAsync(e, ct); }
public sealed class GameDeletedHandler(IProjectionHandler projection) : ITypedGameHandler<GameDeletedEvent> { public Task HandleAsync(GameDeletedEvent e, CancellationToken ct) => projection.ApplyAsync(e, ct); }
public sealed class GameEventRouter(IServiceProvider services) : IGameEventHandler
{
    public Task HandleAsync(GameEvent e, CancellationToken ct) => e switch
    {
        GameCreatedEvent x => services.GetRequiredService<ITypedGameHandler<GameCreatedEvent>>().HandleAsync(x, ct),
        GamePriceChangedEvent x => services.GetRequiredService<ITypedGameHandler<GamePriceChangedEvent>>().HandleAsync(x, ct),
        GameRenamedEvent x => services.GetRequiredService<ITypedGameHandler<GameRenamedEvent>>().HandleAsync(x, ct),
        GameDeletedEvent x => services.GetRequiredService<ITypedGameHandler<GameDeletedEvent>>().HandleAsync(x, ct),
        _ => throw new PermanentEventException("Unsupported game event")
    };
}
public static class GameEventRegistration
{
    public static IServiceCollection AddGameEventHandlers<T>(this IServiceCollection services) where T : class, IProjectionHandler
    {
        services.AddScoped<IProjectionHandler,T>(); services.AddScoped<IGameEventHandler,GameEventRouter>();
        services.AddScoped<ITypedGameHandler<GameCreatedEvent>,GameCreatedHandler>();
        services.AddScoped<ITypedGameHandler<GamePriceChangedEvent>,GamePriceChangedHandler>();
        services.AddScoped<ITypedGameHandler<GameRenamedEvent>,GameRenamedHandler>();
        services.AddScoped<ITypedGameHandler<GameDeletedEvent>,GameDeletedHandler>();
        return services;
    }
}
