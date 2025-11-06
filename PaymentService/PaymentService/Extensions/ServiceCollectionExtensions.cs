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
    public static IServiceCollection AddPaymentPersistence(this IServiceCollection services, IConfiguration config)
    {
        var mongoSettings = config.GetSection("MongoDB").Get<MongoDbSettings>() ?? new MongoDbSettings();
        services.AddSingleton(mongoSettings);
        services.AddSingleton<IMongoClient>(sp => new MongoClient(mongoSettings.ConnectionString));
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        return services;
    }

    public static IServiceCollection AddPaymentMessaging(this IServiceCollection services, IConfiguration config)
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

        services.AddSingleton<IEventPublisher, RabbitMqEventPublisher>();

        return services;
    }

    public static IServiceCollection AddPaymentServices(this IServiceCollection services)
    {
        services.AddAutoMapper(cfg =>
        {
            cfg.AddProfile<PaymentMappingProfile>();
        });
        services.AddScoped<IPaymentService, Services.Implementations.PaymentService>();
        services.AddScoped<IPaymentGateway, StripePaymentGateway>();
        services.AddScoped<IEventPublisher, RabbitMqEventPublisher>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        return services;
    }
}
