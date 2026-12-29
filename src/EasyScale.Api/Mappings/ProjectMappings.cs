using EasyScale.Api.DTOs.Responses;
using EasyScale.Api.Models.Entities;

namespace EasyScale.Api.Mappings;

public static class ProjectMappings
{
    public static ProjectResponse ToResponse(this Project project) => new(
        project.Id,
        project.WorkspaceId,
        project.Name,
        project.Description,
        project.CreatedAt,
        project.UpdatedAt);
}
