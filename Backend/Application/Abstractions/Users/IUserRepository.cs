using DocShare.Core.Domain.Entities;

namespace DocShare.Application.Abstractions;

public interface IUserRepository : IGenericRepository<User>
{
    /// <summary>Saves a new user; false, saving nothing, when another user already has the email.</summary>
    Task<bool> TryAddAsync(User user, CancellationToken cancellationToken = default);
}
