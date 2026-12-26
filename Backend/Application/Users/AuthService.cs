using System.Security.Claims;
using DocShare.Application.Abstractions;
using DocShare.Application.Config;
using DocShare.Application.DTO;
using DocShare.Application.Exceptions;
using DocShare.Application.Helpers;
using DocShare.Application.Specifications;
using DocShare.Core.Domain.Entities;
using Microsoft.Extensions.Options;

namespace DocShare.Application.Users;

public sealed class AuthService
{
    private const string MismatchMessage = "Email or password didn't match.";

    private readonly IUserRepository _users;
    private readonly IAccessTokenFactory _tokens;
    private readonly JwtConfig _jwt;
    private readonly TimeProvider _clock;

    public AuthService(IUserRepository users, IAccessTokenFactory tokens, IOptions<JwtConfig> jwt, TimeProvider clock)
    {
        _users = users;
        _tokens = tokens;
        _jwt = jwt.Value;
        _clock = clock;
    }

    public async Task<AuthResponse> Login(AuthRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _users.GetBySpec(new UserSpecification { Email = request.Email }, cancellationToken);
        if (user == null || !PasswordHasher.Verify(user.PasswordHash, request.Password))
            throw new AuthException(MismatchMessage, "Sign-in failed");

        return SignIn(user);
    }

    /// <summary>Creates the account and signs the new user in.</summary>
    public async Task<AuthResponse> Register(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            FullName = request.FullName.Trim(),
            Email = User.NormalizeEmail(request.Email),
            PasswordHash = PasswordHasher.Hash(request.Password)
        };
        if (!await _users.TryAddAsync(user, cancellationToken))
            throw new UserVisibleException("An account with this email already exists.", key: nameof(RegisterRequest.Email));

        return SignIn(user);
    }

    private AuthResponse SignIn(User user)
    {
        var expires = _clock.GetUtcNow().UtcDateTime.AddMinutes(_jwt.DurationInMinutes);
        var token = _tokens.Create(
            [new Claim("jti", Guid.NewGuid().ToString()), new Claim("sub", user.Id.ToString())],
            expires);

        return new AuthResponse
        {
            Token = token,
            ExpiresAt = expires,
            User = new UserDto { Id = user.Id, FullName = user.FullName, Email = user.Email }
        };
    }
}
