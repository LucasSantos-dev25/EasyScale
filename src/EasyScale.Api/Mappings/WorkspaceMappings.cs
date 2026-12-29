using EasyScale.Api.DTOs.Responses;
using EasyScale.Api.Models.Entities;

namespace EasyScale.Api.Mappings;

public static class WorkspaceMappings
{
    public static WorkspaceResponse ToResponse(this Workspace workspace) => new(
        workspace.Id,
        workspace.Name,
        workspace.Description,
        workspace.CreatedAt,
        workspace.UpdatedAt);
}
