using EasyScale.Api.DTOs.Requests;
using EasyScale.Api.DTOs.Responses;

namespace EasyScale.Api.Services.Interfaces;

public interface IProjectService
{
    Task<IReadOnlyList<ProjectResponse>> ListByWorkspaceAsync(
        Guid workspaceId,
        CancellationToken cancellationToken = default);

    Task<ProjectResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ProjectResponse> CreateAsync(
        Guid workspaceId,
        CreateProjectRequest request,
        CancellationToken cancellationToken = default);

    Task<ProjectResponse> UpdateAsync(
        Guid id,
        UpdateProjectRequest request,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
