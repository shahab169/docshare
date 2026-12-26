using System.Text;

namespace DocShare.Application.Config;

public class JwtConfig
{
    /// <summary>HMAC-SHA256 needs a key of at least 256 bits.</summary>
    public const int MinimumKeyBytes = 32;

    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;

    /// <summary>How long a sign-in lasts. A token can't be cancelled earlier, so keep it to a working day.</summary>
    public int DurationInMinutes { get; set; } = 480;

    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();
        if (Encoding.ASCII.GetByteCount(Key ?? string.Empty) < MinimumKeyBytes)
            errors.Add($"Jwt:Key must be at least {MinimumKeyBytes} characters.");
        if (string.IsNullOrWhiteSpace(Issuer))
            errors.Add("Jwt:Issuer is required.");
        if (string.IsNullOrWhiteSpace(Audience))
            errors.Add("Jwt:Audience is required.");
        if (DurationInMinutes <= 0)
            errors.Add("Jwt:DurationInMinutes must be above 0.");
        return errors;
    }
}
