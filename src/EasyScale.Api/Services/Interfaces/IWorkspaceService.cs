using EasyScale.Api.DTOs.Requests;
using EasyScale.Api.DTOs.Responses;

namespace EasyScale.Api.Services.Interfaces;

public interface IWorkspaceService
{
    Task<IReadOnlyList<WorkspaceResponse>> ListAsync(CancellationToken cancellationToken = default);

    Task<WorkspaceResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<WorkspaceResponse> CreateAsync(
        CreateWorkspaceRequest request,
        CancellationToken cancellationToken = default);

    Task<WorkspaceResponse> UpdateAsync(
        Guid id,
        UpdateWorkspaceRequest request,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
