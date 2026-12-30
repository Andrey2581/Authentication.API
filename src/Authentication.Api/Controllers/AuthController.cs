using Authentication.Api.Configurations.Security;
using Authentication.Application.Sessions;
using Authentication.Application.Sessions.Commands;
using Authentication.Application.Users.Commands;
using Authentication.Domain.Contracts.Mediator;
using FluentResults;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Authentication.Api.Controllers;

public record AccessTokenResponse(string AccessToken, DateTimeOffset ExpiresAt);

public class AuthController(IMediatorHandler mediator) : AuthenticationBaseController
{
    private const string RefreshCookie = "refresh_token";

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(JwtAuthenticationConfig.PasswordRateLimit)]
    [ProducesResponseType<AccessTokenResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Login(LoginCommand command, CancellationToken cancellationToken)
    {
        return RespondSession(await mediator.SendCommand(command, cancellationToken));
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType<AccessTokenResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh(CancellationToken cancellationToken)
    {
        var command = new RefreshSessionCommand(Request.Cookies[RefreshCookie] ?? "");

        return RespondSession(await mediator.SendCommand(command, cancellationToken));
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        var result = await mediator.SendCommand(
            new LogoutCommand(Request.Cookies[RefreshCookie] ?? ""), cancellationToken);
        Response.Cookies.Delete(RefreshCookie, CookieOptions());

        return Respond(result);
    }

    [HttpPut("password")]
    [EnableRateLimiting(JwtAuthenticationConfig.PasswordRateLimit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ChangePassword(ChangePasswordCommand command, CancellationToken cancellationToken)
    {
        return Respond(await mediator.SendCommand(command with { UserId = CurrentUserId }, cancellationToken));
    }

    private IActionResult RespondSession(Result<SessionResponse> result)
    {
        if (result.IsFailed)
            return Respond(result);

        var session = result.Value;
        Response.Cookies.Append(RefreshCookie, session.RefreshToken, CookieOptions(session.RefreshTokenExpiresAt));

        return Ok(new AccessTokenResponse(session.AccessToken, session.AccessTokenExpiresAt));
    }

    // HttpOnly: o JavaScript da página não lê o token, então um XSS não consegue roubá-lo.
    private static CookieOptions CookieOptions(DateTimeOffset? expires = null) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = "/api/auth",
        Expires = expires
    };
}
