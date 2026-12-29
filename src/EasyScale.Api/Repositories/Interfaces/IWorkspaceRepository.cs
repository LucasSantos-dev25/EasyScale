using EasyScale.Api.Models.Entities;

namespace EasyScale.Api.Repositories.Interfaces;

public interface IWorkspaceRepository
{
    Task<Workspace?> GetByIdAsync(Guid id, bool trackChanges, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Workspace>> ListAsync(CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default);

    void Add(Workspace workspace);

    void Remove(Workspace workspace);
}
