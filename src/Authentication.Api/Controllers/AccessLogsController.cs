using Authentication.Application.AccessLogs;
using Authentication.Application.AccessLogs.Queries;
using Authentication.Application.Common;
using Authentication.Application.Sessions;
using Authentication.Domain.Contracts.Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Authentication.Api.Controllers;

[Route("api/access-logs")]
[Authorize(Roles = SessionService.AdministratorRole)]
public class AccessLogsController(IMediatorHandler mediator) : AuthenticationBaseController
{
    [HttpGet]
    [ProducesResponseType<PagedResponse<AccessLogResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAll([FromQuery] GetAccessLogsQuery query, CancellationToken cancellationToken)
    {
        return Respond(await mediator.SendQuery(query, cancellationToken));
    }
}
