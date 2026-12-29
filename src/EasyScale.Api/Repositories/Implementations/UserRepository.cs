using EasyScale.Api.Data;
using EasyScale.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EasyScale.Api.Repositories.Implementations;

public sealed class UserRepository(AppDbContext dbContext) : IUserRepository
{
    public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Users.AnyAsync(user => user.Id == id, cancellationToken);
}
