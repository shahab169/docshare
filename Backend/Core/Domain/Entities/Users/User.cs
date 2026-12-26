using DocShare.Core.Domain.Common;

namespace DocShare.Core.Domain.Entities;

public class User : IEntity
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;

    /// <summary>Always stored through <see cref="NormalizeEmail"/>, so the unique index ignores letter case.</summary>
    public string Email { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}
