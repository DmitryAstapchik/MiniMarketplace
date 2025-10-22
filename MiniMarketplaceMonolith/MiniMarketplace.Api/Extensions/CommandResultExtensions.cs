using Microsoft.AspNetCore.Mvc;

using MiniMarketplace.Api.DTOs.Common;
using MiniMarketplace.Application.Common;
using MiniMarketplace.Domain.Constants;

namespace MiniMarketplace.Api.Extensions;

public static class CommandResultExtensions
{
    public static IActionResult ToActionResult<T>(this CommandResult<T> result)
    {
        if (result.Success)
        {
            if (result.Value is null)
                return new NoContentResult();
            return new OkObjectResult(result.Value);
        }

        return result.ErrorType switch
        {
            ErrorType.Validation => new BadRequestObjectResult(new ErrorResponse { Message = AuthMessages.ValidationFailed, Errors = result.Errors }),
            ErrorType.Conflict => new ConflictObjectResult(new ErrorResponse { Message = AuthMessages.ConflictOccurred, Errors = result.Errors }),
            ErrorType.Unauthorized => new UnauthorizedObjectResult(new ErrorResponse { Message = AuthMessages.Unauthorized, Errors = result.Errors }),
            ErrorType.NotFound => new NotFoundObjectResult(new ErrorResponse { Message = AuthMessages.NotFound, Errors = result.Errors }),
            _ => new ObjectResult(new ErrorResponse { Message = AuthMessages.InternalServerError, Errors = result.Errors }) { StatusCode = 500 }
        };
    }
}
