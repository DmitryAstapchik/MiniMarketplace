using MiniMarketplace.Api.Exceptions;
using System.Net;
using System.Text.Json;

namespace MiniMarketplace.Api.Middleware;

public class ErrorHandlingMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private static Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var statusCode = exception switch
        {
            NotFoundException => HttpStatusCode.NotFound,
            BadRequestException => HttpStatusCode.BadRequest,
            BadHttpRequestException => HttpStatusCode.BadRequest,
            ConflictException => HttpStatusCode.Conflict,
            ForbiddenException => HttpStatusCode.Forbidden,
            UnauthorizedException => HttpStatusCode.Unauthorized,
            InternalServerErrorException => HttpStatusCode.InternalServerError,
            _ => HttpStatusCode.InternalServerError
        };

        var errorMessage = exception switch
        {
            BadHttpRequestException => "Invalid request body. Check JSON syntax and field types.",
            _ => statusCode != HttpStatusCode.InternalServerError
                    ? exception.Message
                    : "An internal server error occurred. Please try again later."
        };

        var response = new
        {
            error = errorMessage,
            status = (int)statusCode
        };

        var json = JsonSerializer.Serialize(response);

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;

        return context.Response.WriteAsync(json);
    }
}
