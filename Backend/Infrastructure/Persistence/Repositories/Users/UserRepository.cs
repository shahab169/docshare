using DocShare.Application.Abstractions;
using DocShare.Core.Domain.Entities;

namespace DocShare.Infrastructure.Persistence.Repositories;

public sealed class UserRepository : GenericRepository<User>, IUserRepository
{
    public UserRepository(AppDbContext context) : base(context)
    {
    }

    public Task<bool> TryAddAsync(User user, CancellationToken cancellationToken = default)
        => TryAddUniqueAsync(user, AppDbContext.UserEmailIndex, cancellationToken);
}
