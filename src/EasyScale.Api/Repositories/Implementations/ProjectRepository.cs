using EasyScale.Api.Data;
using EasyScale.Api.Models.Entities;
using EasyScale.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EasyScale.Api.Repositories.Implementations;

public sealed class ProjectRepository(AppDbContext dbContext) : IProjectRepository
{
    public Task<Project?> GetByIdAsync(
        Guid id,
        bool trackChanges,
        CancellationToken cancellationToken = default)
    {
        var query = trackChanges ? dbContext.Projects : dbContext.Projects.AsNoTracking();

        return query.SingleOrDefaultAsync(project => project.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Project>> ListByWorkspaceAsync(
        Guid workspaceId,
        CancellationToken cancellationToken = default) =>
        await dbContext.Projects
            .AsNoTracking()
            .Where(project => project.WorkspaceId == workspaceId)
            .OrderBy(project => project.Name)
            .ThenBy(project => project.Id)
            .ToListAsync(cancellationToken);

    public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Projects.AnyAsync(project => project.Id == id, cancellationToken);

    public Task<bool> NameExistsAsync(
        Guid workspaceId,
        string name,
        Guid? excludeProjectId,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Projects
            .Where(project => project.WorkspaceId == workspaceId && project.Name == name);

        if (excludeProjectId.HasValue)
        {
            query = query.Where(project => project.Id != excludeProjectId.Value);
        }

        return query.AnyAsync(cancellationToken);
    }

    public void Add(Project project) => dbContext.Projects.Add(project);

    public void Remove(Project project) => dbContext.Projects.Remove(project);
}
