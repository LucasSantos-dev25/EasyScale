using EasyScale.Api.Data;
using EasyScale.Api.Repositories.Interfaces;

namespace EasyScale.Api.Repositories.Implementations;

public sealed class UnitOfWork(AppDbContext dbContext) : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
