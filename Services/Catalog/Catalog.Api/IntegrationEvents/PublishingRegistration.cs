using Platform.EventBus;
namespace Catalog.Api.IntegrationEvents;
public static class PublishingRegistration
{
    public static void AddCatalogPublishing(IServiceCollection services) => services.AddSingleton<IEventPublisher, RabbitMqEventPublisher>();
}
