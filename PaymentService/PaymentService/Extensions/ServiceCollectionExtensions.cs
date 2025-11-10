using MassTransit;
using MongoDB.Driver;
using PaymentService.Configuration;
using PaymentService.Consumers;
using PaymentService.Mapping;
using PaymentService.Repositories;
using PaymentService.Services.Implementations;
using PaymentService.Services.Interfaces;

namespace PaymentService.Extensions;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers all dependencies required by the PaymentService module.
    /// </summary>
    public static IServiceCollection AddPaymentModule(this IServiceCollection services, IConfiguration config)
    {
        services
            .AddPaymentPersistence(config)
            .AddPaymentMessaging(config)
            .AddPaymentServices();

        return services;
    }

    // 🔹 MongoDB persistence layer
    private static IServiceCollection AddPaymentPersistence(this IServiceCollection services, IConfiguration config)
    {
        var mongoSettings = config.GetSection("MongoDB").Get<MongoDbSettings>() ?? new MongoDbSettings();
        services.AddSingleton(mongoSettings);

        // MongoClient is thread-safe → use Singleton
        services.AddSingleton<IMongoClient>(_ => new MongoClient(mongoSettings.ConnectionString));

        // Repository is per-request → use Scoped
        services.AddScoped<IPaymentRepository, PaymentRepository>();

        return services;
    }

    // 🔹 RabbitMQ + MassTransit setup
    private static IServiceCollection AddPaymentMessaging(this IServiceCollection services, IConfiguration config)
    {
        var rabbit = config.GetSection("RabbitMQ").Get<RabbitMqSettings>() ?? new RabbitMqSettings();

        services.AddMassTransit(x =>
        {
            x.AddConsumer<OrderCreatedConsumer>();

            x.UsingRabbitMq((context, cfg) =>
            {
                cfg.Host(rabbit.Host, "/", h =>
                {
                    h.Username(rabbit.UserName);
                    h.Password(rabbit.Password);
                });

                cfg.ReceiveEndpoint("orders.payment", e =>
                {
                    e.ConfigureConsumer<OrderCreatedConsumer>(context);
                });
            });
        });

        // Scoped because it depends on MassTransit scoped IPublishEndpoint
        services.AddScoped<IEventPublisher, RabbitMqEventPublisher>();

        return services;
    }

    // 🔹 Core business logic
    private static IServiceCollection AddPaymentServices(this IServiceCollection services)
    {
        // AutoMapper
        services.AddAutoMapper(cfg => cfg.AddProfile<PaymentMappingProfile>());

        // Business services
        services.AddScoped<IPaymentService, Services.Implementations.PaymentService>();
        services.AddScoped<IPaymentGateway, StripePaymentGateway>();

        return services;
    }
}
