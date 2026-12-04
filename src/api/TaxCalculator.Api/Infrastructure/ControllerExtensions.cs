using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.IdentityModel.JsonWebTokens;
using TaxCalculator.Core.Common;

namespace TaxCalculator.Api.Infrastructure;

public static class ControllerExtensions
{
    public static int GetUserId(this ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id)
            ? id
            : throw new InvalidOperationException("Authenticated user has no subject claim.");

    public static IActionResult ToActionResult<T>(this ControllerBase controller, Result<T> result, Func<T, IActionResult>? onSuccess = null) =>
        result.IsSuccess
            ? onSuccess?.Invoke(result.Value) ?? controller.Ok(result.Value)
            : controller.ToProblem(result.Error!);

    public static IActionResult ToActionResult(this ControllerBase controller, Result result) =>
        result.IsSuccess ? controller.NoContent() : controller.ToProblem(result.Error!);

    public static IActionResult ToProblem(this ControllerBase controller, Error error)
    {
        var status = error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            _ => StatusCodes.Status500InternalServerError
        };

        // Field-level errors use the same shape as validation failures so the client can show them on the form.
        if (error.Field is not null)
        {
            var modelState = new ModelStateDictionary();
            modelState.AddModelError(error.Field, error.Message);
            var problem = controller.ProblemDetailsFactory.CreateValidationProblemDetails(controller.HttpContext, modelState, status);
            return new ObjectResult(problem) { StatusCode = status };
        }

        return controller.Problem(detail: error.Message, statusCode: status);
    }
}
