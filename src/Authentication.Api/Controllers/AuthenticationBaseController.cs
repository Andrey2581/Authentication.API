using System.Security.Claims;
using FluentResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using Authentication.Domain.Errors;

namespace Authentication.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public abstract class AuthenticationBaseController : ControllerBase
{
    protected int CurrentUserId => int.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);

    protected IActionResult Respond(Result result)
    {
        return result.IsSuccess ? NoContent() : RespondError(result);
    }

    protected IActionResult Respond<T>(Result<T> result)
    {
        return result.IsSuccess ? Ok(result.Value) : RespondError(result);
    }

    private IActionResult RespondError(IResultBase result)
    {
        var validationErrors = result.Errors.OfType<ValidationError>().ToList();
        if (validationErrors.Count > 0)
        {
            foreach (var error in validationErrors)
                ModelState.AddModelError(error.PropertyName, error.Message);

            return ValidationProblem(ModelState);
        }

        return result.Errors[0] switch
        {
            NotFoundError error => Problem(error.Message, statusCode: StatusCodes.Status404NotFound),
            UnauthorizedError error => Problem(error.Message, statusCode: StatusCodes.Status401Unauthorized),
            ConflictError error => Problem(error.Message, statusCode: StatusCodes.Status409Conflict),
            _ => Problem("Ocorreu um erro inesperado.", statusCode: StatusCodes.Status500InternalServerError)
        };
    }
}
