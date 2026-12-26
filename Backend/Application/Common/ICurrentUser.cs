namespace DocShare.Application.Common;

public interface ICurrentUser
{
    Guid? UserId { get; }
    string FullName { get; }
    string Email { get; }

    void Populate(Guid userId, string fullName, string email);
}
