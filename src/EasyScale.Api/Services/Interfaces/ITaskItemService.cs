using EasyScale.Api.DTOs.Requests;
using EasyScale.Api.DTOs.Responses;

namespace EasyScale.Api.Services.Interfaces;

public interface ITaskItemService
{
    Task<IReadOnlyList<TaskItemResponse>> ListByProjectAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);

    Task<TaskItemResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<TaskItemResponse> CreateAsync(
        Guid projectId,
        CreateTaskItemRequest request,
        CancellationToken cancellationToken = default);

    Task<TaskItemResponse> UpdateAsync(
        Guid id,
        UpdateTaskItemRequest request,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
