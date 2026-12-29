using EasyScale.Api.Models.Entities;

namespace EasyScale.Api.Repositories.Interfaces;

public interface IProjectRepository
{
    Task<Project?> GetByIdAsync(Guid id, bool trackChanges, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Project>> ListByWorkspaceAsync(Guid workspaceId, CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> NameExistsAsync(
        Guid workspaceId,
        string name,
        Guid? excludeProjectId,
        CancellationToken cancellationToken = default);

    void Add(Project project);

    void Remove(Project project);
}
