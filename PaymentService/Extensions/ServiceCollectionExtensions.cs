using MassTransit;
using MongoDB.Driver;
using PaymentService.Configuration;
using PaymentService.Consumers;
using PaymentService.Mapping;
using PaymentService.Repositories;
using PaymentService.Services.Implementations;
using PaymentService.Services.Interfaces;
using Polly;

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

        // HttpClient for external API calls
        services.AddHttpClient();

        // Resilience policies for Polly
        services.AddResiliencePolicies();

        // Business services
        services.AddScoped<IPaymentService, Services.Implementations.PaymentService>();
        services.AddScoped<IPaymentGateway, StripePaymentGateway>();

        return services;
    }

    // 🔹 Resilience Policies (Polly)
    private static IServiceCollection AddResiliencePolicies(this IServiceCollection services)
    {
        // Get logger factory for policy configuration logging
        var loggerFactory = services.BuildServiceProvider().GetRequiredService<ILoggerFactory>();
        var logger = loggerFactory.CreateLogger("Polly.ResiliencePolicies");

        // Retry policy: Retry up to 3 times with exponential backoff
        var retryPolicy = Policy.Handle<HttpRequestException>()
            .Or<TimeoutException>()
            .OrResult<HttpResponseMessage>(r => !r.IsSuccessStatusCode)
            .WaitAndRetryAsync(
                retryCount: 3,
                sleepDurationProvider: attempt =>
                    TimeSpan.FromSeconds(Math.Pow(2, attempt)), // 2s, 4s, 8s
                onRetry: (outcome, timespan, retryCount, context) =>
                {
                    logger.LogWarning("Retry #{RetryCount} after {DurationSeconds}s for Stripe API call", retryCount, timespan.TotalSeconds);
                });

        // Circuit breaker policy: Open circuit after 3 failures within 5 seconds
        var circuitBreakerPolicy = Policy
            .HandleResult<HttpResponseMessage>(r => !r.IsSuccessStatusCode)
            .Or<HttpRequestException>()
            .Or<TimeoutException>()
            .CircuitBreakerAsync(
                handledEventsAllowedBeforeBreaking: 3,
                durationOfBreak: TimeSpan.FromSeconds(5),
                onBreak: (outcome, timespan, context) =>
                {
                    logger.LogError("Circuit breaker opened for {DurationSeconds}s due to Stripe API failures", timespan.TotalSeconds);
                },
                onReset: (context) =>
                {
                    logger.LogInformation("Circuit breaker reset - Stripe API is back online");
                });

        // Timeout policy: Cancel if request takes longer than 10 seconds
        var timeoutPolicy = Policy.TimeoutAsync<HttpResponseMessage>(TimeSpan.FromSeconds(10));

        // Combine all policies: Retry → CircuitBreaker → Timeout
        var combinedPolicy = Policy.WrapAsync(retryPolicy, circuitBreakerPolicy, timeoutPolicy);

        services.AddSingleton<IAsyncPolicy<HttpResponseMessage>>(combinedPolicy);

        return services;
    }
}
