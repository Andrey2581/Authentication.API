using Authentication.Api.Configurations.Security;
using Authentication.Application.Sessions;
using Authentication.Application.Sessions.Commands;
using Authentication.Application.Users.Commands;
using Authentication.Domain.Contracts.Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Authentication.Api.Controllers;

// Login, refresh e logout são chamados só pelo Gateway.API, que guarda os tokens: eles nunca chegam ao navegador.
public class AuthController(IMediatorHandler mediator) : AuthenticationBaseController
{
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(JwtAuthenticationConfig.PasswordRateLimit)]
    [ProducesResponseType<SessionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Login(LoginCommand command, CancellationToken cancellationToken)
    {
        return Respond(await mediator.SendCommand(command, cancellationToken));
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType<SessionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh(RefreshSessionCommand command, CancellationToken cancellationToken)
    {
        return Respond(await mediator.SendCommand(command, cancellationToken));
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Logout(LogoutCommand command, CancellationToken cancellationToken)
    {
        return Respond(await mediator.SendCommand(command, cancellationToken));
    }

    [HttpPut("password")]
    [EnableRateLimiting(JwtAuthenticationConfig.PasswordRateLimit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ChangePassword(ChangePasswordCommand command, CancellationToken cancellationToken)
    {
        return Respond(await mediator.SendCommand(command with { UserId = CurrentUserId }, cancellationToken));
    }
}
