using FluentValidation;
using FluentValidation.AspNetCore;
using MassTransit;
using MongoDB.Driver;
using PaymentService.Configuration;
using PaymentService.Consumers;
using PaymentService.Extensions;
using PaymentService.Mapping;
using PaymentService.Repositories;
using PaymentService.Services.Implementations;
using PaymentService.Services.Interfaces;
using PaymentService.Validators;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Serilog
builder.Host.UseSerilog((ctx, lc) => lc
    .WriteTo.Console()
    .ReadFrom.Configuration(ctx.Configuration)
);

// Configuration bind
builder.Services.Configure<MongoDbSettings>(builder.Configuration.GetSection("MongoDB"));
builder.Services.Configure<RabbitMqSettings>(builder.Configuration.GetSection("RabbitMQ"));
builder.Services.Configure<PaymentGatewaySettings>(builder.Configuration.GetSection("PaymentGateway"));

// Add services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddSingleton(sp =>
{
    var settings = builder.Configuration.GetSection("MongoDB").Get<MongoDbSettings>() ?? new MongoDbSettings();
    return new MongoClient(settings.ConnectionString);
});
builder.Services.AddScoped<IPaymentRepository, PaymentRepository>();

// AutoMapper
builder.Services.AddAutoMapper(cfg =>
{
    cfg.AddProfile<PaymentMappingProfile>();
});

// FluentValidation
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<CreatePaymentRequestValidator>();

// Payment & messaging
builder.Services.AddScoped<IPaymentService, PaymentService.Services.Implementations.PaymentService>();
builder.Services.AddScoped<IPaymentGateway, StripePaymentGateway>();
builder.Services.AddScoped<IEventPublisher, RabbitMqEventPublisher>();

// MassTransit
var rabbit = builder.Configuration.GetSection("RabbitMQ").Get<RabbitMqSettings>() ?? new RabbitMqSettings();
builder.Services.AddMassTransit(x =>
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

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UsePaymentDefaults();

app.MapControllers();

app.Run();
