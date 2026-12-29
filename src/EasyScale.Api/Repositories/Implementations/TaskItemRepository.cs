using EasyScale.Api.Data;
using EasyScale.Api.Models.Entities;
using EasyScale.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EasyScale.Api.Repositories.Implementations;

public sealed class TaskItemRepository(AppDbContext dbContext) : ITaskItemRepository
{
    public Task<TaskItem?> GetByIdAsync(
        Guid id,
        bool trackChanges,
        CancellationToken cancellationToken = default)
    {
        var query = trackChanges ? dbContext.TaskItems : dbContext.TaskItems.AsNoTracking();

        return query.SingleOrDefaultAsync(taskItem => taskItem.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<TaskItem>> ListByProjectAsync(
        Guid projectId,
        CancellationToken cancellationToken = default) =>
        await dbContext.TaskItems
            .AsNoTracking()
            .Where(taskItem => taskItem.ProjectId == projectId)
            .OrderByDescending(taskItem => taskItem.CreatedAt)
            .ThenByDescending(taskItem => taskItem.Id)
            .ToListAsync(cancellationToken);

    public void Add(TaskItem taskItem) => dbContext.TaskItems.Add(taskItem);

    public void Remove(TaskItem taskItem) => dbContext.TaskItems.Remove(taskItem);
}
