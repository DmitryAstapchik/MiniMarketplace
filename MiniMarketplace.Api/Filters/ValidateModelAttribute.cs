using Microsoft.AspNetCore.Mvc.Filters;
using MiniMarketplace.Api.Exceptions;
using MiniMarketplace.Domain.Constants;

namespace MiniMarketplace.Api.Filters;

public class ValidateModelAttribute : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (!context.ModelState.IsValid)
        {
            var errors = context.ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();
            var message = AuthMessages.ValidationFailed + "\n" + string.Join("\n", errors);
            throw new BadRequestException(message);
        }
    }
}
