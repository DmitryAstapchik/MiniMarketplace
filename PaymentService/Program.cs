using FluentValidation;
using FluentValidation.AspNetCore;
using PaymentService.Configuration;
using PaymentService.Extensions;
using PaymentService.Validators;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// 🪵 Logging
builder.Host.UseSerilog((ctx, lc) => lc
    .ReadFrom.Configuration(ctx.Configuration)
    .WriteTo.Console()
);

// ⚙️ Bind configuration sections
builder.Services.Configure<MongoDbSettings>(builder.Configuration.GetSection("MongoDB"));
builder.Services.Configure<RabbitMqSettings>(builder.Configuration.GetSection("RabbitMQ"));
builder.Services.Configure<PaymentGatewaySettings>(builder.Configuration.GetSection("PaymentGateway"));

// 🧩 ASP.NET Core essentials
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// ✅ FluentValidation
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<CreatePaymentRequestValidator>();

// 🧱 Register entire payment module (MongoDB + RabbitMQ + Business services)
builder.Services.AddPaymentModule(builder.Configuration);

var app = builder.Build();

// 🌐 Middleware pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseSerilogRequestLogging();
app.UsePaymentDefaults();
app.MapControllers();
app.Run();
