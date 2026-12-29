using EasyScale.Api.Models.Enums;

namespace EasyScale.Api.DTOs.Requests;

public sealed record CreateTaskItemRequest(
    string Title,
    string? Description = null,
    TaskPriority Priority = TaskPriority.Medium,
    Guid? AssigneeId = null,
    DateTimeOffset? DueDate = null);

public sealed record UpdateTaskItemRequest(
    string Title,
    string? Description,
    TaskItemStatus Status,
    TaskPriority Priority,
    Guid? AssigneeId,
    DateTimeOffset? DueDate);
