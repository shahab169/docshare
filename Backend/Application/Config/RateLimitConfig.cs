namespace DocShare.Application.Config;

/// <summary>Requests allowed per minute from one IP address. Bound from the "RateLimiting" section.</summary>
public sealed class RateLimitConfig
{
    public int SignInPerMinute { get; set; } = 20;
}
