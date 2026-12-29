using EasyScale.Api.Data;
using EasyScale.Api.Models.Entities;
using EasyScale.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EasyScale.Api.Repositories.Implementations;

public sealed class WorkspaceRepository(AppDbContext dbContext) : IWorkspaceRepository
{
    public Task<Workspace?> GetByIdAsync(
        Guid id,
        bool trackChanges,
        CancellationToken cancellationToken = default)
    {
        var query = trackChanges ? dbContext.Workspaces : dbContext.Workspaces.AsNoTracking();

        return query.SingleOrDefaultAsync(workspace => workspace.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Workspace>> ListAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Workspaces
            .AsNoTracking()
            .OrderBy(workspace => workspace.Name)
            .ThenBy(workspace => workspace.Id)
            .ToListAsync(cancellationToken);

    public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Workspaces.AnyAsync(workspace => workspace.Id == id, cancellationToken);

    public void Add(Workspace workspace) => dbContext.Workspaces.Add(workspace);

    public void Remove(Workspace workspace) => dbContext.Workspaces.Remove(workspace);
}
