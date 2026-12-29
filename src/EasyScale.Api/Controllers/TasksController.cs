using EasyScale.Api.DTOs.Requests;
using EasyScale.Api.DTOs.Responses;
using EasyScale.Api.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace EasyScale.Api.Controllers;

[ApiController]
[Route("api/v1/tasks")]
[Produces("application/json")]
public sealed class TasksController(ITaskItemService taskItemService) : ControllerBase
{
    [HttpGet("~/api/v1/projects/{projectId:guid}/tasks")]
    [ProducesResponseType(typeof(IReadOnlyList<TaskItemResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<TaskItemResponse>>> ListByProject(
        Guid projectId,
        CancellationToken cancellationToken) =>
        Ok(await taskItemService.ListByProjectAsync(projectId, cancellationToken));

    [HttpPost("~/api/v1/projects/{projectId:guid}/tasks")]
    [ProducesResponseType(typeof(TaskItemResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskItemResponse>> Create(
        Guid projectId,
        CreateTaskItemRequest request,
        CancellationToken cancellationToken)
    {
        var taskItem = await taskItemService.CreateAsync(projectId, request, cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = taskItem.Id }, taskItem);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(TaskItemResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskItemResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken) =>
        Ok(await taskItemService.GetByIdAsync(id, cancellationToken));

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(TaskItemResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskItemResponse>> Update(
        Guid id,
        UpdateTaskItemRequest request,
        CancellationToken cancellationToken) =>
        Ok(await taskItemService.UpdateAsync(id, request, cancellationToken));

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await taskItemService.DeleteAsync(id, cancellationToken);

        return NoContent();
    }
}
