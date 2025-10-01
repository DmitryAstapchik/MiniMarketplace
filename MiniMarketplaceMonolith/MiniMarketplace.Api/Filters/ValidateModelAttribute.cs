using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using MiniMarketplace.Application.Common;
using MiniMarketplace.Domain.Constants;

namespace MiniMarketplace.Api.Filters
{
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

                var result = CommandResult<object>.Fail(errors, ErrorType.Validation);

                context.Result = new BadRequestObjectResult(new
                {
                    Message = AuthMessages.ValidationFailed,
                    result.Errors
                });
            }
        }
    }
}
