using FluentValidation;
using FluentValidation.AspNetCore;
using PaymentService.Configuration;
using PaymentService.Extensions;
using PaymentService.Mapping;
using PaymentService.Validators;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

//
// ──────────────────────────────
// 🪵 Logging (Serilog)
// ──────────────────────────────
builder.Host.UseSerilog((ctx, lc) => lc
    .ReadFrom.Configuration(ctx.Configuration)
    .WriteTo.Console()
);

//
// ──────────────────────────────
// ⚙️ Configuration binding
// ──────────────────────────────
builder.Services.Configure<MongoDbSettings>(builder.Configuration.GetSection("MongoDB"));
builder.Services.Configure<RabbitMqSettings>(builder.Configuration.GetSection("RabbitMQ"));
builder.Services.Configure<PaymentGatewaySettings>(builder.Configuration.GetSection("PaymentGateway"));

//
// ──────────────────────────────
// 🧩 Core ASP.NET services
// ──────────────────────────────
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

//
// ──────────────────────────────
// ✅ FluentValidation setup
// ──────────────────────────────
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<CreatePaymentRequestValidator>();

//
// ──────────────────────────────
// 🧱 Custom application modules
// (MongoDB, RabbitMQ, Payment logic)
// ──────────────────────────────
builder.Services
    .AddPaymentPersistence(builder.Configuration) // registers MongoDB client & repository
    .AddPaymentMessaging(builder.Configuration)   // registers MassTransit & RabbitMQ
    .AddPaymentServices();                        // registers business services, AutoMapper, etc.

//
// ──────────────────────────────
// 🚀 Build the application
// ──────────────────────────────
var app = builder.Build();

//
// ──────────────────────────────
// 🌐 HTTP request pipeline
// ──────────────────────────────
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Log all incoming requests via Serilog middleware
app.UseSerilogRequestLogging();

// Use custom middlewares (ExceptionHandling, RequestLogging, etc.)
app.UsePaymentDefaults();

// Map controller routes
app.MapControllers();

// Run the application
app.Run();
