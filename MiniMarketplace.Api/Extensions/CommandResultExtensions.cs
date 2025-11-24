using Microsoft.AspNetCore.Mvc;
using MiniMarketplace.Api.Exceptions;
using MiniMarketplace.Application.Common;

namespace MiniMarketplace.Api.Extensions;

public static class CommandResultExtensions
{
    public static IActionResult ToActionResult<T>(this CommandResult<T> result)
    {
        if (result.Success)
        {
            return result.Value is null ? new NoContentResult() : new OkObjectResult(result.Value);
        }

        var message = string.Join(Environment.NewLine, result.Errors);
        throw result.ErrorType switch
        {
            ErrorType.Validation => new BadRequestException(message),
            ErrorType.Conflict => new ConflictException(message),
            ErrorType.Unauthorized => new UnauthorizedException(message),
            ErrorType.NotFound => new NotFoundException(message),
            _ => new ApplicationException("Unexpected error occurred."),
        };
    }
}
