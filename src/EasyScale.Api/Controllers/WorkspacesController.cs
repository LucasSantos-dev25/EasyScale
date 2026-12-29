using EasyScale.Api.DTOs.Requests;
using EasyScale.Api.DTOs.Responses;
using EasyScale.Api.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace EasyScale.Api.Controllers;

[ApiController]
[Route("api/v1/workspaces")]
[Produces("application/json")]
public sealed class WorkspacesController(IWorkspaceService workspaceService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<WorkspaceResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<WorkspaceResponse>>> List(
        CancellationToken cancellationToken) =>
        Ok(await workspaceService.ListAsync(cancellationToken));

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(WorkspaceResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<WorkspaceResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken) =>
        Ok(await workspaceService.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [ProducesResponseType(typeof(WorkspaceResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<WorkspaceResponse>> Create(
        CreateWorkspaceRequest request,
        CancellationToken cancellationToken)
    {
        var workspace = await workspaceService.CreateAsync(request, cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = workspace.Id }, workspace);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(WorkspaceResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<WorkspaceResponse>> Update(
        Guid id,
        UpdateWorkspaceRequest request,
        CancellationToken cancellationToken) =>
        Ok(await workspaceService.UpdateAsync(id, request, cancellationToken));

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await workspaceService.DeleteAsync(id, cancellationToken);

        return NoContent();
    }
}
