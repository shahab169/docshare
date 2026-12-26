namespace DocShare.Application.Config;

/// <summary>Demo accounts from the "SeedUsers" section, so sharing can be tried without signing up twice.</summary>
public sealed class SeedUserConfig
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}
