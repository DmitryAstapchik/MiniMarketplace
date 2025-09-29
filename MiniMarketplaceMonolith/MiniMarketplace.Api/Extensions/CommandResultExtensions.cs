using Microsoft.AspNetCore.Mvc;
using MiniMarketplace.Api.DTOs.Common;
using MiniMarketplace.Application.Common;

namespace MiniMarketplace.Api.Extensions;

public static class CommandResultExtensions
{
    public static IActionResult ToActionResult<T>(this CommandResult<T> result)
    {
        if (result.Success)
            return new OkObjectResult(result.Value);

        return result.ErrorType switch
        {
            ErrorType.Validation => new BadRequestObjectResult(new ErrorResponse { Message = "Validation failed", Errors = result.Errors }),
            ErrorType.Conflict => new ConflictObjectResult(new ErrorResponse { Message = "Conflict occurred", Errors = result.Errors }),
            ErrorType.Unauthorized => new UnauthorizedObjectResult(new ErrorResponse { Message = "Unauthorized", Errors = result.Errors }),
            _ => new ObjectResult(new ErrorResponse { Message = "Internal server error", Errors = result.Errors }) { StatusCode = 500 }
        };
    }
}
