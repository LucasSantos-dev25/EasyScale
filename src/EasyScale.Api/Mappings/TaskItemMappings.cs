using EasyScale.Api.DTOs.Responses;
using EasyScale.Api.Models.Entities;

namespace EasyScale.Api.Mappings;

public static class TaskItemMappings
{
    public static TaskItemResponse ToResponse(this TaskItem taskItem) => new(
        taskItem.Id,
        taskItem.WorkspaceId,
        taskItem.ProjectId,
        taskItem.Title,
        taskItem.Description,
        taskItem.Status,
        taskItem.Priority,
        taskItem.AssigneeId,
        taskItem.DueDate,
        taskItem.CreatedAt,
        taskItem.UpdatedAt);
}
