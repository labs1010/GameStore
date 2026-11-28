using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
namespace Reviews.Application;
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration config)
    {
        var assembly = typeof(DependencyInjection).Assembly;
        services.AddMediatR(cfg => { cfg.RegisterServicesFromAssembly(assembly); cfg.AddOpenBehavior(typeof(LoggingBehavior<,>)); cfg.AddOpenBehavior(typeof(ExceptionHandlingBehavior<,>)); cfg.AddOpenBehavior(typeof(ValidationBehavior<,>)); cfg.AddOpenBehavior(typeof(PerformanceBehavior<,>)); });
        services.AddValidatorsFromAssembly(assembly);
        services.AddAutoMapper(cfg => { cfg.LicenseKey = config["LuckyPenny:LicenseKey"]; }, typeof(ReviewProfile));
        return services;
    }
}
