using EasyScale.Api.Models.Enums;

namespace EasyScale.Api.DTOs.Responses;

public sealed record TaskItemResponse(
    Guid Id,
    Guid WorkspaceId,
    Guid ProjectId,
    string Title,
    string? Description,
    TaskItemStatus Status,
    TaskPriority Priority,
    Guid? AssigneeId,
    DateTimeOffset? DueDate,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
