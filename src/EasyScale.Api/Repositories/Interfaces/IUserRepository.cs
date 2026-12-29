namespace EasyScale.Api.Repositories.Interfaces;

public interface IUserRepository
{
    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default);
}
