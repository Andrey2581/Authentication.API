using Authentication.Application.Roles;
using Authentication.Application.Roles.Commands;
using Authentication.Application.Roles.Queries;
using Authentication.Application.Sessions;
using Authentication.Domain.Contracts.Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Authentication.Api.Controllers;

[Authorize(Roles = SessionService.AdministratorRole)]
public class RolesController(IMediatorHandler mediator) : AuthenticationBaseController
{
    [HttpGet]
    [ProducesResponseType<List<RoleResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        return Respond(await mediator.SendQuery(new GetRolesQuery(), cancellationToken));
    }

    // Catálogo de permissões que um perfil pode receber.
    [HttpGet("permissions")]
    [ProducesResponseType<List<PermissionResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPermissions(CancellationToken cancellationToken)
    {
        return Respond(await mediator.SendQuery(new GetPermissionsQuery(), cancellationToken));
    }

    [HttpPost]
    [ProducesResponseType<RoleResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(CreateRoleCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.SendCommand(command, cancellationToken);

        return result.IsSuccess ? CreatedAtAction(nameof(GetAll), result.Value) : Respond(result);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, UpdateRoleCommand command, CancellationToken cancellationToken)
    {
        return Respond(await mediator.SendCommand(command with { Id = id }, cancellationToken));
    }
}
