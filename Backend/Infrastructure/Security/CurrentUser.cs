using DocShare.Application.Common;

namespace DocShare.Infrastructure.Security;

public sealed class CurrentUser : ICurrentUser
{
    public Guid? UserId { get; private set; }
    public string FullName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;

    public void Populate(Guid userId, string fullName, string email)
    {
        UserId = userId;
        FullName = fullName;
        Email = email;
    }
}
