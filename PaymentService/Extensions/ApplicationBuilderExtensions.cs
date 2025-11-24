using PaymentService.Middleware;

namespace PaymentService.Extensions;

public static class ApplicationBuilderExtensions
{
    public static IApplicationBuilder UsePaymentDefaults(this IApplicationBuilder app)
    {
        app.UseMiddleware<ExceptionHandlingMiddleware>();
        app.UseMiddleware<RequestLoggingMiddleware>();
        return app;
    }
}
