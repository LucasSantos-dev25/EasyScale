using EasyScale.Api.Models.Entities;

namespace EasyScale.Api.Repositories.Interfaces;

public interface ITaskItemRepository
{
    Task<TaskItem?> GetByIdAsync(Guid id, bool trackChanges, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TaskItem>> ListByProjectAsync(Guid projectId, CancellationToken cancellationToken = default);

    void Add(TaskItem taskItem);

    void Remove(TaskItem taskItem);
}
