using Authentication.Api.Configurations.Security;
using Authentication.Application.Sessions;
using Authentication.Application.Sessions.Commands;
using Authentication.Application.Users.Commands;
using Authentication.Domain.AccessLogs;
using Authentication.Domain.Contracts.Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Authentication.Api.Controllers;

// Login, refresh e logout são chamados só pelo Gateway.API, que guarda os tokens: eles nunca chegam ao navegador.
public class AuthController(IMediatorHandler mediator) : AuthenticationBaseController
{
    private AccessOrigin Origin => new(
        HttpContext.Connection.RemoteIpAddress is { IsIPv4MappedToIPv6: true } ip
            ? ip.MapToIPv4().ToString()
            : HttpContext.Connection.RemoteIpAddress?.ToString(),
        Request.Headers.UserAgent.ToString());

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(JwtAuthenticationConfig.PasswordRateLimit)]
    [ProducesResponseType<SessionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Login(LoginCommand command, CancellationToken cancellationToken)
    {
        return Respond(await mediator.SendCommand(command with { Origin = Origin }, cancellationToken));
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
        return Respond(await mediator.SendCommand(command with { Origin = Origin }, cancellationToken));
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
