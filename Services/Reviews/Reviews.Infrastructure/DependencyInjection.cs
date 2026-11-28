using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using MongoDB.Bson;
using Reviews.Application;
using Reviews.Domain;
namespace Reviews.Infrastructure;
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        MongoMappings.Register(); services.Configure<MongoDbOptions>(config.GetSection("MongoDb"));
        services.PostConfigure<MongoDbOptions>(o => { o.ConnectionString = config.GetConnectionString("ReviewsDb") ?? config.GetConnectionString("ReviewsMongo") ?? o.ConnectionString; o.RequireTransactions = config.GetValue("Lab08:RequireMongoTransactions", o.RequireTransactions); });
        services.AddSingleton<MongoDbContext>();
        services.AddSingleton<MongoDB.Driver.IMongoClient>(sp => sp.GetRequiredService<MongoDbContext>().Client);
        services.AddScoped<IReviewRepository, ReviewRepository>(); services.AddScoped<IReviewQueries, ReviewQueries>();
        services.AddScoped<IDiscussionRepository, DiscussionRepository>(); services.AddScoped<IMessageRepository, MessageRepository>();
        services.AddSingleton<IDataSeeder, DiscussionSeeder>(); services.AddSingleton<IDataSeeder, ReviewSeeder>(); services.AddSingleton<IDataSeeder, MessageSeeder>();
        services.AddSingleton<IndexCreationService>(); services.AddHostedService<IndexCreationService>(sp => sp.GetRequiredService<IndexCreationService>());
        return services;
    }
}
